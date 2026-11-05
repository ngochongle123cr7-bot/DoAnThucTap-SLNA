USE [SLNA_FC_DB];
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Users')
BEGIN
    CREATE TABLE [dbo].[Users] (
        [UserId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [FullName] NVARCHAR(100) NOT NULL,
        [Username] NVARCHAR(50) NOT NULL UNIQUE,
        [Email] NVARCHAR(150) NOT NULL UNIQUE,
        [PasswordHash] NVARCHAR(255) NOT NULL,
        [PhoneNumber] NVARCHAR(20) NULL,
        [Avatar] NVARCHAR(255) NULL,
        [Role] NVARCHAR(50) NOT NULL CONSTRAINT DF_Users_Role DEFAULT ('User'),
        [IsActive] BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        [CreatedAt] DATETIME NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (GETDATE()),
        [LastLoginAt] DATETIME NULL
    );

    CREATE NONCLUSTERED INDEX [IX_Users_Username] ON [dbo].[Users]([Username]);
    CREATE NONCLUSTERED INDEX [IX_Users_Email] ON [dbo].[Users]([Email]);
END
GO
