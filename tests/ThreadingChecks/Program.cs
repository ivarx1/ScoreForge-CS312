using System.Collections.Concurrent;
using ScoreForge.Desktop.Services;

int failures = 0;
void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) failures++; }

// Synchronous IProgress so the test sees every report immediately.
var reports = new ConcurrentQueue<ForecastProgress>();
var progress = new InlineProgress(reports.Enqueue);
var samples = new List<ScoreSample>();
var rng = new Random(7);
foreach (var (player, skill) in new[] { ("Ada", 900), ("Ben", 700), ("Cy", 500), ("Dee", 300) })
    for (int i = 0; i < 25; i++) samples.Add(new ScoreSample(player, "Reflex Rush", skill + rng.Next(-150, 150)));
samples.Add(new ScoreSample("Solo", "Quiz", 50));

var result = await ForecastEngine.RunAsync(samples, 400_000, 8, progress, CancellationToken.None);
Check(result.Consistent && result.SimulationsRun == 400_000, $"8 workers: {result.SimulationsRun:N0} simulations run, {result.SimulationsCounted:N0} counted (no lost updates)");
var rush = result.Rows.Where(r => r.Game == "Reflex Rush").ToList();
Check(Math.Abs(rush.Sum(r => r.WinChance) - 100) < 0.1, "win chances add up to 100 %");
Check(rush[0].Player == "Ada" && rush[^1].Player == "Dee", "strongest player ranked first");
Check(result.Rows.Single(r => r.Game == "Quiz").WinChance == 100, "single-player game handled");
Check(reports.Any(r => r.Percent == 100), "progress reported up to 100 %");
Check(reports.Count(r => r.Note != null) == 8, "every worker reported completion");
var threads = reports.Where(r => r.Note != null).Select(r => r.Note!.Split("thread ")[1].Split(')')[0]).Distinct().Count();
Check(threads > 1, $"work ran on {threads} different thread-pool threads");

using var cts = new CancellationTokenSource();
var slow = ForecastEngine.RunAsync(samples, 50_000_000, 4, new InlineProgress(p => { if (p.Percent >= 12) cts.Cancel(); }), cts.Token);
try { await slow; Check(false, "cancellation"); }
catch (OperationCanceledException) { Check(true, "cancellation stops the workers with OperationCanceledException"); }

var again = await ForecastEngine.RunAsync(samples, 50_000, 2, progress, CancellationToken.None);
Check(again.Consistent, "the operation can be started again after cancelling");

try { await ForecastEngine.RunAsync([], 50_000, 2, progress, CancellationToken.None); Check(false, "empty data rejected"); }
catch (InvalidOperationException) { Check(true, "empty data rejected with a readable error"); }

Console.WriteLine(failures == 0 ? "ALL THREADING CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
return failures == 0 ? 0 : 1;

sealed class InlineProgress(Action<ForecastProgress> handler) : IProgress<ForecastProgress>
{
    public void Report(ForecastProgress value) => handler(value);
}
