IF OBJECT_ID('dbo.ScoreSnapshot','U') IS NULL
CREATE TABLE dbo.ScoreSnapshot (
 ScoreId int PRIMARY KEY, PlayerName nvarchar(160) NOT NULL,
 GameName nvarchar(160) NOT NULL, Points int NOT NULL CHECK(Points>=0));
IF OBJECT_ID('dbo.ScoreReview','U') IS NULL
CREATE TABLE dbo.ScoreReview (
 ReviewId int IDENTITY PRIMARY KEY, ScoreId int NOT NULL UNIQUE REFERENCES dbo.ScoreSnapshot,
 Verdict nvarchar(12) NOT NULL CHECK(Verdict IN ('Pending','Approved','Flagged')),
 Note nvarchar(250) NULL, Revision rowversion);
IF OBJECT_ID('dbo.ReviewHistory','U') IS NULL
CREATE TABLE dbo.ReviewHistory (
 EventId int IDENTITY PRIMARY KEY, ScoreId int NOT NULL REFERENCES dbo.ScoreSnapshot,
 ActionName nvarchar(16) NOT NULL, Actor nvarchar(160) NOT NULL,
 RecordedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
