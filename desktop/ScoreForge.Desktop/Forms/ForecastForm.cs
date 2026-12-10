using System.ComponentModel;
using System.Text;
using ScoreForge.Desktop.Services;

namespace ScoreForge.Desktop.Forms;

/// <summary>
/// Part I – multithreading / async demo integrated into ScoreForge:
/// - async event handlers + await (scores are downloaded with HttpClient, no UI blocking)
/// - Task.Run worker Tasks for the CPU-bound forecast (ForecastEngine)
/// - IProgress&lt;T&gt; / Progress&lt;T&gt; → ProgressBar, percentage and status label
/// - CancellationTokenSource / OperationCanceledException → Cancel button
/// - lock around shared counters (inside ForecastEngine) + consistency check shown to the user
/// - CSV export on a dedicated Thread that updates the UI with InvokeRequired / Invoke
/// The form is shown modeless, so the rest of ScoreForge stays usable while it works.
/// </summary>
public partial class ForecastForm : Form
{
    private readonly Func<Task<IReadOnlyList<ScoreSample>>>? loadScores;
    private CancellationTokenSource? cts;
    private ForecastResult? lastResult;
    private bool busy;

    public ForecastForm() { InitializeComponent(); }

    public ForecastForm(Func<Task<IReadOnlyList<ScoreSample>>> loadScores) : this()
    {
        this.loadScores = loadScores;
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
        numWorkers.Value = Math.Clamp(Environment.ProcessorCount, 1, 32);
        foreach (var (key, label) in new[] { ("game", "Game"), ("player", "Player"), ("plays", "Plays"), ("mean", "Average"), ("median", "Median"), ("std", "Std. dev."), ("best", "Best"), ("win", "Win chance %") })
            gridResults.Columns.Add(key, label);
        StyleGrid(gridResults);
        btnRun.Click += BtnRun_Click;
        btnCancel.Click += (_, _) => { if (cts is { IsCancellationRequested: false }) { cts.Cancel(); SetState("Cancelling… (workers stop at their next checkpoint)", Color.FromArgb(255, 214, 102)); } };
        btnExport.Click += BtnExport_Click;
        FormClosing += (_, _) => cts?.Cancel();   // never leave workers running for a closed window
        SetState("Ready", Color.FromArgb(184, 239, 118));
    }

    // ----------------------------------------------------------- report generation
    private async void BtnRun_Click(object? sender, EventArgs e)
    {
        if (busy || loadScores == null) return;
        int simulations = (int)numSimulations.Value, workers = (int)numWorkers.Value;
        BeginOperation();
        gridResults.Rows.Clear();
        lstLog.Items.Clear();
        cts = new CancellationTokenSource();
        // Created on the UI thread → its callback always runs on the UI thread.
        var reporter = new Progress<ForecastProgress>(OnProgress);
        try
        {
            SetState("Processing · downloading recorded scores over HTTP…", Color.FromArgb(255, 214, 102));
            IReadOnlyList<ScoreSample> samples = await loadScores();                 // async I/O, UI stays free
            cts.Token.ThrowIfCancellationRequested();
            Log($"Loaded {samples.Count} scores on the UI thread (id {Environment.CurrentManagedThreadId}). Starting {workers} worker task(s)…");

            ForecastResult result = await ForecastEngine.RunAsync(samples, simulations, workers, reporter, cts.Token);
            if (IsDisposed) return;
            lastResult = result;
            ShowResult(result);
            SetState($"Completed in {result.Elapsed.TotalSeconds:0.00} s · {result.SimulationsRun:N0} simulations", Color.FromArgb(184, 239, 118));
            lblSummary.Text = result.Consistent
                ? $"Consistency check PASSED: {result.SimulationsRun:N0} simulations run = {result.SimulationsCounted:N0} wins counted by {result.Workers} parallel workers (lock-protected)."
                : $"Consistency check FAILED: {result.SimulationsRun:N0} run vs {result.SimulationsCounted:N0} counted.";
        }
        catch (OperationCanceledException) when (cts?.IsCancellationRequested == true)
        {
            if (IsDisposed) return;
            SetState("Cancelled · no report was produced. Press Generate report to start again.", Color.FromArgb(255, 214, 102));
            Log("Operation cancelled by the user.");
            progress.Value = 0; lblPercent.Text = "0 %";
        }
        catch (Exception ex) when (ex is ApiFailure or HttpRequestException or InvalidOperationException or ArgumentException or TaskCanceledException)
        {
            if (IsDisposed) return;
            SetState("Failed · " + ex.Message, Color.FromArgb(255, 147, 157));
            Log("ERROR: " + ex.Message);
        }
        finally
        {
            cts?.Dispose(); cts = null;
            if (!IsDisposed) EndOperation();
        }
    }

    private void OnProgress(ForecastProgress p)
    {
        if (IsDisposed || !busy) return;
        if (p.Note != null) Log(p.Note);
        if (p.Percent < 0) return;
        progress.Value = Math.Clamp(p.Percent, 0, 100);
        lblPercent.Text = p.Percent + " %";
        SetState(p.Total > 0 ? $"In progress · {p.Stage} · {p.Done:N0} / {p.Total:N0} simulations" : "In progress · " + p.Stage, Color.FromArgb(255, 214, 102));
    }

    private void ShowResult(ForecastResult result)
    {
        gridResults.SuspendLayout();
        foreach (var r in result.Rows)
            gridResults.Rows.Add(r.Game, r.Player, r.Plays, r.Mean.ToString("0.0"), r.Median.ToString("0.#"), r.StdDev.ToString("0.0"), r.Best, r.WinChance.ToString("0.00"));
        gridResults.ResumeLayout();
        progress.Value = 100; lblPercent.Text = "100 %";
    }

    // ----------------------------------------------------------- export on a dedicated Thread
    private async void BtnExport_Click(object? sender, EventArgs e)
    {
        if (busy || lastResult == null) { MessageBox.Show(this, "Generate a report first.", "Export"); return; }
        using var dialog = new SaveFileDialog { Filter = "CSV files|*.csv", FileName = $"ScoreForge_forecast_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        BeginOperation();
        cts = new CancellationTokenSource();
        var token = cts.Token;
        var rows = lastResult.Rows;
        string path = dialog.FileName;
        var done = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        // A classic worker Thread (not the thread pool) writes the file line by line.
        var exporter = new Thread(() =>
        {
            string temp = path + ".tmp";
            try
            {
                using (var writer = new StreamWriter(temp, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine("Game,Player,Plays,Average,Median,StdDev,Best,WinChancePercent");
                    for (int i = 0; i < rows.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        var r = rows[i];
                        writer.WriteLine(string.Join(",", Csv(r.Game), Csv(r.Player), r.Plays, Inv(r.Mean), Inv(r.Median), Inv(r.StdDev), r.Best, Inv(r.WinChance)));
                        UpdateExportProgress(i + 1, rows.Count);          // InvokeRequired → Invoke
                    }
                }
                File.Move(temp, path, true);
                done.SetResult(rows.Count);
            }
            catch (OperationCanceledException ex) { TryDelete(temp); done.SetCanceled(ex.CancellationToken); }
            catch (Exception ex) { TryDelete(temp); done.SetException(ex); }
        })
        { IsBackground = true, Name = "ScoreForge CSV exporter" };
        exporter.Start();

        try
        {
            int written = await done.Task;                                    // await the Thread without blocking the UI
            SetState($"Completed · exported {written} rows to {Path.GetFileName(path)}", Color.FromArgb(184, 239, 118));
            Log($"Export thread '{exporter.Name}' wrote {written} rows to {path}.");
        }
        catch (OperationCanceledException) { SetState("Cancelled · export stopped, no partial file was kept.", Color.FromArgb(255, 214, 102)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetState("Failed · " + ex.Message, Color.FromArgb(255, 147, 157));
            MessageBox.Show(this, "Could not write the file: " + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            cts?.Dispose(); cts = null;
            if (!IsDisposed) EndOperation();
        }
    }

    /// <summary>Called on the exporter thread. Shows the classic InvokeRequired / Invoke pattern.</summary>
    private void UpdateExportProgress(int written, int total)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { Invoke(new Action(() => UpdateExportProgress(written, total))); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            return;
        }
        int percent = total == 0 ? 100 : written * 100 / total;
        progress.Value = percent;
        lblPercent.Text = percent + " %";
        SetState($"In progress · exporting row {written} of {total}", Color.FromArgb(255, 214, 102));
    }

    // ----------------------------------------------------------- helpers
    private void BeginOperation()
    {
        busy = true;
        btnRun.Enabled = btnExport.Enabled = numSimulations.Enabled = numWorkers.Enabled = false;
        btnCancel.Enabled = true;
        progress.Value = 0; lblPercent.Text = "0 %";
    }

    private void EndOperation()
    {
        busy = false;
        btnRun.Enabled = numSimulations.Enabled = numWorkers.Enabled = true;
        btnExport.Enabled = lastResult != null;
        btnCancel.Enabled = false;
    }

    private void SetState(string text, Color color) { lblState.Text = text; lblState.ForeColor = color; }

    private void Log(string text)
    {
        lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss.fff}] {text}");
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }

    private static string Inv(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>CSV quoting plus spreadsheet-formula protection.</summary>
    private static string Csv(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static void TryDelete(string file)
    {
        try { if (File.Exists(file)) File.Delete(file); }
        catch (IOException) { /* temp file is harmless; it will be overwritten next time */ }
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
