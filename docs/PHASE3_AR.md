# المرحلة التالتة: Multithreading و Async و Network

## اتضاف إيه؟

1. **Forecast · threads** (الجزء الأول)
   - زرار في الهيدر بتاع البرنامج بيفتح شاشة "Tournament forecast".
   - الشاشة دي بتجيب كل السكورات من الداتابيز، وتحسب إحصائيات كل لاعب (المتوسط والوسيط والانحراف وأعلى سكور).
   - بعد كده بتعمل محاكاة Monte-Carlo لملايين البطولات عشان تطلع نسبة فوز كل لاعب.

2. **Live hub · TCP** (الجزء التاني)
   - **ScoreForge.Server** برنامج WinForms منفصل، وهو السيرفر.
   - العميل (Client) جوه البرنامج الأساسي.
   - اللاعب لما يخلص جولة Reflex Rush، السكور بتاعه بيتبعت للسيرفر لوحده.
   - السيرفر بيرتب السكورات في ليدربورد لايف ويبعتها لكل اللاعبين المتصلين.
   - الأدمن بتاع السيرفر يقدر يبعت إعلانات للكل، واللاعبين يقدروا يبعتوا رسايل لبعض.

## التشغيل بسرعة

1. افتح `ScoreForge.Desktop.sln` واعمل Build Solution.
2. كليك يمين على الـ Solution، واختار:

   `Configure Startup Projects → Multiple startup projects`

   خلي `ScoreForge.Server` و `ScoreForge.Desktop` على Start، وبعدين F5.
3. في السيرفر: سيب `127.0.0.1` والبورت `5600`، واضغط Start server.
4. في البرنامج: ادخل بـ `player1` / `Player@12345`، واضغط **Live hub · TCP**، وبعدين Connect.
5. عشان يبقى عندك عميل تاني، شغّل البرنامج مرة تانية (`RUN_DESKTOP.bat`) وادخل بـ `player2`.

## الدكتور لو سأل، الكود فين؟

| السؤال | الملف / المكان |
|---|---|
| Task.Run والـ Workers | `Services/ForecastEngine.cs`: كل لعبة بتتقسم على N تاسك شغالين بالتوازي |
| lock و Race condition | `ForecastEngine.cs`: الـ `lock (sync)` حوالين جدول الفوز المشترك والعداد. والنتيجة بتطلع "Consistency check PASSED" يعني مفيش تحديثات ضاعت |
| Thread عادي | `ForecastForm.cs` → `BtnExport_Click`: `new Thread(...)` بيكتب ملف الـ CSV |
| InvokeRequired / Invoke | `ForecastForm.UpdateExportProgress` |
| InvokeRequired / BeginInvoke | `OnUi` في `ServerForm.cs` و `LiveHubForm.cs` |
| IProgress / Progress | `ForecastForm.BtnRun_Click` → `new Progress<ForecastProgress>(OnProgress)` |
| الإلغاء (Cancellation) | زرار Cancel بينادي `cts.Cancel()`، والـ workers بتعمل `ThrowIfCancellationRequested()`، وبعدها `catch (OperationCanceledException)` |
| async/await مع الداتابيز | `ReviewForm.cs`: كل أوامر ADO.NET بقت جوه `await Task.Run(...)` |
| TcpListener و AcceptTcpClientAsync | `network/ScoreForge.Network/LiveHubServer.cs` → `Start` و `AcceptLoopAsync` |
| تاسك لكل عميل | `HandleClientAsync`، وفيها Receive loop مستمرة |
| lock على لستة العملاء | `clientsLock` (لستة العملاء) و `boardLock` (الليدربورد) |
| منع تداخل الكتابة | `SemaphoreSlim WriteLock` لكل عميل |
| TcpClient و ConnectAsync | `LiveHubClient.cs` → `ConnectAsync` و `ReceiveLoopAsync` |
| Framing و UTF-8 | `HubProtocol.cs`: كل رسالة = 4 بايت فيهم الطول + JSON متشفّر بـ UTF-8، و `ReadExactAsync` بتقرا الرسالة كلها |
| Broadcast / Echo / Ack | السيرفر بيرد بـ `ack` على كل رسالة وسكور، وبيعمل Broadcast للشات والسكورات والإعلانات |
| الإغلاق بأمان | `StopAsync`: بيبعت shutdown، وبعدين Cancel، و `listener.Stop()`، وبيقفل كل العملاء، وبيستنى التاسكات تخلص |
| الأخطاء | `SocketException` (السيرفر مش شغال، أو البورت مستخدم، أو العنوان غلط)، و `IOException` (الاتصال اتقطع) |

## اختبارات جاهزة

```text
dotnet run --project network/NetworkSmoke
dotnet run --project tests/ThreadingChecks
```

الأول بيعمل 21 اختبار على سوكيتات حقيقية، والتاني بيعمل 10 اختبارات على الـ threads.
