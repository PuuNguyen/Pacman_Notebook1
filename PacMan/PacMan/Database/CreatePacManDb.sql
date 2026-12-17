IF DB_ID(N'PacManDb') IS NULL
    CREATE DATABASE [PacManDb];
GO

USE [PacManDb];
GO

IF OBJECT_ID(N'dbo.Accounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Accounts
    (
        AccountId int IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_Accounts PRIMARY KEY,
        Username nvarchar(24) NOT NULL
            CONSTRAINT UQ_Accounts_Username UNIQUE,
        PasswordSalt varbinary(16) NOT NULL,
        PasswordHash varbinary(32) NOT NULL,
        CreatedAt datetime2 NOT NULL
            CONSTRAINT DF_Accounts_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END;
GO

IF OBJECT_ID(N'dbo.HighScores', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HighScores
    (
        AccountId int NOT NULL
            CONSTRAINT PK_HighScores PRIMARY KEY
            CONSTRAINT FK_HighScores_Accounts
                REFERENCES dbo.Accounts(AccountId),
        Round1 int NOT NULL CONSTRAINT DF_HighScores_Round1 DEFAULT 0,
        Round2 int NOT NULL CONSTRAINT DF_HighScores_Round2 DEFAULT 0,
        Round3 int NOT NULL CONSTRAINT DF_HighScores_Round3 DEFAULT 0,
        Round4 int NOT NULL CONSTRAINT DF_HighScores_Round4 DEFAULT 0
    );
END;
GO
