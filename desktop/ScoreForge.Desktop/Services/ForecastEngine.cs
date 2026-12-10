namespace ScoreForge.Desktop.Services;

/// <summary>One recorded result taken from the score database (/api/scores).</summary>
public sealed record ScoreSample(string Player, string Game, int Points);

/// <summary>One row of the generated report.</summary>
public sealed record PlayerForecast(string Game, string Player, int Plays, double Mean, double Median, double StdDev, int Best, double WinChance);

/// <summary>Progress message sent from worker threads to the UI through IProgress&lt;T&gt;.</summary>
public sealed record ForecastProgress(int Percent, long Done, long Total, string Stage, string? Note = null);

public sealed record ForecastResult(IReadOnlyList<PlayerForecast> Rows, long SimulationsRun, long SimulationsCounted, int Workers, TimeSpan Elapsed)
{
    /// <summary>True when the lock-protected shared counters add up exactly (no lost updates).</summary>
    public bool Consistent => SimulationsRun == SimulationsCounted;
}

/// <summary>
/// "Tournament forecast" report: per-player statistics for every game plus a Monte-Carlo
/// simulation that estimates each player's chance of winning the next tournament round.
///
/// Multithreading design
/// - The whole job is CPU-bound, so it runs on thread-pool worker threads (Task.Run), never on the UI thread.
/// - For every game the simulations are split between N worker Tasks that run in parallel.
/// - Workers count wins in a private array and merge it into the SHARED win table in batches.
///   The shared table and the shared "completed" counter are protected by one lock (critical section),
///   so concurrent merges cannot lose updates. The final consistency check proves it.
/// - Cooperative cancellation: every batch calls token.ThrowIfCancellationRequested().
/// - Progress: workers call IProgress&lt;T&gt;.Report; Progress&lt;T&gt; created on the UI thread
///   marshals the callback back to the UI thread automatically.
/// </summary>
public static class ForecastEngine
{
    private const int BatchSize = 20_000;

    public static async Task<ForecastResult> RunAsync(IReadOnlyList<ScoreSample> samples, int simulationsPerGame, int workers,
        IProgress<ForecastProgress> progress, CancellationToken token)
    {
        if (samples.Count == 0) throw new InvalidOperationException("There are no recorded scores to analyse yet.");
        if (simulationsPerGame < 1_000) throw new ArgumentOutOfRangeException(nameof(simulationsPerGame), "Use at least 1,000 simulations.");
        workers = Math.Clamp(workers, 1, 64);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        // ---- Stage 1: descriptive statistics (CPU work on a worker thread) ----
        progress.Report(new(0, 0, 0, "Calculating statistics"));
        var stats = await Task.Run(() => BuildStatistics(samples, token), token);

        // ---- Stage 2: Monte-Carlo simulation, games with at least two players ----
        var games = stats.GroupBy(s => s.Game).Where(g => g.Count() >= 2).ToList();
        long total = (long)simulationsPerGame * games.Count;
        var sync = new object();          // protects 'completed', 'lastPercent' and every shared win table
        long completed = 0;
        int lastPercent = -1;
        var winTables = new Dictionary<string, long[]>();

        foreach (var game in games)
        {
            token.ThrowIfCancellationRequested();
            var players = game.ToArray();
            int[][] history = players.Select(p => samples.Where(s => s.Game == p.Game && s.Player == p.Player).Select(s => s.Points).ToArray()).ToArray();
            long[] sharedWins = new long[players.Length];
            lock (sync) winTables[game.Key] = sharedWins;

            int share = simulationsPerGame / workers, remainder = simulationsPerGame % workers;
            var tasks = Enumerable.Range(0, workers).Select(w => Task.Run(() =>
            {
                int mine = share + (w < remainder ? 1 : 0);
                var rng = new Random(HashCode.Combine(game.Key, w, Environment.TickCount));
                long[] localWins = new long[players.Length];
                int pending = 0;
                for (int i = 0; i < mine; i++)
                {
                    localWins[SimulateOneRound(history, rng)]++;
                    if (++pending == BatchSize || i == mine - 1)
                    {
                        token.ThrowIfCancellationRequested();       // cooperative cancellation point
                        int percent; long doneNow;
                        lock (sync)                                  // critical section: shared table + shared counter
                        {
                            for (int p = 0; p < localWins.Length; p++) { sharedWins[p] += localWins[p]; localWins[p] = 0; }
                            completed += pending;
                            doneNow = completed;
                            percent = (int)(10 + 90 * doneNow / total);
                            if (percent <= lastPercent) percent = -1; else lastPercent = percent;
                        }
                        pending = 0;
                        if (percent >= 0) progress.Report(new(percent, doneNow, total, "Simulating " + game.Key));
                    }
                }
                progress.Report(new(-1, 0, total, "Worker", $"Worker {w + 1} (thread {Environment.CurrentManagedThreadId}) finished {mine:N0} simulations of {game.Key}."));
            }, token)).ToArray();

            await Task.WhenAll(tasks);
        }

        // ---- Stage 3: combine the results ----
        long counted;
        Dictionary<string, long[]> finalTables;
        lock (sync) { counted = winTables.Values.Sum(t => t.Sum()); finalTables = winTables.ToDictionary(k => k.Key, v => v.Value.ToArray()); }
        var rows = stats.Select(s =>
        {
            double chance = 100;
            if (finalTables.TryGetValue(s.Game, out var wins))
            {
                int index = stats.Where(x => x.Game == s.Game).ToList().IndexOf(s);
                chance = 100.0 * wins[index] / Math.Max(1, wins.Sum());
            }
            return s with { WinChance = Math.Round(chance, 2) };
        }).OrderBy(r => r.Game).ThenByDescending(r => r.WinChance).ThenByDescending(r => r.Best).ToList();

        long run; lock (sync) run = completed;
        progress.Report(new(100, run, total, "Completed"));
        return new ForecastResult(rows, run, counted, workers, watch.Elapsed);
    }

    /// <summary>One simulated tournament round: every player plays once, sampled from their own history ±15 % form.</summary>
    private static int SimulateOneRound(int[][] history, Random rng)
    {
        int winner = 0; double bestScore = double.MinValue;
        for (int p = 0; p < history.Length; p++)
        {
            int[] h = history[p];
            double score = h[rng.Next(h.Length)] * (0.85 + 0.30 * rng.NextDouble());
            if (score > bestScore) { bestScore = score; winner = p; }
        }
        return winner;
    }

    private static List<PlayerForecast> BuildStatistics(IReadOnlyList<ScoreSample> samples, CancellationToken token)
    {
        var result = new List<PlayerForecast>();
        foreach (var group in samples.GroupBy(s => (s.Game, s.Player)).OrderBy(g => g.Key.Game).ThenBy(g => g.Key.Player))
        {
            token.ThrowIfCancellationRequested();
            int[] values = group.Select(s => s.Points).OrderBy(v => v).ToArray();
            double mean = values.Average();
            double median = values.Length % 2 == 1 ? values[values.Length / 2] : (values[values.Length / 2 - 1] + values[values.Length / 2]) / 2.0;
            double std = Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / values.Length);
            result.Add(new PlayerForecast(group.Key.Game, group.Key.Player, values.Length, Math.Round(mean, 1), median, Math.Round(std, 1), values[^1], 0));
        }
        return result;
    }
}
