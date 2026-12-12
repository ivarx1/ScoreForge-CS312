# ScoreForge · CS312 Group 39

**Simple Game Score Management System (Project 97)** · CS312 Modern Development Tools

ScoreForge is a C# Windows Forms application for running small game tournaments. It manages players, games and scores, ranks players with charts, includes a playable reaction game (*Reflex Rush*), reviews scores in SQL Server through ADO.NET, produces a multithreaded tournament forecast report, and shares results between PCs in real time through a TCP client/server Live Hub.

Full project documentation with screenshots: **[docs/CS312_Team39_Documentation.pdf](docs/CS312_Team39_Documentation.pdf)**.

---

## A. Problem definition & requirements

### Project name
**ScoreForge**: Simple Game Score Management System.

### Project description
A database-driven Windows Forms desktop system that records, validates, ranks and visualises game scores. Players play Reflex Rush inside the application and their results are saved automatically. Administrators manage the tournament, and an organiser PC receives live results from every player over TCP.

### Problem definition
Small gaming events usually track results in chats and spreadsheets:
- Scores are typed by hand, so they get lost, duplicated or changed, and nobody knows the official ranking.
- Nobody can see the leaderboard update during the event.
- A score reported by a player cannot be trusted.
- Only four players can play at once. When many join at the same moment, a naive program can admit a fifth (race condition).
- Long calculations or database work freeze the window.
- Results produced on one PC do not reach the organiser or the other players.

### Project objectives
1. Store every player, game and score in a database with validation and an audit trail.
2. Let the system, not the player, calculate game scores.
3. Show rankings, statistics and charts that update automatically.
4. Enforce a four-seat arena safely under simultaneous requests.
5. Keep the GUI responsive by running heavy work on background threads with progress and cancellation.
6. Share results, announcements and the live leaderboard between PCs with a TCP client/server application.

### Target users & main actors
| Actor | What they do |
|---|---|
| **Administrator** (tournament organiser) | Manages players and games, edits and deletes scores, exports CSV, views the activity log, runs the concurrency lab, reviews scores in SQL Server, and runs the Live Hub server. |
| **Player** | Signs in, plays Reflex Rush, views personal history, leaderboards and analytics, joins the arena, and connects to the Live Hub. |
| **Live Hub server** (system actor) | Accepts TCP clients, ranks incoming scores and broadcasts updates. |

### Main functional requirements
- FR1 · Login with roles (admin / player), change password, sign out.
- FR2 · Players: add, edit, disable, delete, search.
- FR3 · Games: add, edit, archive, delete, search, with a maximum valid score.
- FR4 · Scores: add, edit, delete, search and filter, export to CSV.
- FR5 · Play Reflex Rush (easy / normal / hard); the server calculates and saves the score.
- FR6 · Leaderboard and analytics per game, with bar charts.
- FR7 · Live arena limited to four seats, with a concurrency test.
- FR8 · Score reviews in SQL Server (create / update / delete / search, transactions, rollback preview).
- FR9 · Tournament forecast report on background threads, with progress, cancellation and CSV export.
- FR10 · TCP Live Hub: connect, chat, send scores, receive the live leaderboard, announcements, ping and graceful disconnect.
- FR11 · Input validation and clear error messages everywhere.

---

## B. Technical documentation

### Main project modules & features
| Module | Features | Code |
|---|---|---|
| Login | Sign in, demo-account buttons, backend status and reconnect | `Forms/LoginForm` |
| Main workspace | Sidebar navigation, Overview tiles, Players, Games, Score history, Leaderboard, Analytics, Live arena, HTTP explorer, Concurrency lab, Activity log | `Forms/MainForm` |
| Editor dialogs | Validated add/edit forms for players, games and scores | `Forms/EditorForm` |
| Reflex Rush | GDI+ game board, server-owned rounds, HUD, difficulty levels | `MainForm` + `gameplay.py` |
| Score reviews (ADO.NET) | SQL Server CRUD, search, `BindingSource` + `DataGridView`, transactions, rollback preview | `Forms/ReviewForm`, `Database/ReviewStore.cs`, `Database/Schema.sql` |
| Forecast · threads | Parallel statistics and Monte-Carlo simulation, progress, cancel, CSV export thread | `Forms/ForecastForm`, `Services/ForecastEngine.cs` |
| Live Hub · TCP | Protocol library, server and client | `network/ScoreForge.Network`, `network/ScoreForge.Server`, `Forms/LiveHubForm` |
| Backend | REST API, sessions, CSRF, SQLite database, arena admission | `server.py`, `gameplay.py` |

### Technologies used
- **C# 12 / .NET 8**, **Windows Forms** (Designer files), **GDI+** for charts and the game board.
- **ADO.NET** (`Microsoft.Data.SqlClient`) with **SQL Server LocalDB**.
- **SQLite** with a **Python 3** HTTP backend (standard library only).
- **Tasks, async/await, threads, locks** and **TCP sockets** (`TcpListener`, `TcpClient`, `NetworkStream`).
- **Visual Studio 2022**, Git and GitHub.

### Solution structure
```text
ScoreForge.Desktop.sln
├─ desktop/ScoreForge.Desktop      WinForms client (Forms, Services, Database)
├─ network/ScoreForge.Network      TCP protocol, LiveHubServer, LiveHubClient (class library)
├─ network/ScoreForge.Server       WinForms Live Hub server
├─ network/NetworkSmoke            console test: 21 network checks
├─ tests/ThreadingChecks           console test: 10 threading checks
├─ server.py · gameplay.py         HTTP backend and game rules (SQLite)
├─ desktop/.../Database/Schema.sql SQL Server script for score reviews
├─ static/                         optional browser version of the same API
└─ docs/                           documentation PDF, API, architecture
```

### Build & run instructions
**Requirements:** Windows 10/11, **Visual Studio 2022** (17.8+) with the *.NET desktop development* workload (.NET 8 SDK), **SQL Server Express LocalDB** (installed with that workload), and **Python 3.10+** on PATH (tick *Add Python to PATH* when installing).

1. Clone or download the repository, then open **`ScoreForge.Desktop.sln`** in Visual Studio.
2. **Build → Build Solution.** All 5 projects should build. NuGet restores `Microsoft.Data.SqlClient` automatically.
3. Right-click the solution, choose **Configure Startup Projects → Multiple startup projects**, and set **ScoreForge.Desktop** and **ScoreForge.Server** to *Start*.
4. Press **F5**. Two windows open: the ScoreForge login and the Live Hub server.

You can also double-click `RUN_DESKTOP.bat` and `RUN_SERVER.bat` instead of using Visual Studio.

**Demo accounts** (classroom demo data):

| Role | Username | Password |
|---|---|---|
| Administrator | `admin` | `Admin@12345` |
| Players | `player1` … `player4` | `Player@12345` |

### Database setup instructions
- **SQLite (main data):** nothing to do. When the desktop app starts, it launches the Python backend (`desktop_host.py`, which runs `server.py`), which creates `data/scoreforge.db` with tables, constraints, the capacity trigger and demo data.
- **SQL Server (score reviews):** nothing to do on a normal Visual Studio install. The first time an admin opens **Score reviews · SQL**, the app creates the database `ScoreForgeReviews` on `(localdb)\MSSQLLocalDB` and runs `desktop/ScoreForge.Desktop/Database/Schema.sql`.
  - To use another SQL Server instance, set the environment variable `SCOREFORGE_SQL_INSTANCE`, for example `.\SQLEXPRESS`.
  - If LocalDB is missing, install *SQL Server Express LocalDB* from the Visual Studio Installer.
  - More details are in [PHASE2.md](PHASE2.md).

### Server startup instructions
1. Start **ScoreForge.Server**, either with F5 (step 4 above) or with `RUN_SERVER.bat`.
2. In **Listen on**, choose `127.0.0.1` for this PC only, or `0.0.0.0` for other PCs on the network.
3. Keep port **5600**, or type another port between 1024 and 65535.
4. Press **Start server**. The status shows `Listening on 127.0.0.1:5600`, and the log and client list update live.
5. **Broadcast** sends an announcement, **Push leaderboard to all** re-sends the board, and **Stop server** disconnects everyone cleanly.

The HTTP backend for the game data starts automatically with the desktop app on `http://127.0.0.1:5050`. If that port is busy it tries 8081, then 8765, then a free port.

### Client connection instructions
1. Sign in to ScoreForge Desktop, for example as `player1`.
2. Press **Live hub · TCP** at the top right.
3. Enter the **server address** and **port** (default `127.0.0.1` / `5600`), then press **Connect**. The status turns green and a welcome message appears.
4. Play a Reflex Rush round: the result is sent to the hub automatically. You can also use **Share my best scores**, **Send** (chat), **Request leaderboard** and **Ping server**.
5. To test several clients, start a second ScoreForge Desktop (in Solution Explorer right-click **ScoreForge.Desktop** → **Debug → Start New Instance**), sign in as `player2` and connect again.

### Required IP address & port configuration
| Service | Default | Notes |
|---|---|---|
| Live Hub TCP server | `127.0.0.1:5600` | Use `0.0.0.0` to accept LAN clients. Clients then use the server PC's IP, which the server window lists. Allow TCP port 5600 in Windows Firewall. |
| HTTP backend | `127.0.0.1:5050` | Starts automatically; loopback only. |
| SQL Server | `(localdb)\MSSQLLocalDB` | Can be changed with `SCOREFORGE_SQL_INSTANCE`. |

Ports are validated (1024–65535). An *address already in use* error is shown clearly with a hint to choose another port.

### Multithreading & asynchronous programming features
Open **Forecast · threads** from the main window:
- **Generate report** loads all scores with `await` (non-blocking HTTP), then `ForecastEngine` computes statistics and a Monte-Carlo simulation split across up to 20 parallel **`Task.Run`** workers.
- Workers add their results to a shared table inside **`lock`**. A consistency check at the end proves no update was lost (*simulations run = wins counted*).
- **`IProgress<T>` / `Progress<T>`** updates the progress bar, the percentage, the state line (Ready → Processing → In progress → Completed / Cancelled / Failed) and a live worker log.
- **Cancel** uses a **`CancellationTokenSource`**. Workers call `ThrowIfCancellationRequested` and the UI shows *Cancelled*.
- **Export CSV** runs on a dedicated **`Thread`** and updates the UI through **`InvokeRequired` / `Invoke`**.
- **Score reviews** runs every ADO.NET call inside **`await Task.Run`**, so the window never freezes. The **Concurrency lab** sends simultaneous HTTP requests with **`Task.WhenAll`**.
- Exceptions are caught with filtered `try/catch` and shown in the state line or a message box.

### Network application features
- **Server:** `TcpListener` + `AcceptTcpClientAsync` loop, with one async task per client, so it supports many clients at once.
- **Client:** `TcpClient.ConnectAsync` with a 6-second timeout and a background receive loop. Network events reach the UI through `BeginInvoke`.
- **Protocol:** messages over `NetworkStream` as a 4-byte length plus a UTF-8 JSON body (max 64 KB), so they never split or merge.
  - Client to server: `hello`, `chat`, `score`, `leaderboard?`, `ping`, `bye`.
  - Server to clients: `welcome`, `ack`, `announce`, `score-feed`, `leaderboard`, `clients`, `pong`, `error`, `shutdown`.
- **Bidirectional and continuous:** chat relay, score feed, announcements, live leaderboard, the online client list kept in sync, and confirmations (`ack`, `pong`).
- **Thread safety:** the client list and leaderboard are protected by `lock`, and each client's stream has a `SemaphoreSlim` write lock.
- **Integration:** finished Reflex Rush rounds are sent to the hub automatically by `MainForm`.
- **Reliability:**
  - Input is validated (address, port, message length).
  - `SocketException`, `IOException` and timeout errors show friendly messages.
  - A broken client never stops the server, and clients see when the server goes down.
  - Graceful shutdown: the server notifies clients, cancels its loops, closes the sockets and logs every event with a timestamp.

---

## Testing
| Test | How to run | Result |
|---|---|---|
| Backend integration (22 tests) | `python -m unittest discover -s tests -v` | Pass |
| Threading checks (10) | Set **ThreadingChecks** as the startup project and run it, or use `dotnet run --project tests/ThreadingChecks` | Pass |
| Network checks (21) | `dotnet run --project network/NetworkSmoke` | Pass |
| Manual Windows run | Solution builds (5/5), server listens on 5600, client connects, rounds are shared and ranked live | Pass |

Tests use temporary databases and do not change your data. Demo checklist: [PHASE3.md](PHASE3.md).

## Reflex Rush rules
Choose Easy, Normal or Hard and press **Start round**, then click the glowing target for 30 seconds.
- A hit is worth 100 points, plus 10 for each hit in the current streak (bonus up to +100). A miss breaks the streak.
- The server owns the timer and the scoring, and saves the result once at the end.
- A round uses one of the four arena seats and releases it when the round ends. **Stop round** cancels the round without saving.

## Other documents
- [PHASE2.md](PHASE2.md): SQL Server / ADO.NET setup and acceptance tests.
- [PHASE3.md](PHASE3.md): mapping of the multithreading and network requirements.
- [docs/API.md](docs/API.md): REST API reference.
- [docs/PHASE3_AR.md](docs/PHASE3_AR.md): Arabic explanation.
- Optional browser version of the same backend: run `START_HERE.bat` and open `http://127.0.0.1:5050`.

The demo passwords above are classroom demo data only. No real credentials or personal data are stored in this repository.
