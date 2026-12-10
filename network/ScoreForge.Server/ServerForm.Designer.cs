using System.Drawing;
using System.Windows.Forms;
namespace ScoreForge.Server;

partial class ServerForm
{
    private System.ComponentModel.IContainer? components;
    private Label lblTitle = null!;
    private Label lblSubtitle = null!;
    private Label lblAddress = null!;
    private ComboBox cboAddress = null!;
    private Label lblPort = null!;
    private TextBox txtPort = null!;
    private Button btnStart = null!;
    private Button btnStop = null!;
    private Label lblStatus = null!;
    private Label lblLocalIps = null!;
    private Label lblClients = null!;
    private ListBox lstClients = null!;
    private Button btnPushBoard = null!;
    private Label lblBoard = null!;
    private DataGridView gridBoard = null!;
    private Button btnClearBoard = null!;
    private Label lblLog = null!;
    private ListBox lstLog = null!;
    private Label lblAnnounce = null!;
    private TextBox txtAnnounce = null!;
    private Button btnAnnounce = null!;
    private Label lblStats = null!;
    private System.Windows.Forms.Timer statsTimer = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblAddress = new Label();
        cboAddress = new ComboBox();
        lblPort = new Label();
        txtPort = new TextBox();
        btnStart = new Button();
        btnStop = new Button();
        lblStatus = new Label();
        lblLocalIps = new Label();
        lblClients = new Label();
        lstClients = new ListBox();
        btnPushBoard = new Button();
        lblBoard = new Label();
        gridBoard = new DataGridView();
        btnClearBoard = new Button();
        lblLog = new Label();
        lstLog = new ListBox();
        lblAnnounce = new Label();
        txtAnnounce = new TextBox();
        btnAnnounce = new Button();
        lblStats = new Label();
        statsTimer = new System.Windows.Forms.Timer(components);
        ((System.ComponentModel.ISupportInitialize)gridBoard).BeginInit();
        SuspendLayout();
        //
        // lblTitle
        //
        lblTitle.Name = "lblTitle";
        lblTitle.Location = new Point(22, 12);
        lblTitle.Size = new Size(700, 40);
        lblTitle.Font = new Font("Segoe UI", 20F);
        lblTitle.ForeColor = Color.FromArgb(184, 239, 118);
        lblTitle.Text = "ScoreForge Live Hub · TCP Server";
        //
        // lblSubtitle
        //
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Location = new Point(24, 52);
        lblSubtitle.Size = new Size(900, 22);
        lblSubtitle.ForeColor = Color.FromArgb(146, 156, 174);
        lblSubtitle.Text = "Tournament hub: receives Reflex Rush results from desktop clients, ranks them live and broadcasts announcements.";
        //
        // lblAddress
        //
        lblAddress.Name = "lblAddress";
        lblAddress.Location = new Point(24, 90);
        lblAddress.Size = new Size(75, 25);
        lblAddress.Text = "Listen on";
        //
        // cboAddress
        //
        cboAddress.Name = "cboAddress";
        cboAddress.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAddress.Location = new Point(100, 87);
        cboAddress.Size = new Size(260, 25);
        cboAddress.Items.AddRange(new object[] { "127.0.0.1 (this computer only)", "0.0.0.0 (all network interfaces / LAN)" });
        //
        // lblPort
        //
        lblPort.Name = "lblPort";
        lblPort.Location = new Point(375, 90);
        lblPort.Size = new Size(40, 25);
        lblPort.Text = "Port";
        //
        // txtPort
        //
        txtPort.Name = "txtPort";
        txtPort.Location = new Point(418, 87);
        txtPort.Size = new Size(80, 25);
        txtPort.MaxLength = 5;
        txtPort.Text = "5600";
        //
        // btnStart
        //
        btnStart.Name = "btnStart";
        btnStart.Location = new Point(515, 84);
        btnStart.Size = new Size(130, 32);
        btnStart.FlatStyle = FlatStyle.Flat;
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.BackColor = Color.FromArgb(184, 239, 118);
        btnStart.ForeColor = Color.FromArgb(23, 33, 19);
        btnStart.Text = "Start server";
        //
        // btnStop
        //
        btnStop.Name = "btnStop";
        btnStop.Location = new Point(655, 84);
        btnStop.Size = new Size(130, 32);
        btnStop.FlatStyle = FlatStyle.Flat;
        btnStop.FlatAppearance.BorderSize = 0;
        btnStop.BackColor = Color.FromArgb(34, 41, 54);
        btnStop.ForeColor = Color.FromArgb(237, 240, 246);
        btnStop.Enabled = false;
        btnStop.Text = "Stop server";
        //
        // lblStatus
        //
        lblStatus.Name = "lblStatus";
        lblStatus.Location = new Point(800, 90);
        lblStatus.Size = new Size(280, 25);
        lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblStatus.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblStatus.ForeColor = Color.FromArgb(255, 147, 157);
        lblStatus.Text = "● Stopped";
        //
        // lblLocalIps
        //
        lblLocalIps.Name = "lblLocalIps";
        lblLocalIps.Location = new Point(24, 122);
        lblLocalIps.Size = new Size(1050, 22);
        lblLocalIps.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblLocalIps.ForeColor = Color.FromArgb(146, 156, 174);
        lblLocalIps.Text = "Clients on this PC connect to 127.0.0.1";
        //
        // lblClients
        //
        lblClients.Name = "lblClients";
        lblClients.Location = new Point(24, 152);
        lblClients.Size = new Size(380, 22);
        lblClients.ForeColor = Color.FromArgb(184, 239, 118);
        lblClients.Text = "Connected clients (0)";
        //
        // lstClients
        //
        lstClients.Name = "lstClients";
        lstClients.Location = new Point(24, 176);
        lstClients.Size = new Size(400, 214);
        lstClients.BackColor = Color.FromArgb(25, 30, 39);
        lstClients.ForeColor = Color.FromArgb(237, 240, 246);
        lstClients.BorderStyle = BorderStyle.FixedSingle;
        lstClients.IntegralHeight = false;
        //
        // btnPushBoard
        //
        btnPushBoard.Name = "btnPushBoard";
        btnPushBoard.Location = new Point(650, 396);
        btnPushBoard.Size = new Size(200, 30);
        btnPushBoard.FlatStyle = FlatStyle.Flat;
        btnPushBoard.FlatAppearance.BorderSize = 0;
        btnPushBoard.BackColor = Color.FromArgb(34, 41, 54);
        btnPushBoard.ForeColor = Color.FromArgb(237, 240, 246);
        btnPushBoard.Text = "Push leaderboard to all";
        //
        // lblBoard
        //
        lblBoard.Name = "lblBoard";
        lblBoard.Location = new Point(440, 152);
        lblBoard.Size = new Size(400, 22);
        lblBoard.ForeColor = Color.FromArgb(184, 239, 118);
        lblBoard.Text = "Live tournament leaderboard";
        //
        // gridBoard
        //
        gridBoard.Name = "gridBoard";
        gridBoard.Location = new Point(440, 176);
        gridBoard.Size = new Size(636, 214);
        gridBoard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        gridBoard.AllowUserToAddRows = false;
        gridBoard.AllowUserToDeleteRows = false;
        gridBoard.ReadOnly = true;
        gridBoard.RowHeadersVisible = false;
        gridBoard.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridBoard.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridBoard.BackgroundColor = Color.FromArgb(25, 30, 39);
        gridBoard.BorderStyle = BorderStyle.None;
        //
        // btnClearBoard
        //
        btnClearBoard.Name = "btnClearBoard";
        btnClearBoard.Location = new Point(440, 396);
        btnClearBoard.Size = new Size(200, 30);
        btnClearBoard.FlatStyle = FlatStyle.Flat;
        btnClearBoard.FlatAppearance.BorderSize = 0;
        btnClearBoard.BackColor = Color.FromArgb(34, 41, 54);
        btnClearBoard.ForeColor = Color.FromArgb(237, 240, 246);
        btnClearBoard.Text = "Clear leaderboard";
        //
        // lblLog
        //
        lblLog.Name = "lblLog";
        lblLog.Location = new Point(24, 436);
        lblLog.Size = new Size(400, 22);
        lblLog.ForeColor = Color.FromArgb(184, 239, 118);
        lblLog.Text = "Server activity log";
        //
        // lstLog
        //
        lstLog.Name = "lstLog";
        lstLog.Location = new Point(24, 460);
        lstLog.Size = new Size(1052, 170);
        lstLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstLog.BackColor = Color.FromArgb(25, 30, 39);
        lstLog.ForeColor = Color.FromArgb(237, 240, 246);
        lstLog.BorderStyle = BorderStyle.FixedSingle;
        lstLog.HorizontalScrollbar = true;
        lstLog.IntegralHeight = false;
        lstLog.Font = new Font("Consolas", 9.5F);
        //
        // lblAnnounce
        //
        lblAnnounce.Name = "lblAnnounce";
        lblAnnounce.Location = new Point(24, 645);
        lblAnnounce.Size = new Size(110, 25);
        lblAnnounce.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblAnnounce.Text = "Announcement";
        //
        // txtAnnounce
        //
        txtAnnounce.Name = "txtAnnounce";
        txtAnnounce.Location = new Point(138, 642);
        txtAnnounce.Size = new Size(788, 25);
        txtAnnounce.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        txtAnnounce.MaxLength = 500;
        txtAnnounce.PlaceholderText = "e.g. Final round starts in 5 minutes — Hard mode only!";
        //
        // btnAnnounce
        //
        btnAnnounce.Name = "btnAnnounce";
        btnAnnounce.Location = new Point(936, 638);
        btnAnnounce.Size = new Size(140, 32);
        btnAnnounce.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnAnnounce.FlatStyle = FlatStyle.Flat;
        btnAnnounce.FlatAppearance.BorderSize = 0;
        btnAnnounce.BackColor = Color.FromArgb(181, 161, 239);
        btnAnnounce.ForeColor = Color.FromArgb(23, 20, 40);
        btnAnnounce.Enabled = false;
        btnAnnounce.Text = "Broadcast";
        //
        // lblStats
        //
        lblStats.Name = "lblStats";
        lblStats.Location = new Point(24, 680);
        lblStats.Size = new Size(1052, 22);
        lblStats.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblStats.ForeColor = Color.FromArgb(146, 156, 174);
        lblStats.Text = "Ready";
        //
        // statsTimer
        //
        statsTimer.Interval = 1000;
        //
        // ServerForm
        //
        AcceptButton = btnAnnounce;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(16, 19, 25);
        ForeColor = Color.FromArgb(237, 240, 246);
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(1100, 712);
        MinimumSize = new Size(1000, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "ScoreForge Live Hub · Server";
        Controls.Add(lblTitle);
        Controls.Add(lblSubtitle);
        Controls.Add(lblAddress);
        Controls.Add(cboAddress);
        Controls.Add(lblPort);
        Controls.Add(txtPort);
        Controls.Add(btnStart);
        Controls.Add(btnStop);
        Controls.Add(lblStatus);
        Controls.Add(lblLocalIps);
        Controls.Add(lblClients);
        Controls.Add(lstClients);
        Controls.Add(btnPushBoard);
        Controls.Add(lblBoard);
        Controls.Add(gridBoard);
        Controls.Add(btnClearBoard);
        Controls.Add(lblLog);
        Controls.Add(lstLog);
        Controls.Add(lblAnnounce);
        Controls.Add(txtAnnounce);
        Controls.Add(btnAnnounce);
        Controls.Add(lblStats);
        ((System.ComponentModel.ISupportInitialize)gridBoard).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
