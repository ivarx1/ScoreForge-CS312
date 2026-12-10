using System.ComponentModel;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using ScoreForge.Network;

namespace ScoreForge.Desktop.Forms;

/// <summary>
/// TCP client window of the ScoreForge Live Hub (Part II).
/// LiveHubClient runs a continuous async receive loop on a background Task and raises
/// MessageReceived / Disconnected on that worker thread; <see cref="OnUi"/> marshals every
/// control update back to the UI thread (InvokeRequired → BeginInvoke).
/// </summary>
public partial class LiveHubForm : Form
{
    private readonly LiveHubClient client = new();
    private readonly string displayName = "", role = "player";
    private readonly Func<Task<IReadOnlyList<(string Game, int Points)>>>? bestScores;
    private CancellationTokenSource? connectCts;
    private const int MaxHistory = 400;

    public LiveHubForm() { InitializeComponent(); }

    public LiveHubForm(string displayName, string role, Func<Task<IReadOnlyList<(string Game, int Points)>>>? bestScores) : this()
    {
        this.displayName = displayName;
        this.role = role;
        this.bestScores = bestScores;
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        Text = $"ScoreForge · Live Hub client · {displayName}";
        foreach (var (key, label) in new[] { ("player", "Player"), ("game", "Game"), ("best", "Best"), ("rounds", "Rounds"), ("last", "Updated") })
            gridBoard.Columns.Add(key, label);
        StyleGrid(gridBoard);
        if (bestScores == null) { btnShareBest.Visible = false; chkAutoShare.Visible = false; }

        client.MessageReceived += message => OnUi(() => HandleMessage(message));   // worker thread → UI thread
        client.Disconnected += reason => OnUi(() => { AddHistory("■ " + reason); SetConnected(false, reason); });

        btnConnect.Click += BtnConnect_Click;
        btnDisconnect.Click += async (_, _) => await DisconnectAsync();
        btnSend.Click += async (_, _) => await SendGuardedAsync(SendChatAsync);
        btnLeaderboard.Click += async (_, _) => await SendGuardedAsync(() => client.SendAsync(new HubMessage(HubTypes.LeaderboardRequest)));
        btnPing.Click += async (_, _) => await SendGuardedAsync(() =>
            client.SendAsync(new HubMessage(HubTypes.Ping, null, new JsonObject { ["ticks"] = Stopwatch.GetTimestamp() })));
        btnShareBest.Click += async (_, _) => await SendGuardedAsync(ShareBestAsync);
        FormClosing += (_, _) =>
        {
            connectCts?.Cancel();
            _ = client.DisconnectAsync();   // sends bye + closes the socket; never leaves the connection open
        };
        SetConnected(false, "Disconnected");
        AddHistory("Start ScoreForge.Server, then press Connect. Default: 127.0.0.1 : 5600.");
    }

    /// <summary>Thread-safe UI update: InvokeRequired → BeginInvoke (never blocks the network Task).</summary>
    private void OnUi(Action action)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { /* window is closing */ }
        }
        else action();
    }

    // ------------------------------------------------------------------ connect / disconnect
    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        if (client.IsConnected) { MessageBox.Show(this, "Already connected. Disconnect first.", "Live Hub"); return; }
        string host = txtHost.Text.Trim();
        if (host.Length == 0) { MessageBox.Show(this, "Enter the server address (for example 127.0.0.1).", "Live Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning); txtHost.Focus(); return; }
        int port;
        try { port = HubFraming.ParsePort(txtPort.Text); }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Invalid port", MessageBoxButtons.OK, MessageBoxIcon.Warning); txtPort.Focus(); return; }

        btnConnect.Enabled = txtHost.Enabled = txtPort.Enabled = false;
        SetStatus($"● Connecting to {host}:{port}…", Color.FromArgb(255, 214, 102));
        connectCts = new CancellationTokenSource();
        try
        {
            await client.ConnectAsync(host, port, displayName, role, connectCts.Token);
            AddHistory($"✔ Connected to {client.RemoteEndPoint}.");
            SetConnected(true, "Connected");
        }
        catch (Exception ex) when (ex is SocketException or TimeoutException or IOException or ArgumentException or InvalidOperationException or OperationCanceledException)
        {
            string reason = ex is SocketException se ? se.SocketErrorCode switch
            {
                SocketError.ConnectionRefused => $"Connection refused: no Live Hub server is listening on {host}:{port}. Start the server or check the port.",
                SocketError.HostNotFound or SocketError.NoData => $"Server address '{host}' could not be found.",
                SocketError.TimedOut or SocketError.HostUnreachable or SocketError.NetworkUnreachable => $"{host} is unreachable on this network.",
                _ => "Connection failed: " + se.Message
            } : ex.Message;
            AddHistory("✖ " + reason);
            SetConnected(false, "Connection failed");
            MessageBox.Show(this, reason, "Connection failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            connectCts?.Dispose(); connectCts = null;
        }
    }

    private async Task DisconnectAsync()
    {
        btnDisconnect.Enabled = false;
        try { await client.DisconnectAsync(); }
        finally { SetConnected(client.IsConnected, client.IsConnected ? "Connected" : "Disconnected"); }
    }

    // ------------------------------------------------------------------ sending
    private async Task SendGuardedAsync(Func<Task> send)
    {
        if (!client.IsConnected) { MessageBox.Show(this, "Connect to the Live Hub server first.", "Not connected", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        try { await send(); }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Live Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException or OperationCanceledException)
        {
            AddHistory("✖ Send failed: " + ex.Message);
            SetConnected(client.IsConnected, client.IsConnected ? "Connected" : "Network error");
        }
    }

    private async Task SendChatAsync()
    {
        string text = txtMessage.Text.Trim();
        if (text.Length == 0) throw new ArgumentException("Type a message first.");
        await client.SendChatAsync(text);
        txtMessage.Clear();
        txtMessage.Focus();
    }

    private async Task ShareBestAsync()
    {
        if (bestScores == null) return;
        btnShareBest.Enabled = false;
        try
        {
            var list = await bestScores();
            if (list.Count == 0) { AddHistory("You have no recorded scores yet. Play a round of Reflex Rush first."); return; }
            foreach (var (game, points) in list) await client.SendScoreAsync(game, points, "best");
            AddHistory($"→ Shared {list.Count} best score(s) with the hub.");
        }
        finally { btnShareBest.Enabled = client.IsConnected; }
    }

    /// <summary>Called by MainForm when a Reflex Rush round finishes. Never throws.</summary>
    public async Task ShareRoundAsync(string game, int points, string mode)
    {
        if (IsDisposed || !client.IsConnected || !chkAutoShare.Checked) return;
        try
        {
            await client.SendScoreAsync(game, points, mode);
            AddHistory($"→ Sent finished round: {points} pts ({mode}).");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException or OperationCanceledException)
        {
            if (!IsDisposed) AddHistory("✖ Could not send the round: " + ex.Message);
        }
    }

    // ------------------------------------------------------------------ receiving (UI thread)
    private void HandleMessage(HubMessage m)
    {
        switch (m.Type)
        {
            case HubTypes.Welcome: AddHistory("★ " + m.Text); break;
            case HubTypes.Ack: AddHistory("✔ " + m.Text); break;
            case HubTypes.Chat: AddHistory($"[chat] {m.From}: {m.Text}"); break;
            case HubTypes.Announce:
                AddHistory("[ANNOUNCEMENT] " + m.Text);
                FlashStatus("New announcement");
                break;
            case HubTypes.ScoreFeed: AddHistory("[score] " + m.Text); break;
            case HubTypes.Leaderboard: ShowBoard(m.Data?["rows"] as JsonArray); break;
            case HubTypes.Clients:
                AddHistory("• " + m.Text);
                var names = (m.Data?["names"] as JsonArray)?.Select(n => n?.ToString()).ToArray() ?? [];
                lblOnline.Text = $"Online ({names.Length}): " + string.Join(", ", names);
                break;
            case HubTypes.Pong:
                long sent = m.Data?["ticks"]?.GetValue<long>() ?? Stopwatch.GetTimestamp();
                AddHistory($"↔ Pong · round-trip {Stopwatch.GetElapsedTime(sent).TotalMilliseconds:0.0} ms");
                break;
            case HubTypes.Error: AddHistory("⚠ Server: " + m.Text); break;
            case HubTypes.Shutdown: AddHistory("■ " + m.Text); break;
            default: AddHistory("? " + m.Describe()); break;
        }
    }

    private void ShowBoard(JsonArray? rows)
    {
        gridBoard.Rows.Clear();
        if (rows == null) return;
        foreach (var row in rows.OfType<JsonObject>())
            gridBoard.Rows.Add(row["player"]?.ToString(), row["game"]?.ToString(), row["best"]?.ToString(), row["rounds"]?.ToString(), row["last"]?.ToString());
    }

    private void SetConnected(bool connected, string status)
    {
        btnConnect.Enabled = txtHost.Enabled = txtPort.Enabled = !connected;
        btnDisconnect.Enabled = btnSend.Enabled = btnLeaderboard.Enabled = btnPing.Enabled = btnShareBest.Enabled = connected;
        if (connected) SetStatus($"● Connected · {client.RemoteEndPoint}", Color.FromArgb(184, 239, 118));
        else
        {
            SetStatus("● " + (status.Length > 40 ? "Disconnected" : status), Color.FromArgb(255, 147, 157));
            lblOnline.Text = "Online: —";
        }
    }

    private void SetStatus(string text, Color color) { lblStatus.Text = text; lblStatus.ForeColor = color; }

    private async void FlashStatus(string text)
    {
        string old = lblStatus.Text; Color oldColor = lblStatus.ForeColor;
        SetStatus("● " + text, Color.FromArgb(181, 161, 239));
        await Task.Delay(1500);                    // non-blocking wait (no Thread.Sleep on the UI thread)
        if (!IsDisposed && lblStatus.Text == "● " + text) SetStatus(old, oldColor);
    }

    private void AddHistory(string text)
    {
        lstHistory.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
        while (lstHistory.Items.Count > MaxHistory) lstHistory.Items.RemoveAt(0);
        lstHistory.TopIndex = lstHistory.Items.Count - 1;
    }

    private static void StyleGrid(DataGridView g)
    {
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(34, 41, 54);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(184, 239, 118);
        g.DefaultCellStyle.BackColor = Color.FromArgb(25, 30, 39);
        g.DefaultCellStyle.ForeColor = Color.FromArgb(237, 240, 246);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(49, 64, 43);
        g.GridColor = Color.FromArgb(42, 48, 60);
    }
}
