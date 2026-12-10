# Phase 3 · Multithreading, Asynchronous Programming & TCP Network Application

Group 39 · CS312 Modern Development Tools · ScoreForge (Simple Game Score Management System)

This phase adds two modules to the real ScoreForge project. They are not separate lab exercises.

| Module | Where | What it does for ScoreForge |
|---|---|---|
| **Tournament forecast** (Part I) | `desktop/ScoreForge.Desktop/Forms/ForecastForm.cs`, `Services/ForecastEngine.cs` | Downloads every recorded score, computes per-player statistics and runs a parallel Monte-Carlo simulation of the next tournament round to estimate each player's win chance. Exports the report to CSV. |
| **Live Hub** (Part II) | Server: `network/ScoreForge.Server` · Client: `desktop/ScoreForge.Desktop/Forms/LiveHubForm.cs` · Shared protocol: `network/ScoreForge.Network` | A TCP tournament hub. Desktop clients send finished Reflex Rush rounds and their best scores. The server ranks them on a live leaderboard and broadcasts every result and the new leaderboard to all clients. The operator can broadcast announcements, and players can send messages to everyone. |

The SQL Server / ADO.NET module (Phase 2) now also runs its database calls with `Task.Run` + `await`, so the *Score reviews* window no longer freezes while LocalDB starts.

---

## 1. Build and run

Requirements: Windows, Visual Studio 2022 17.8+ with **.NET desktop development**, .NET 8 SDK, Python 3.10+ on PATH (used by the existing game backend). SQL Server Express LocalDB is needed only for the Score reviews window.

1. Open `ScoreForge.Desktop.sln` and choose **Build → Build Solution**.
2. Solution layout:

   ```text
   ScoreForge.Desktop        WinForms app: login, game, CRUD, charts, ADO.NET, Forecast window, Live Hub client
   network/
     ScoreForge.Network      Class library: protocol, framing, LiveHubServer, LiveHubClient (no UI)
     ScoreForge.Server       WinForms app: Live Hub TCP server
   tests/
     NetworkSmoke            Console test: real TCP server and clients on 127.0.0.1
     ThreadingChecks         Console test: forecast engine (parallel workers, lock, cancel)
   ```

3. Run both applications together: right-click the solution → **Configure Startup Projects…** → **Multiple startup projects** → set **ScoreForge.Server** and **ScoreForge.Desktop** to *Start*, then press **F5**.
   Alternatively double-click `RUN_SERVER.bat` and `RUN_DESKTOP.bat`.
4. To get a **second client**, start ScoreForge.Desktop a second time (from Explorer: `desktop\ScoreForge.Desktop\bin\Debug\net8.0-windows\ScoreForge.Desktop.exe`, or with `RUN_DESKTOP.bat` again). Sign in as `player1` in one window and `player2` in the other, all with password `Player@12345`. The admin is `admin` / `Admin@12345`.

### Database setup

Nothing changed from Phase 2:
- The game data uses SQLite, which the backend creates automatically at `%LOCALAPPDATA%\ScoreForge\scoreforge.db`.
- Score reviews use SQL Server LocalDB `(localdb)\MSSQLLocalDB`. The database `ScoreForgeReviews` and its tables are created on first use from `desktop/ScoreForge.Desktop/Database/Schema.sql`. To use another instance, set the environment variable `SCOREFORGE_SQL_INSTANCE`.

### IP address and port

| Setting | Default | Notes |
|---|---|---|
| Server listen address | `127.0.0.1` (loopback) | Choose `0.0.0.0` in the server to accept clients from other PCs on the same LAN. The server window lists this PC's LAN IPs. Allow the port in Windows Firewall. |
| Port | `5600` | Any free port from 1024 to 65535. Client and server must use the same port. |
| Client server address | `127.0.0.1` | On another PC, enter the server PC's LAN IP, for example `192.168.1.20`. |

---

## 2. Starting the server and connecting clients

1. In **ScoreForge Live Hub · Server**, keep `127.0.0.1` and port `5600`, then press **Start server**. The status shows *Listening on 127.0.0.1:5600* and the log shows *Server started*.
2. In ScoreForge Desktop, sign in, then press **Live hub · TCP** in the header. Keep `127.0.0.1` and `5600`, then press **Connect**.
3. The client shows *Welcome… You are client #1* and the server's *Connected clients* list shows the player.
4. Repeat from a second desktop instance. Both clients now appear in the server's list and in each client's *Online* line.

---

## 3. Part I – Multithreading and asynchronous programming

Open **Forecast · threads** from the header of the main window (available to every role).

| Requirement | Implementation |
|---|---|
| UI thread vs worker threads | The UI thread only reads inputs and updates controls. The statistics stage and simulation run on thread-pool workers through `Task.Run`. Each worker writes a line with its managed thread id to the *Worker activity* list. |
| Creating and starting a `Thread` | CSV export runs on a dedicated `new Thread(...) { IsBackground = true }.Start()`. It is awaited through a `TaskCompletionSource`. |
| `Task`, `Task.Run`, `async`/`await` | `ForecastEngine.RunAsync` starts N worker Tasks per game and awaits `Task.WhenAll`. Scores are downloaded with an awaited `HttpClient` call. Button handlers are `async void` event handlers. |
| Responsive GUI | The forecast window is modeless, so you can move it, scroll the grid and keep using ScoreForge (even play Reflex Rush) while a 50,000,000-simulation run is in progress. There is no `Thread.Sleep`, `.Wait()` or `.Result` on the UI thread. |
| Thread-safe updates | `Progress<ForecastProgress>` is created on the UI thread and updates the ProgressBar, percentage label, status label and ListBox. The export thread uses `InvokeRequired` + `Invoke` (`UpdateExportProgress`). The network windows use `InvokeRequired` + `BeginInvoke` (`OnUi`). |
| Progress reporting | The bar and percentage are calculated from simulations actually completed out of the total. The status label moves through *Ready → Processing → In progress → Completed / Cancelled / Failed*. |
| Cancellation | **Cancel** calls `CancellationTokenSource.Cancel()`. Every worker calls `token.ThrowIfCancellationRequested()` after each batch. The resulting `OperationCanceledException` is caught on its own. The GUI is restored, and **Generate report** can start again. The export can also be cancelled, and its partial temp file is deleted. Closing the window cancels running work. |
| Synchronization / race prevention | All workers merge their local win counts into the **shared win table** and the **shared completed counter** inside `lock (sync)`. After the run, the window shows a consistency check: *simulations run = wins counted*. Without the lock, lost updates would make these differ. |
| Exception handling | The handlers use `try/catch/finally`. Cancellation (`OperationCanceledException`) is handled separately from failures such as HTTP or API errors, no data, or IO errors. `finally` disposes the CTS and re-enables the controls. |
| Also: ADO.NET off the UI thread | `ReviewForm` runs `Initialize`, `List`, `CountApproved` and `Change` inside `await Task.Run(...)`, and disables its toolbars while busy. |

## 4. Part II – TCP network application (Live Hub)

| Requirement | Implementation |
|---|---|
| Client/Server architecture | Server: `ScoreForge.Server` (`ServerForm` + `LiveHubServer`). Client: ScoreForge.Desktop → `LiveHubForm` + `LiveHubClient`. They share the protocol library `ScoreForge.Network`. |
| TcpListener | `new TcpListener(address, port)`, `Start()`, then an accept loop calling `AcceptTcpClientAsync(token)`, and `Stop()` |
| TcpClient | `ConnectAsync(host, port, token)` with a 6-second timeout, `GetStream()`, `Close()` |
| NetworkStream, bytes, UTF-8 | `HubFraming.WriteAsync / ReadAsync` call `NetworkStream.WriteAsync / ReadAsync` with byte arrays. JSON payloads are encoded with `Encoding.UTF8.GetBytes` and decoded with `Encoding.UTF8.GetString`. |
| Message framing | Each message is sent as a 4-byte big-endian length followed by the UTF-8 JSON. `ReadExactAsync` loops until the whole frame has arrived, so split or merged TCP segments are handled. |
| Bidirectional | Client → server: `hello`, `chat`, `score`, `leaderboard?`, `ping`, `bye`. Server → client: `welcome`, `ack` (confirmation with your live rank), `chat` (relay), `announce`, `score-feed`, `leaderboard`, `clients`, `pong`, `error`, `shutdown`. |
| Continuous communication | One connection carries many messages. The client has a background receive loop, and the server has one receive loop per client. |
| Multi-client | Every accepted client gets its own `Task.Run(HandleClientAsync)`. One client disconnecting doesn't affect the others. |
| Connected-client synchronization | `Dictionary<int, ClientSession>` is protected by `lock (clientsLock)`, and the live leaderboard by `lock (boardLock)`. Broadcasts copy the list inside the lock and send outside it. Each client has a `SemaphoreSlim` write lock, so concurrent broadcasts never interleave bytes in one stream. |
| Echo / response / broadcast | `ack` confirms every message and score ("your best is 2,450, live rank 1 of 3"). Chat and scores are broadcast to everyone, and the operator's **Broadcast** button sends announcements. **Push leaderboard to all** is a server-initiated push. **Ping server** measures the round-trip time. |
| Integration with the project | A finished Reflex Rush round is sent to the hub automatically (`MainForm.PollRoundAsync` → `LiveHubForm.ShareRoundAsync`). **Share my best scores** sends the player's best result per game from the score database. |
| Thread-safe network GUI | Server and client events are raised on network Tasks, and `OnUi` uses `InvokeRequired` → `BeginInvoke` before touching the ListBox, DataGridView or Labels. |
| Status and logging | Server log entries include *Server started / Listening / Client #n connected / identified / Message from… / Score from… / disconnected / Server stopped*, plus send errors. The client history shows connected, welcome, messages, scores, announcements, connection failures and disconnection reasons. |
| Graceful shutdown | Server **Stop**: sends a `shutdown` frame to every client, cancels the CTS, calls `listener.Stop()`, closes every `TcpClient` and awaits all client Tasks. It can be started again afterwards. Client **Disconnect**: sends `bye`, cancels the receive loop and closes the socket. It can connect again. Closing either window does the same cleanup. |
| Input validation | Validation covers: empty address, a non-numeric or out-of-range port, empty or over-500-character messages, sending while disconnected, starting a running server, connecting an already connected client and a score without a game or with invalid points (validated by the server). Buttons are enabled or disabled from the connection state. |
| Network exceptions | `SocketException` is handled for *ConnectionRefused* (server not running or wrong port), *HostNotFound* (wrong address), *AddressAlreadyInUse* (port in use) and unreachable hosts. A connect timeout is handled too. `IOException` covers a lost connection or an unexpected disconnect, and `InvalidDataException` covers a corrupt frame. Each case shows a readable message and restores the GUI. |

## 5. Tests

From the repository root, on any OS with the .NET 8 SDK:

```text
dotnet run --project network/NetworkSmoke
dotnet run --project tests/ThreadingChecks
python -m unittest discover -s tests
```

`NetworkSmoke` (21 checks) uses real sockets to test: the server starting, a port already in use, 3 simultaneous clients, welcome, chat broadcast with ack, 120 concurrent score posts all counted, intact frames, ping/pong, one client leaving while others continue, invalid input, an abrupt socket close, server shutdown with clients connected, connecting to a stopped server, and restart with reconnect.
`ThreadingChecks` (10 checks) tests: 8 parallel workers with no lost updates, correct ranking, progress up to 100 %, several worker threads, cancellation, restart after cancel, and empty data.

### Manual demonstration checklist (Windows)

1. Start the server. Start two desktop clients as `player1` and `player2` and connect both. The server lists 2 clients.
2. Send a message from player1. player2 receives it, and player1 gets a *delivered to 2 client(s)* ack.
3. player1 plays a Reflex Rush round. When it finishes, the score appears on the server leaderboard and in both clients' feed and leaderboard.
4. Type an announcement in the server and press **Broadcast**. Both clients show *[ANNOUNCEMENT]*.
5. Disconnect player2. The server logs it, and player1 keeps working. Reconnect player2.
6. Start a second server on the same port to see the *Port in use* message. Connect a client to port 5999 to see *Connection refused*.
7. Stop the server while clients are connected. The clients show *Server stopped…* and their Connect button is enabled again. Start the server again and reconnect.
8. Open **Forecast · threads** with 20,000,000 simulations. While it runs, move the window and play a round in the main window. Press **Cancel** to see *Cancelled*, then **Generate report** again to see *Completed* and *Consistency check PASSED*. Finally use **Export CSV…**.
