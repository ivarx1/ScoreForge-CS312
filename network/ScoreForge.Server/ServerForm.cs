using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using ScoreForge.Network;

namespace ScoreForge.Server;

/// <summary>
/// GUI for the ScoreForge Live Hub TCP server.
/// The LiveHubServer raises its events on worker threads (accept loop / client Tasks).
/// Every control update therefore goes through <see cref="OnUi"/>, which checks
/// InvokeRequired and marshals the work to the UI thread with BeginInvoke.
/// </summary>
public partial class ServerForm : Form
{
    private readonly LiveHubServer server = new();
    private const int MaxLogLines = 500;
    private bool closing;
    private DateTime startedAt;

    public ServerForm()
    {
        InitializeComponent();
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

        cboAddress.SelectedIndex = 0;
        lblLocalIps.Text = "Clients on this PC → 127.0.0.1   ·   Clients on the same LAN → " + LocalAddresses() + "  (choose 0.0.0.0 and allow the port in Windows Firewall)";
        gridBoard.Columns.Add("player", "Player");
        gridBoard.Columns.Add("game", "Game");
        gridBoard.Columns.Add("best", "Best score");
        gridBoard.Columns.Add("rounds", "Rounds");
        gridBoard.Columns.Add("last", "Last update");
        StyleGrid(gridBoard);

        // Events from background threads → marshal to the UI thread.
        server.Log += text => OnUi(() => AddLog(text));
        server.ClientsChanged += list => OnUi(() => ShowClients(list));
        server.LeaderboardChanged += rows => OnUi(() => ShowBoard(rows));
        server.RunningChanged += running => OnUi(() => SetRunning(running));

        btnStart.Click += BtnStart_Click;
        btnStop.Click += async (_, _) => await StopServerAsync();
        btnAnnounce.Click += BtnAnnounce_Click;
        btnPushBoard.Click += async (_, _) => await GuardAsync(async () => await server.PushLeaderboardAsync());
        btnClearBoard.Click += (_, _) => { server.ClearLeaderboard(); AddLog("Leaderboard cleared by operator."); };
        statsTimer.Tick += (_, _) => UpdateStats();
        statsTimer.Start();
        FormClosing += ServerForm_FormClosing;
        SetRunning(false);
        AddLog("Ready. Choose a port and press Start server.");
    }

    // ---------------------------------------------------------------- thread-safe UI helper
    /// <summary>Run <paramref name="action"/> on the UI thread (InvokeRequired → BeginInvoke).</summary>
    private void OnUi(Action action)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(action); }                 // non-blocking: the network Task never waits for the UI
            catch (InvalidOperationException) { /* form is closing; nothing left to update */ }
        }
        else action();
    }

    // ---------------------------------------------------------------- start / stop
    private void BtnStart_Click(object? sender, EventArgs e)
    {
        // Input validation before any socket work.
        if (server.IsRunning) { MessageBox.Show(this, "The server is already running.", "Live Hub", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        int port;
        try { port = HubFraming.ParsePort(txtPort.Text); }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Invalid port", MessageBoxButtons.OK, MessageBoxIcon.Warning); txtPort.Focus(); return; }

        IPAddress address = cboAddress.SelectedIndex == 1 ? IPAddress.Any : IPAddress.Loopback;
        try
        {
            server.Start(address, port);
            startedAt = DateTime.Now;
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            AddLog($"ERROR: port {port} is already in use.");
            MessageBox.Show(this, $"Port {port} is already in use by another program (or another Live Hub). Choose a different port.", "Port in use", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (SocketException ex)
        {
            AddLog("ERROR: could not start listener: " + ex.Message);
            MessageBox.Show(this, "Could not start the server: " + ex.Message, "Network error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task StopServerAsync()
    {
        if (!server.IsRunning) return;
        btnStop.Enabled = false;
        lblStatus.Text = "● Stopping…";
        try { await server.StopAsync(); }
        catch (Exception ex) { AddLog("ERROR while stopping: " + ex.Message); }
        finally { SetRunning(server.IsRunning); }
    }

    private async void BtnAnnounce_Click(object? sender, EventArgs e)
    {
        if (!server.IsRunning) { MessageBox.Show(this, "Start the server first.", "Live Hub"); return; }
        if (string.IsNullOrWhiteSpace(txtAnnounce.Text)) { MessageBox.Show(this, "Type an announcement first.", "Live Hub"); txtAnnounce.Focus(); return; }
        if (server.ClientCount == 0) { MessageBox.Show(this, "No clients are connected yet.", "Live Hub"); return; }
        await GuardAsync(async () =>
        {
            int delivered = await server.AnnounceAsync(txtAnnounce.Text);
            txtAnnounce.Clear();
            lblStats.Text = $"Announcement delivered to {delivered} client(s).";
        });
    }

    private async Task GuardAsync(Func<Task> work)
    {
        btnAnnounce.Enabled = btnPushBoard.Enabled = false;
        try { await work(); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IOException or SocketException)
        {
            AddLog("ERROR: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Live Hub", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { btnAnnounce.Enabled = btnPushBoard.Enabled = server.IsRunning; }
    }

    /// <summary>Graceful shutdown: never leave the listener or client sockets open after the window closes.</summary>
    private async void ServerForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (closing || !server.IsRunning) { statsTimer.Stop(); return; }
        e.Cancel = true;
        closing = true;
        Enabled = false;
        await StopServerAsync();
        Close();
    }

    // ---------------------------------------------------------------- UI updates (UI thread only)
    private void SetRunning(bool running)
    {
        btnStart.Enabled = !running;
        btnStop.Enabled = running;
        txtPort.Enabled = cboAddress.Enabled = !running;
        btnAnnounce.Enabled = btnPushBoard.Enabled = running;
        lblStatus.Text = running ? $"● Listening on {server.EndPoint}" : "● Stopped";
        lblStatus.ForeColor = running ? Color.FromArgb(184, 239, 118) : Color.FromArgb(255, 147, 157);
    }

    private void AddLog(string text)
    {
        lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
        while (lstLog.Items.Count > MaxLogLines) lstLog.Items.RemoveAt(0);
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }

    private void ShowClients(IReadOnlyList<ConnectedClientInfo> list)
    {
        lstClients.BeginUpdate();
        lstClients.Items.Clear();
        foreach (var c in list) lstClients.Items.Add(c);
        lstClients.EndUpdate();
        lblClients.Text = $"Connected clients ({list.Count})";
    }

    private void ShowBoard(IReadOnlyList<LiveScore> rows)
    {
        gridBoard.Rows.Clear();
        foreach (var r in rows) gridBoard.Rows.Add(r.Player, r.Game, r.Best, r.Rounds, r.LastUpdate.ToString("HH:mm:ss"));
    }

    private void UpdateStats()
    {
        if (!server.IsRunning) { lblStats.Text = "Server stopped. Press Start server to accept clients again."; return; }
        var up = DateTime.Now - startedAt;
        lblStats.Text = $"Uptime {up:hh\\:mm\\:ss}   ·   clients online {server.ClientCount}   ·   messages received {server.TotalMessages}";
        // Refresh per-client message counters.
        ShowClients(server.Clients());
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

    private static string LocalAddresses()
    {
        try
        {
            var ips = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString()).Distinct().ToArray();
            return ips.Length == 0 ? "(no LAN address)" : string.Join(", ", ips);
        }
        catch (NetworkInformationException) { return "(unknown)"; }
    }
}
