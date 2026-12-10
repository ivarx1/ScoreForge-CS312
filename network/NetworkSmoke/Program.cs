using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using ScoreForge.Network;

// End-to-end check of the Live Hub over real TCP sockets on the loopback address.
int failures = 0;
void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) failures++; }
async Task<bool> WaitFor(Func<bool> condition, int ms = 4000)
{
    var end = DateTime.Now.AddMilliseconds(ms);
    while (DateTime.Now < end) { if (condition()) return true; await Task.Delay(25); }
    return condition();
}

var server = new LiveHubServer();
var serverLog = new ConcurrentQueue<string>();
server.Log += serverLog.Enqueue;
server.Start(IPAddress.Loopback, 0);
int port = server.EndPoint!.Port;
Check(server.IsRunning, $"server listening on 127.0.0.1:{port}");

// Port already in use → SocketException
try { new LiveHubServer().Start(IPAddress.Loopback, port); Check(false, "second server on same port rejected"); }
catch (SocketException ex) { Check(ex.SocketErrorCode == SocketError.AddressAlreadyInUse, "second server on same port rejected (" + ex.SocketErrorCode + ")"); }

var inbox = new ConcurrentDictionary<string, ConcurrentQueue<HubMessage>>();
var reasons = new ConcurrentDictionary<string, string>();
async Task<LiveHubClient> Join(string name)
{
    var c = new LiveHubClient();
    var q = inbox.GetOrAdd(name, _ => new());
    c.MessageReceived += q.Enqueue;
    c.Disconnected += r => reasons[name] = r;
    await c.ConnectAsync("127.0.0.1", port, name, "player", CancellationToken.None);
    return c;
}
var a = await Join("Alice"); var b = await Join("Bob"); var c = await Join("Carol");
Check(await WaitFor(() => server.Clients().Count(x => x.Role == "player") == 3), "three clients connected and identified");
Check(await WaitFor(() => inbox["Alice"].Any(m => m.Type == HubTypes.Welcome)), "welcome received (server → client)");

await a.SendChatAsync("GG everyone");
Check(await WaitFor(() => inbox["Bob"].Any(m => m.Type == HubTypes.Chat && m.From == "Alice" && m.Text == "GG everyone")), "chat broadcast reached Bob");
Check(await WaitFor(() => inbox["Alice"].Any(m => m.Type == HubTypes.Ack && m.Text!.Contains("3 client"))), "sender got delivery confirmation (ack)");

// Concurrency: 3 clients × 40 scores at the same time → the shared leaderboard must count all 120 rounds.
await Task.WhenAll(new[] { a, b, c }.Select((cl, i) => Task.WhenAll(Enumerable.Range(1, 40).Select(n => cl.SendScoreAsync("Reflex Rush", n * 10 + i, "hard")))));
Check(await WaitFor(() => server.Leaderboard().Sum(s => s.Rounds) == 120), "120 concurrent score posts all recorded (lock protects leaderboard): " + server.Leaderboard().Sum(s => s.Rounds));
Check(server.Leaderboard().Single(s => s.Player == "Carol").Best == 402, "best score per player correct");
Check(await WaitFor(() => inbox["Bob"].Count(m => m.Type == HubTypes.ScoreFeed) == 120), "every score-feed frame arrived intact (no interleaved writes)");

await a.SendAsync(new HubMessage(HubTypes.Ping));
Check(await WaitFor(() => inbox["Alice"].Any(m => m.Type == HubTypes.Pong)), "ping → pong request/reply");

// One client leaves; the others keep working.
await b.DisconnectAsync();
Check(await WaitFor(() => server.Clients().Count == 2), "Bob removed from connected-client list");
Check(await WaitFor(() => reasons.ContainsKey("Bob")), "Bob's client reported disconnection: " + reasons.GetValueOrDefault("Bob"));
await c.SendChatAsync("still here");
Check(await WaitFor(() => inbox["Alice"].Any(m => m.Text == "still here")), "remaining clients still communicate");

// Invalid input is rejected with an error frame, not a crash.
await c.SendScoreAsync("", -5);
Check(await WaitFor(() => inbox["Carol"].Any(m => m.Type == HubTypes.Error)), "invalid score rejected with error message");

// Abrupt client crash (socket closed without bye) is detected.
var raw = new TcpClient(); await raw.ConnectAsync(IPAddress.Loopback, port);
Check(await WaitFor(() => server.Clients().Count == 3), "raw socket accepted");
raw.Close();
Check(await WaitFor(() => server.Clients().Count == 2), "abrupt disconnection detected and cleaned up");

// Server shutdown while clients are connected.
await server.StopAsync();
Check(!server.IsRunning && server.ClientCount == 0, "server stopped and released all connections");
Check(await WaitFor(() => reasons.ContainsKey("Alice") && reasons.ContainsKey("Carol")), "clients notified: " + reasons.GetValueOrDefault("Alice"));
Check(!a.IsConnected && !c.IsConnected, "client state restored to disconnected");

// Connecting to a stopped server fails cleanly.
try { await new LiveHubClient().ConnectAsync("127.0.0.1", port, "X", "player", CancellationToken.None); Check(false, "connect to stopped server fails"); }
catch (SocketException ex) { Check(true, "connect to stopped server fails with SocketException: " + ex.SocketErrorCode); }

// Restart + reconnect with the same client object.
server.Start(IPAddress.Loopback, port);
await a.ConnectAsync("127.0.0.1", port, "Alice", "player", CancellationToken.None);
Check(await WaitFor(() => server.Clients().Any(x => x.Name == "Alice")), "server restarted and client reconnected");
await a.DisconnectAsync();
await server.StopAsync();

Console.WriteLine(failures == 0 ? "ALL NETWORK CHECKS PASSED" : $"{failures} CHECK(S) FAILED");
return failures == 0 ? 0 : 1;
