# Group 39 • Score reviews with ADO.NET
Open ScoreForge.Desktop.sln in Visual Studio 2022 17.8+ on Windows. Install .NET desktop development with .NET 8, SQL Server Express LocalDB, and Python 3.10+ on PATH. Restore NuGet packages and press F5. In a terminal, sqllocaldb info MSSQLLocalDB identifies the default instance. For a different SQL Server instance set SCOREFORGE_SQL_INSTANCE before starting Visual Studio. Use a Windows account allowed to create the ScoreForgeReviews database. The application creates tables on first use.
 
Sign in as admin / Admin@12345 and open **Score reviews · SQL** in the header. The existing score service supplies seeded match results and new games played on this machine. Opening the reviews window upserts those results into ScoreSnapshot. SQL Server owns the persistent verdict, optional note and history. Snapshots of previously seen scores are retained for historical review. Gameplay and login continue using the original HTTP/SQLite service.

## Five-minute demonstration
1. Choose a score with no existing review, set Pending and click Create. Select its row. Try Create again to demonstrate the unique constraint and readable error.
2. Set Flagged with an empty note. Update shows a validation message. Add a reason and Update. Close the window and reopen to confirm persistence.
3. Search by part of the player or game name, choose Flagged and click Search / refresh. Clear search and choose All to restore the full list.
4. Select the row, change its verdict to Approved, and press Preview update (rollback). The original status remains. Repeat with Update. The approved count increases.
5. Delete the selected test review. Refresh and reopen. The review is gone and the original game result is still available. The audit entry survives review deletion.
6. Open SQL Server Object Explorer, connect to (localdb)\\MSSQLLocalDB, select ScoreForgeReviews and run:
   
   SELECT * FROM dbo.ReviewHistory ORDER BY EventId DESC;

   A preview should add zero history rows. A real edit adds one row. To demonstrate a SQL failure in the second command and verify rollback run the isolated smoke check below.

## Where to explain the code
- MainForm.cs: admin button retrieves /api/scores using the current login.
- Database/Schema.sql: ScoreSnapshot.ScoreId is the game result key; ScoreReview has its own primary key and a unique foreign key to the result. ReviewHistory references the result so historical events survive deletion. Revision detects concurrent edits.
- Database/ReviewStore.cs: SqlConnection opens with a Windows-authenticated connection string; using releases connections, commands, adapters and readers. Options uses ExecuteReader while connected. List uses SqlDataAdapter.Fill to return a disconnected DataTable. CountApproved uses ExecuteScalar.
- Forms/ReviewForm.cs: BindingSource binds the DataTable to a read-only DataGridView. Selection fills the editor; CRUD calls parameterized ExecuteNonQuery then reloads. Updates/deletes compare the original row version; two admins cannot silently overwrite each other.
- Change creates a transaction, writes the review and the audit entry, and commits together. On failure it rolls back. Blank notes map to SQL NULL. Search and status are typed parameters. SQL errors and expected input errors are shown to the operator.

## Windows verification
From project root run **dotnet run --project tests/ReviewChecks** with LocalDB installed. This uses an isolated disposable database to test the actual repository code. Then complete the native UI walkthrough above.
