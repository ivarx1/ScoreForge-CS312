using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;

namespace ScoreForge.Network;

/// <summary>Snapshot of one connected client, safe to hand to the UI thread.</summary>
public sealed record ConnectedClientInfo(int Id, string Name, string Role, string EndPoint, DateTime ConnectedAt, int MessagesReceived)
{
    public override string ToString() => $"#{Id} {Name} ({Role}) · {EndPoint} · {MessagesReceived} msg";
}

/// <summary>
/// ScoreForge Live Hub TCP server.
/// - TcpListener + AcceptTcpClientAsync in an accept loop (its own Task).
/// - Every client is handled independently by its own receive-loop Task.
/// - The connected-client collection and the live leaderboard are shared between
///   all those Tasks, so every access is protected by a lock.
/// - Every client has a SemaphoreSlim write lock, so two broadcasts that run at the same
///   time can never interleave their bytes inside one NetworkStream.
/// Events are raised on background threads: the UI must marshal them (Invoke/BeginInvoke).
/// </summary>
public sealed class LiveHubServer : IAsyncDisposable
{
    private sealed class ClientSession(int id, TcpClient tcp)
    {
        public int Id { get; } = id;
        public TcpClient Tcp { get; } = tcp;
        public NetworkStream Stream { get; } = tcp.GetStream();
        public SemaphoreSlim WriteLock { get; } = new(1, 1);
        public string Name { get; set; } = "(handshake)";
        public string Role { get; set; } = "?";
        public bool Identified { get; set; }
        public string EndPoint { get; } = tcp.Client.RemoteEndPoint?.ToString() ?? "?";
        public DateTime ConnectedAt { get; } = DateTime.Now;
        public int MessagesReceived;   // updated with Interlocked
        public ConnectedClientInfo Snapshot() => new(Id, Name, Role, EndPoint, ConnectedAt, Volatile.Read(ref MessagesReceived));
    }

    // ---- shared state (accessed by the accept loop, every client Task and the UI) ----
    private readonly object clientsLock = new();
    private readonly Dictionary<int, ClientSession> clients = new();
    private readonly List<Task> clientTasks = new();
    private readonly object boardLock = new();
    private readonly Dictionary<(string Player, string Game), LiveScore> board = new();
    private int nextClientId;
    private long totalMessages;

    private TcpListener? listener;
    private CancellationTokenSource? cts;
    private Task? acceptLoop;

    public event Action<string>? Log;
    public event Action<IReadOnlyList<ConnectedClientInfo>>? ClientsChanged;
    public event Action<IReadOnlyList<LiveScore>>? LeaderboardChanged;
    public event Action<bool>? RunningChanged;

    public bool IsRunning { get; private set; }
    public IPEndPoint? EndPoint { get; private set; }
    public long TotalMessages => Interlocked.Read(ref totalMessages);

    public int ClientCount { get { lock (clientsLock) return clients.Count; } }

    public IReadOnlyList<ConnectedClientInfo> Clients()
    {
        lock (clientsLock) return clients.Values.Select(c => c.Snapshot()).OrderBy(c => c.Id).ToList();
    }

    public IReadOnlyList<LiveScore> Leaderboard()
    {
        lock (boardLock) return board.Values.OrderBy(s => s.Game).ThenByDescending(s => s.Best).ToList();
    }

    /// <summary>Start(): bind and listen. Throws SocketException when the port is in use.</summary>
    public void Start(IPAddress address, int port)
    {
        if (IsRunning) throw new InvalidOperationException("The server is already running.");
        var newListener = new TcpListener(address, port);
        newListener.Start();                       // SocketException (AddressAlreadyInUse) surfaces to the UI
        listener = newListener;
        EndPoint = (IPEndPoint)newListener.LocalEndpoint;
        cts = new CancellationTokenSource();
        IsRunning = true;
        RunningChanged?.Invoke(true);
        Log?.Invoke($"Server started. Listening on {EndPoint} (TCP).");
        acceptLoop = Task.Run(() => AcceptLoopAsync(newListener, cts.Token));
    }

    private async Task AcceptLoopAsync(TcpListener tcpListener, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient tcp = await tcpListener.AcceptTcpClientAsync(token);
                tcp.NoDelay = true;
                var session = new ClientSession(Interlocked.Increment(ref nextClientId), tcp);
                lock (clientsLock)
                {
                    clients.Add(session.Id, session);
                    clientTasks.RemoveAll(t => t.IsCompleted);
                    clientTasks.Add(Task.Run(() => HandleClientAsync(session, token)));
                }
                Log?.Invoke($"Client #{session.Id} connected from {session.EndPoint}. Waiting for hello…");
                RaiseClients();
            }
        }
        catch (OperationCanceledException) { /* Stop() was requested */ }
        catch (ObjectDisposedException) { /* listener stopped */ }
        catch (SocketException ex) when (token.IsCancellationRequested) { Log?.Invoke("Listener closed: " + ex.SocketErrorCode); }
        catch (Exception ex) { Log?.Invoke("Accept loop failed: " + ex.Message); }
    }

    /// <summary>Continuous asynchronous receive loop for one client.</summary>
    private async Task HandleClientAsync(ClientSession session, CancellationToken token)
    {
        string reason = "disconnected";
        try
        {
            while (!token.IsCancellationRequested)
            {
                HubMessage? message = await HubFraming.ReadAsync(session.Stream, token);
                if (message is null) { reason = "closed the connection"; break; }
                Interlocked.Increment(ref session.MessagesReceived);
                Interlocked.Increment(ref totalMessages);
                if (message.Type == HubTypes.Bye) { reason = "said goodbye"; break; }
                await ProcessAsync(session, message, token);
            }
        }
        catch (OperationCanceledException) { reason = "disconnected by server shutdown"; }
        catch (IOException ex) { reason = "connection lost (" + (ex.InnerException?.Message ?? ex.Message) + ")"; }
        catch (InvalidDataException ex) { reason = "sent an invalid frame: " + ex.Message; }
        catch (ObjectDisposedException) { reason = "socket closed"; }
        catch (Exception ex) { reason = "error: " + ex.Message; }
        finally
        {
            bool removed;
            lock (clientsLock) removed = clients.Remove(session.Id);
            session.Tcp.Close();                      // Close() also disposes the NetworkStream
            if (removed)
            {
                Log?.Invoke($"Client #{session.Id} {session.Name} {reason}.");
                RaiseClients();
                if (session.Identified && !token.IsCancellationRequested)
                    await BroadcastAsync(new HubMessage(HubTypes.Clients, $"{session.Name} left the hub.", ClientsJson()), CancellationToken.None);
            }
        }
    }

    private async Task ProcessAsync(ClientSession session, HubMessage message, CancellationToken token)
    {
        if (!session.Identified && message.Type != HubTypes.Hello)
        {
            await SendAsync(session, new HubMessage(HubTypes.Error, "Send hello first."), token);
            return;
        }
        switch (message.Type)
        {
            case HubTypes.Hello:
            {
                string name = (message.Data?["name"]?.GetValue<string>() ?? "").Trim();
                if (name.Length is 0 or > 60) { await SendAsync(session, new HubMessage(HubTypes.Error, "A display name (1-60 characters) is required."), token); return; }
                lock (clientsLock)
                {
                    session.Name = name;
                    session.Role = message.Data?["role"]?.GetValue<string>() ?? "player";
                    session.Identified = true;
                }
                Log?.Invoke($"Client #{session.Id} identified as {name} ({session.Role}).");
                RaiseClients();
                await SendAsync(session, new HubMessage(HubTypes.Welcome, $"Welcome to the ScoreForge Live Hub, {name}! You are client #{session.Id}.",
                    new JsonObject { ["clientId"] = session.Id, ["online"] = ClientCount }), token);
                await SendAsync(session, LeaderboardMessage(), token);
                await BroadcastAsync(new HubMessage(HubTypes.Clients, $"{name} joined the hub.", ClientsJson()), token);
                break;
            }
            case HubTypes.Chat:
            {
                string text = (message.Text ?? "").Trim();
                if (text.Length is 0 or > 500) { await SendAsync(session, new HubMessage(HubTypes.Error, "Messages must be 1-500 characters."), token); return; }
                Log?.Invoke($"Message from {session.Name}: {text}");
                int delivered = await BroadcastAsync(new HubMessage(HubTypes.Chat, text, null, session.Name), token);
                await SendAsync(session, new HubMessage(HubTypes.Ack, $"Message delivered to {delivered} client(s)."), token);
                break;
            }
            case HubTypes.Score:
            {
                string game = (message.Data?["game"]?.GetValue<string>() ?? "").Trim();
                int points = message.Data?["points"]?.GetValue<int>() ?? -1;
                string mode = message.Data?["mode"]?.GetValue<string>() ?? "";
                if (game.Length == 0 || points < 0 || points > 1_000_000)
                {
                    await SendAsync(session, new HubMessage(HubTypes.Error, "Score rejected: game and a points value 0-1,000,000 are required."), token);
                    return;
                }
                var (rank, total, best) = RecordScore(session.Name, game, points);
                Log?.Invoke($"Score from {session.Name}: {points} in {game} {mode} → rank {rank}/{total}.");
                await SendAsync(session, new HubMessage(HubTypes.Ack, $"Score received: {points} pts in {game}. Your best is {best} — live rank {rank} of {total}."), token);
                await BroadcastAsync(new HubMessage(HubTypes.ScoreFeed, $"{session.Name} scored {points} in {game}{(mode.Length > 0 ? " (" + mode + ")" : "")}.",
                    new JsonObject { ["player"] = session.Name, ["game"] = game, ["points"] = points, ["rank"] = rank }), token);
                await BroadcastAsync(LeaderboardMessage(), token);
                break;
            }
            case HubTypes.LeaderboardRequest:
                await SendAsync(session, LeaderboardMessage(), token);
                break;
            case HubTypes.Ping:
                await SendAsync(session, new HubMessage(HubTypes.Pong, "pong", message.Data), token);
                break;
            default:
                await SendAsync(session, new HubMessage(HubTypes.Error, $"Unknown request '{message.Type}'."), token);
                break;
        }
    }

    /// <summary>Critical section: many client Tasks can post scores at the same moment.</summary>
    private (int Rank, int Total, int Best) RecordScore(string player, string game, int points)
    {
        int rank, total, best;
        List<LiveScore> snapshot;
        lock (boardLock)
        {
            var key = (player, game);
            board[key] = board.TryGetValue(key, out var old)
                ? old with { Best = Math.Max(old.Best, points), Rounds = old.Rounds + 1, LastUpdate = DateTime.Now }
                : new LiveScore(player, game, points, 1, DateTime.Now);
            best = board[key].Best;
            var sameGame = board.Values.Where(s => s.Game == game).ToList();
            total = sameGame.Count;
            rank = 1 + sameGame.Count(s => s.Best > best);          // competition ranking: ties share a rank
            snapshot = board.Values.OrderBy(s => s.Game).ThenByDescending(s => s.Best).ToList();
        }
        LeaderboardChanged?.Invoke(snapshot);                           // raise events outside the lock
        return (rank, total, best);
    }

    private HubMessage LeaderboardMessage()
    {
        var rows = new JsonArray(Leaderboard().Select(s => (JsonNode)s.ToJson()).ToArray());
        return new HubMessage(HubTypes.Leaderboard, null, new JsonObject { ["rows"] = rows });
    }

    private JsonObject ClientsJson()
    {
        var names = Clients().Where(c => c.Role != "?").Select(c => (JsonNode)JsonValue.Create($"{c.Name} ({c.Role})")!).ToArray();
        return new JsonObject { ["online"] = names.Length, ["names"] = new JsonArray(names) };
    }

    /// <summary>Operator announcement from the server GUI.</summary>
    public async Task<int> AnnounceAsync(string text)
    {
        if (!IsRunning) throw new InvalidOperationException("Start the server first.");
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Type an announcement first.");
        int count = await BroadcastAsync(new HubMessage(HubTypes.Announce, text.Trim(), null, "Server"), cts?.Token ?? CancellationToken.None);
        Log?.Invoke($"Announcement broadcast to {count} client(s): {text.Trim()}");
        return count;
    }

    /// <summary>Send the same message to every identified client. A failing client never stops the others.</summary>
    private async Task<int> BroadcastAsync(HubMessage message, CancellationToken token)
    {
        ClientSession[] targets;
        lock (clientsLock) targets = clients.Values.Where(c => c.Identified).ToArray();   // copy, then send outside the lock
        var results = await Task.WhenAll(targets.Select(c => TrySendAsync(c, message, token)));
        return results.Count(ok => ok);
    }

    private async Task<bool> TrySendAsync(ClientSession session, HubMessage message, CancellationToken token)
    {
        try { await SendAsync(session, message, token); return true; }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException or SocketException)
        {
            Log?.Invoke($"Could not send to #{session.Id} {session.Name}: {ex.Message}");
            return false;
        }
    }

    private static async Task SendAsync(ClientSession session, HubMessage message, CancellationToken token)
    {
        await session.WriteLock.WaitAsync(token);       // one writer per NetworkStream at a time
        try { await HubFraming.WriteAsync(session.Stream, message, token); }
        finally { session.WriteLock.Release(); }
    }

    /// <summary>Graceful shutdown: notify clients, stop the listener, close every socket, wait for all Tasks.</summary>
    public async Task StopAsync()
    {
        if (!IsRunning) return;
        IsRunning = false;
        Log?.Invoke("Stopping server…");
        try
        {
            using (var notify = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                await BroadcastAsync(new HubMessage(HubTypes.Shutdown, "The Live Hub server is shutting down."), notify.Token);
        }
        catch (Exception ex) { Log?.Invoke("Shutdown notice failed: " + ex.Message); }

        cts?.Cancel();
        listener?.Stop();
        Task[] pending;
        lock (clientsLock)
        {
            foreach (var c in clients.Values) c.Tcp.Close();    // unblocks every pending ReadAsync
            pending = clientTasks.Append(acceptLoop ?? Task.CompletedTask).ToArray();
            clientTasks.Clear();
        }
        await Task.WhenAny(Task.WhenAll(pending), Task.Delay(TimeSpan.FromSeconds(5)));
        lock (clientsLock) clients.Clear();
        cts?.Dispose(); cts = null; listener = null; acceptLoop = null;
        RaiseClients();
        RunningChanged?.Invoke(false);
        Log?.Invoke("Server stopped. All connections closed.");
    }

    /// <summary>Server-initiated push: send the current leaderboard to every client.</summary>
    public async Task<int> PushLeaderboardAsync()
    {
        if (!IsRunning) throw new InvalidOperationException("Start the server first.");
        int count = await BroadcastAsync(LeaderboardMessage(), cts?.Token ?? CancellationToken.None);
        Log?.Invoke($"Leaderboard pushed to {count} client(s).");
        return count;
    }

    public void ClearLeaderboard()
    {
        lock (boardLock) board.Clear();
        LeaderboardChanged?.Invoke(Array.Empty<LiveScore>());
    }

    private void RaiseClients() => ClientsChanged?.Invoke(Clients());

    public async ValueTask DisposeAsync() => await StopAsync();
}
