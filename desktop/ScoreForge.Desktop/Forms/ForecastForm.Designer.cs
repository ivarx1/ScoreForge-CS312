using System.Drawing;
using System.Windows.Forms;
namespace ScoreForge.Desktop.Forms;

partial class ForecastForm
{
    private System.ComponentModel.IContainer? components;
    private Label lblHeading = null!;
    private Label lblInfo = null!;
    private Label lblSimulations = null!;
    private NumericUpDown numSimulations = null!;
    private Label lblWorkers = null!;
    private NumericUpDown numWorkers = null!;
    private Button btnRun = null!;
    private Button btnCancel = null!;
    private Button btnExport = null!;
    private ProgressBar progress = null!;
    private Label lblPercent = null!;
    private Label lblState = null!;
    private DataGridView gridResults = null!;
    private Label lblLog = null!;
    private ListBox lstLog = null!;
    private Label lblSummary = null!;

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
        lblSimulations = new Label();
        numSimulations = new NumericUpDown();
        lblWorkers = new Label();
        numWorkers = new NumericUpDown();
        btnRun = new Button();
        btnCancel = new Button();
        btnExport = new Button();
        progress = new ProgressBar();
        lblPercent = new Label();
        lblState = new Label();
        gridResults = new DataGridView();
        lblLog = new Label();
        lstLog = new ListBox();
        lblSummary = new Label();
        ((System.ComponentModel.ISupportInitialize)numSimulations).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numWorkers).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridResults).BeginInit();
        SuspendLayout();
        //
        // lblHeading
        //
        lblHeading.Name = "lblHeading";
        lblHeading.Location = new Point(22, 12);
        lblHeading.Size = new Size(700, 40);
        lblHeading.Font = new Font("Segoe UI", 20F);
        lblHeading.ForeColor = Color.FromArgb(184, 239, 118);
        lblHeading.Text = "Tournament forecast report";
        //
        // lblInfo
        //
        lblInfo.Name = "lblInfo";
        lblInfo.Location = new Point(24, 52);
        lblInfo.Size = new Size(1000, 22);
        lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblInfo.ForeColor = Color.FromArgb(146, 156, 174);
        lblInfo.Text = "Statistics for every player and game, plus a Monte-Carlo simulation of the next tournament round. Runs on background worker threads.";
        //
        // lblSimulations
        //
        lblSimulations.Name = "lblSimulations";
        lblSimulations.Location = new Point(24, 92);
        lblSimulations.Size = new Size(150, 25);
        lblSimulations.Text = "Simulations per game";
        //
        // numSimulations
        //
        numSimulations.Name = "numSimulations";
        numSimulations.Location = new Point(178, 89);
        numSimulations.Size = new Size(130, 25);
        numSimulations.Minimum = new decimal(new int[] { 10000, 0, 0, 0 });
        numSimulations.Maximum = new decimal(new int[] { 50000000, 0, 0, 0 });
        numSimulations.Increment = new decimal(new int[] { 500000, 0, 0, 0 });
        numSimulations.Value = new decimal(new int[] { 3000000, 0, 0, 0 });
        numSimulations.ThousandsSeparator = true;
        //
        // lblWorkers
        //
        lblWorkers.Name = "lblWorkers";
        lblWorkers.Location = new Point(325, 92);
        lblWorkers.Size = new Size(105, 25);
        lblWorkers.Text = "Worker tasks";
        //
        // numWorkers
        //
        numWorkers.Name = "numWorkers";
        numWorkers.Location = new Point(430, 89);
        numWorkers.Size = new Size(60, 25);
        numWorkers.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numWorkers.Maximum = new decimal(new int[] { 32, 0, 0, 0 });
        numWorkers.Value = new decimal(new int[] { 4, 0, 0, 0 });
        //
        // btnRun
        //
        btnRun.Name = "btnRun";
        btnRun.Location = new Point(510, 85);
        btnRun.Size = new Size(150, 32);
        btnRun.FlatStyle = FlatStyle.Flat;
        btnRun.FlatAppearance.BorderSize = 0;
        btnRun.BackColor = Color.FromArgb(184, 239, 118);
        btnRun.ForeColor = Color.FromArgb(23, 33, 19);
        btnRun.Text = "Generate report";
        //
        // btnCancel
        //
        btnCancel.Name = "btnCancel";
        btnCancel.Location = new Point(670, 85);
        btnCancel.Size = new Size(110, 32);
        btnCancel.FlatStyle = FlatStyle.Flat;
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.BackColor = Color.FromArgb(34, 41, 54);
        btnCancel.ForeColor = Color.FromArgb(237, 240, 246);
        btnCancel.Enabled = false;
        btnCancel.Text = "Cancel";
        //
        // btnExport
        //
        btnExport.Name = "btnExport";
        btnExport.Location = new Point(790, 85);
        btnExport.Size = new Size(150, 32);
        btnExport.FlatStyle = FlatStyle.Flat;
        btnExport.FlatAppearance.BorderSize = 0;
        btnExport.BackColor = Color.FromArgb(181, 161, 239);
        btnExport.ForeColor = Color.FromArgb(23, 20, 40);
        btnExport.Enabled = false;
        btnExport.Text = "Export CSV…";
        //
        // progress
        //
        progress.Name = "progress";
        progress.Location = new Point(24, 130);
        progress.Size = new Size(916, 22);
        progress.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        progress.Minimum = 0;
        progress.Maximum = 100;
        //
        // lblPercent
        //
        lblPercent.Name = "lblPercent";
        lblPercent.Location = new Point(950, 130);
        lblPercent.Size = new Size(74, 22);
        lblPercent.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblPercent.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblPercent.Text = "0 %";
        //
        // lblState
        //
        lblState.Name = "lblState";
        lblState.Location = new Point(24, 158);
        lblState.Size = new Size(1000, 22);
        lblState.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblState.ForeColor = Color.FromArgb(184, 239, 118);
        lblState.Text = "Ready";
        //
        // gridResults
        //
        gridResults.Name = "gridResults";
        gridResults.Location = new Point(24, 188);
        gridResults.Size = new Size(1000, 270);
        gridResults.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        gridResults.AllowUserToAddRows = false;
        gridResults.AllowUserToDeleteRows = false;
        gridResults.ReadOnly = true;
        gridResults.RowHeadersVisible = false;
        gridResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        gridResults.BackgroundColor = Color.FromArgb(25, 30, 39);
        gridResults.BorderStyle = BorderStyle.None;
        //
        // lblLog
        //
        lblLog.Name = "lblLog";
        lblLog.Location = new Point(24, 466);
        lblLog.Size = new Size(400, 22);
        lblLog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblLog.ForeColor = Color.FromArgb(184, 239, 118);
        lblLog.Text = "Worker activity";
        //
        // lstLog
        //
        lstLog.Name = "lstLog";
        lstLog.Location = new Point(24, 490);
        lstLog.Size = new Size(1000, 120);
        lstLog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstLog.BackColor = Color.FromArgb(25, 30, 39);
        lstLog.ForeColor = Color.FromArgb(237, 240, 246);
        lstLog.BorderStyle = BorderStyle.FixedSingle;
        lstLog.HorizontalScrollbar = true;
        lstLog.IntegralHeight = false;
        lstLog.Font = new Font("Consolas", 9.5F);
        //
        // lblSummary
        //
        lblSummary.Name = "lblSummary";
        lblSummary.Location = new Point(24, 618);
        lblSummary.Size = new Size(1000, 24);
        lblSummary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblSummary.ForeColor = Color.FromArgb(146, 156, 174);
        lblSummary.Text = "The window stays responsive while the report runs: move it, scroll the grid or keep using ScoreForge.";
        //
        // ForecastForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(16, 19, 25);
        ForeColor = Color.FromArgb(237, 240, 246);
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(1050, 652);
        MinimumSize = new Size(980, 560);
        StartPosition = FormStartPosition.CenterParent;
        Text = "ScoreForge · Tournament forecast (background processing)";
        Controls.Add(lblHeading);
        Controls.Add(lblInfo);
        Controls.Add(lblSimulations);
        Controls.Add(numSimulations);
        Controls.Add(lblWorkers);
        Controls.Add(numWorkers);
        Controls.Add(btnRun);
        Controls.Add(btnCancel);
        Controls.Add(btnExport);
        Controls.Add(progress);
        Controls.Add(lblPercent);
        Controls.Add(lblState);
        Controls.Add(gridResults);
        Controls.Add(lblLog);
        Controls.Add(lstLog);
        Controls.Add(lblSummary);
        ((System.ComponentModel.ISupportInitialize)numSimulations).EndInit();
        ((System.ComponentModel.ISupportInitialize)numWorkers).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridResults).EndInit();
        ResumeLayout(false);
    }
}
