using System.Drawing;
using System.Windows.Forms;
namespace ScoreForge.Desktop.Forms;

partial class LiveHubForm
{
    private System.ComponentModel.IContainer? components;
    private Label lblHeading = null!;
    private Label lblInfo = null!;
    private Label lblHost = null!;
    private TextBox txtHost = null!;
    private Label lblPort = null!;
    private TextBox txtPort = null!;
    private Button btnConnect = null!;
    private Button btnDisconnect = null!;
    private Label lblStatus = null!;
    private Label lblHistory = null!;
    private ListBox lstHistory = null!;
    private Label lblBoard = null!;
    private DataGridView gridBoard = null!;
    private Label lblOnline = null!;
    private TextBox txtMessage = null!;
    private Button btnSend = null!;
    private Button btnShareBest = null!;
    private Button btnLeaderboard = null!;
    private Button btnPing = null!;
    private CheckBox chkAutoShare = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        lblHeading = new Label();
        lblInfo = new Label();
        lblHost = new Label();
        txtHost = new TextBox();
        lblPort = new Label();
        txtPort = new TextBox();
        btnConnect = new Button();
        btnDisconnect = new Button();
        lblStatus = new Label();
        lblHistory = new Label();
        lstHistory = new ListBox();
        lblBoard = new Label();
        gridBoard = new DataGridView();
        lblOnline = new Label();
        txtMessage = new TextBox();
        btnSend = new Button();
        btnShareBest = new Button();
        btnLeaderboard = new Button();
        btnPing = new Button();
        chkAutoShare = new CheckBox();
        ((System.ComponentModel.ISupportInitialize)gridBoard).BeginInit();
        SuspendLayout();
        //
        // lblHeading
        //
        lblHeading.Name = "lblHeading";
        lblHeading.Location = new Point(22, 12);
        lblHeading.Size = new Size(700, 40);
        lblHeading.Font = new Font("Segoe UI", 20F);
        lblHeading.ForeColor = Color.FromArgb(184, 239, 118);
        lblHeading.Text = "Live Hub · TCP client";
        //
        // lblInfo
        //
        lblInfo.Name = "lblInfo";
        lblInfo.Location = new Point(24, 52);
        lblInfo.Size = new Size(1000, 22);
        lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblInfo.ForeColor = Color.FromArgb(146, 156, 174);
        lblInfo.Text = "Connect to the ScoreForge Live Hub server to share Reflex Rush results, receive tournament announcements and see the live leaderboard.";
        //
        // lblHost
        //
        lblHost.Name = "lblHost";
        lblHost.Location = new Point(24, 92);
        lblHost.Size = new Size(110, 25);
        lblHost.Text = "Server address";
        //
        // txtHost
        //
        txtHost.Name = "txtHost";
        txtHost.Location = new Point(135, 89);
        txtHost.Size = new Size(170, 25);
        txtHost.MaxLength = 253;
        txtHost.Text = "127.0.0.1";
        //
        // lblPort
        //
        lblPort.Name = "lblPort";
        lblPort.Location = new Point(318, 92);
        lblPort.Size = new Size(40, 25);
        lblPort.Text = "Port";
        //
        // txtPort
        //
        txtPort.Name = "txtPort";
        txtPort.Location = new Point(360, 89);
        txtPort.Size = new Size(75, 25);
        txtPort.MaxLength = 5;
        txtPort.Text = "5600";
        //
        // btnConnect
        //
        btnConnect.Name = "btnConnect";
        btnConnect.Location = new Point(450, 85);
        btnConnect.Size = new Size(120, 32);
        btnConnect.FlatStyle = FlatStyle.Flat;
        btnConnect.FlatAppearance.BorderSize = 0;
        btnConnect.BackColor = Color.FromArgb(184, 239, 118);
        btnConnect.ForeColor = Color.FromArgb(23, 33, 19);
        btnConnect.Text = "Connect";
        //
        // btnDisconnect
        //
        btnDisconnect.Name = "btnDisconnect";
        btnDisconnect.Location = new Point(580, 85);
        btnDisconnect.Size = new Size(120, 32);
        btnDisconnect.FlatStyle = FlatStyle.Flat;
        btnDisconnect.FlatAppearance.BorderSize = 0;
        btnDisconnect.BackColor = Color.FromArgb(34, 41, 54);
        btnDisconnect.ForeColor = Color.FromArgb(237, 240, 246);
        btnDisconnect.Enabled = false;
        btnDisconnect.Text = "Disconnect";
        //
        // lblStatus
        //
        lblStatus.Name = "lblStatus";
        lblStatus.Location = new Point(715, 92);
        lblStatus.Size = new Size(310, 25);
        lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblStatus.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblStatus.ForeColor = Color.FromArgb(255, 147, 157);
        lblStatus.Text = "● Disconnected";
        //
        // lblHistory
        //
        lblHistory.Name = "lblHistory";
        lblHistory.Location = new Point(24, 132);
        lblHistory.Size = new Size(400, 22);
        lblHistory.ForeColor = Color.FromArgb(184, 239, 118);
        lblHistory.Text = "Communication history";
        //
        // lstHistory
        //
        lstHistory.Name = "lstHistory";
        lstHistory.Location = new Point(24, 156);
        lstHistory.Size = new Size(560, 380);
        lstHistory.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        lstHistory.BackColor = Color.FromArgb(25, 30, 39);
        lstHistory.ForeColor = Color.FromArgb(237, 240, 246);
        lstHistory.BorderStyle = BorderStyle.FixedSingle;
        lstHistory.HorizontalScrollbar = true;
        lstHistory.IntegralHeight = false;
        //
        // lblBoard
        //
        lblBoard.Name = "lblBoard";
        lblBoard.Location = new Point(600, 132);
        lblBoard.Size = new Size(420, 22);
        lblBoard.ForeColor = Color.FromArgb(184, 239, 118);
        lblBoard.Text = "Live tournament leaderboard (from server)";
        //
        // gridBoard
        //
        gridBoard.Name = "gridBoard";
        gridBoard.Location = new Point(600, 156);
        gridBoard.Size = new Size(425, 310);
        gridBoard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        gridBoard.AllowUserToAddRows = false;
        gridBoard.AllowUserToDeleteRows = false;
        gridBoard.ReadOnly = true;
        gridBoard.RowHeadersVisible = false;
        gridBoard.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridBoard.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridBoard.BackgroundColor = Color.FromArgb(25, 30, 39);
        gridBoard.BorderStyle = BorderStyle.None;
        //
        // lblOnline
        //
        lblOnline.Name = "lblOnline";
        lblOnline.Location = new Point(600, 474);
        lblOnline.Size = new Size(425, 62);
        lblOnline.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblOnline.ForeColor = Color.FromArgb(146, 156, 174);
        lblOnline.Text = "Online: —";
        //
        // txtMessage
        //
        txtMessage.Name = "txtMessage";
        txtMessage.Location = new Point(24, 548);
        txtMessage.Size = new Size(860, 25);
        txtMessage.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        txtMessage.MaxLength = 500;
        txtMessage.PlaceholderText = "Message to every connected player (e.g. \"Rematch on Hard?\")";
        //
        // btnSend
        //
        btnSend.Name = "btnSend";
        btnSend.Location = new Point(895, 544);
        btnSend.Size = new Size(130, 32);
        btnSend.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnSend.FlatStyle = FlatStyle.Flat;
        btnSend.FlatAppearance.BorderSize = 0;
        btnSend.BackColor = Color.FromArgb(181, 161, 239);
        btnSend.ForeColor = Color.FromArgb(23, 20, 40);
        btnSend.Enabled = false;
        btnSend.Text = "Send";
        //
        // btnShareBest
        //
        btnShareBest.Name = "btnShareBest";
        btnShareBest.Location = new Point(24, 588);
        btnShareBest.Size = new Size(200, 32);
        btnShareBest.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnShareBest.FlatStyle = FlatStyle.Flat;
        btnShareBest.FlatAppearance.BorderSize = 0;
        btnShareBest.BackColor = Color.FromArgb(34, 41, 54);
        btnShareBest.ForeColor = Color.FromArgb(237, 240, 246);
        btnShareBest.Enabled = false;
        btnShareBest.Text = "Share my best scores";
        //
        // btnLeaderboard
        //
        btnLeaderboard.Name = "btnLeaderboard";
        btnLeaderboard.Location = new Point(234, 588);
        btnLeaderboard.Size = new Size(200, 32);
        btnLeaderboard.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnLeaderboard.FlatStyle = FlatStyle.Flat;
        btnLeaderboard.FlatAppearance.BorderSize = 0;
        btnLeaderboard.BackColor = Color.FromArgb(34, 41, 54);
        btnLeaderboard.ForeColor = Color.FromArgb(237, 240, 246);
        btnLeaderboard.Enabled = false;
        btnLeaderboard.Text = "Request leaderboard";
        //
        // btnPing
        //
        btnPing.Name = "btnPing";
        btnPing.Location = new Point(444, 588);
        btnPing.Size = new Size(140, 32);
        btnPing.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnPing.FlatStyle = FlatStyle.Flat;
        btnPing.FlatAppearance.BorderSize = 0;
        btnPing.BackColor = Color.FromArgb(34, 41, 54);
        btnPing.ForeColor = Color.FromArgb(237, 240, 246);
        btnPing.Enabled = false;
        btnPing.Text = "Ping server";
        //
        // chkAutoShare
        //
        chkAutoShare.Name = "chkAutoShare";
        chkAutoShare.Location = new Point(600, 592);
        chkAutoShare.Size = new Size(425, 25);
        chkAutoShare.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        chkAutoShare.Checked = true;
        chkAutoShare.Text = "Automatically send every finished Reflex Rush round";
        //
        // LiveHubForm
        //
        AcceptButton = btnSend;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(16, 19, 25);
        ForeColor = Color.FromArgb(237, 240, 246);
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(1050, 636);
        MinimumSize = new Size(1000, 560);
        StartPosition = FormStartPosition.CenterParent;
        Text = "ScoreForge · Live Hub client (TCP)";
        Controls.Add(lblHeading);
        Controls.Add(lblInfo);
        Controls.Add(lblHost);
        Controls.Add(txtHost);
        Controls.Add(lblPort);
        Controls.Add(txtPort);
        Controls.Add(btnConnect);
        Controls.Add(btnDisconnect);
        Controls.Add(lblStatus);
        Controls.Add(lblHistory);
        Controls.Add(lstHistory);
        Controls.Add(lblBoard);
        Controls.Add(gridBoard);
        Controls.Add(lblOnline);
        Controls.Add(txtMessage);
        Controls.Add(btnSend);
        Controls.Add(btnShareBest);
        Controls.Add(btnLeaderboard);
        Controls.Add(btnPing);
        Controls.Add(chkAutoShare);
        ((System.ComponentModel.ISupportInitialize)gridBoard).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
