using System.Net.Sockets;
using System.Text.Json.Nodes;

namespace ScoreForge.Network;

/// <summary>
/// TCP client for the ScoreForge Live Hub.
/// ConnectAsync → GetStream → hello frame → a background receive loop (Task) that keeps
/// reading frames for as long as the connection is open. Sends are serialized with a
/// SemaphoreSlim so two buttons/rounds can never write into the stream at the same time.
/// Events are raised on background threads: the UI must marshal them (Invoke/BeginInvoke).
/// </summary>
public sealed class LiveHubClient : IAsyncDisposable
{
    private readonly SemaphoreSlim writeLock = new(1, 1);
    private readonly object stateLock = new();
    private TcpClient? tcp;
    private NetworkStream? stream;
    private CancellationTokenSource? cts;
    private Task? receiveLoop;
    private bool userDisconnect;

    public event Action<HubMessage>? MessageReceived;
    /// <summary>Raised once per connection with the reason (user, server shutdown, network failure…).</summary>
    public event Action<string>? Disconnected;

    public bool IsConnected { get { lock (stateLock) return tcp?.Connected == true && stream != null; } }
    public string? RemoteEndPoint { get; private set; }

    /// <summary>Connect with a timeout, send hello and start the continuous receive loop.</summary>
    public async Task ConnectAsync(string host, int port, string displayName, string role, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(host)) throw new ArgumentException("Enter the server address (for example 127.0.0.1).");
        if (port is < 1 or > 65535) throw new ArgumentException("Port must be between 1 and 65535.");
        if (IsConnected) throw new InvalidOperationException("Already connected. Disconnect first.");

        var client = new TcpClient { NoDelay = true };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(6));
        try
        {
            await client.ConnectAsync(host.Trim(), port, timeout.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            client.Dispose();
            throw new TimeoutException($"No answer from {host}:{port} within 6 seconds. Check the address and that the server is running.");
        }
        catch
        {
            client.Dispose();   // release the socket on every failure path
            throw;
        }

        var newStream = client.GetStream();
        var newCts = new CancellationTokenSource();
        lock (stateLock)
        {
            tcp = client; stream = newStream; cts = newCts; userDisconnect = false;
            RemoteEndPoint = client.Client.RemoteEndPoint?.ToString();
        }
        try
        {
            await SendAsync(new HubMessage(HubTypes.Hello, null, new JsonObject { ["name"] = displayName, ["role"] = role }));
        }
        catch
        {
            Cleanup();
            throw;
        }
        receiveLoop = Task.Run(() => ReceiveLoopAsync(newStream, newCts.Token));
    }

    private async Task ReceiveLoopAsync(NetworkStream networkStream, CancellationToken token)
    {
        string reason;
        try
        {
            while (true)
            {
                HubMessage? message = await HubFraming.ReadAsync(networkStream, token);
                if (message is null) { reason = "The server closed the connection."; break; }
                MessageReceived?.Invoke(message);
                if (message.Type == HubTypes.Shutdown) { reason = "Server stopped: " + message.Text; break; }
            }
        }
        catch (OperationCanceledException) { reason = "Disconnected."; }
        catch (IOException ex) { reason = userDisconnect ? "Disconnected." : "Connection lost: " + (ex.InnerException?.Message ?? ex.Message); }
        catch (ObjectDisposedException) { reason = "Disconnected."; }
        catch (InvalidDataException ex) { reason = "Protocol error: " + ex.Message; }
        catch (Exception ex) { reason = "Network error: " + ex.Message; }
        Cleanup();
        Disconnected?.Invoke(userDisconnect ? "Disconnected by user." : reason);
    }

    public async Task SendAsync(HubMessage message)
    {
        NetworkStream? current;
        CancellationToken token;
        lock (stateLock) { current = stream; token = cts?.Token ?? CancellationToken.None; }
        if (current is null) throw new InvalidOperationException("Not connected to the Live Hub.");
        await writeLock.WaitAsync(token);
        try { await HubFraming.WriteAsync(current, message, token); }
        finally { writeLock.Release(); }
    }

    public Task SendChatAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Type a message first.");
        if (text.Length > 500) throw new ArgumentException("Messages are limited to 500 characters.");
        return SendAsync(new HubMessage(HubTypes.Chat, text.Trim()));
    }

    public Task SendScoreAsync(string game, int points, string mode = "") =>
        SendAsync(new HubMessage(HubTypes.Score, null, new JsonObject { ["game"] = game, ["points"] = points, ["mode"] = mode }));

    /// <summary>Graceful disconnect: say bye, cancel the receive loop, close the socket.</summary>
    public async Task DisconnectAsync()
    {
        Task? loop; NetworkStream? current;
        lock (stateLock) { if (stream is null) return; userDisconnect = true; loop = receiveLoop; current = stream; }
        try
        {
            using var quick = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await writeLock.WaitAsync(quick.Token);
            try { await HubFraming.WriteAsync(current, new HubMessage(HubTypes.Bye), quick.Token); }
            finally { writeLock.Release(); }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException or SocketException)
        {
            // The server may already be gone; closing the socket below is still the correct cleanup.
        }
        Cleanup();                                     // cancels the receive loop and closes the socket
        if (loop != null) await Task.WhenAny(loop, Task.Delay(2000));
    }

    /// <summary>Cancel pending operations and release the socket (Close() disposes the stream too).</summary>
    private void Cleanup()
    {
        lock (stateLock)
        {
            try { cts?.Cancel(); } catch (ObjectDisposedException) { }
            stream?.Dispose();
            tcp?.Close();
            tcp = null; stream = null; cts = null;
        }
    }

    public async ValueTask DisposeAsync() => await DisconnectAsync();
}
