-- SQL script to create Users table for testing
-- Run this on your test database

CREATE TABLE [dbo].[Users] (
    [Id] INT IDENTITY(1,1) PRIMARY KEY,
    [Username] NVARCHAR(50) NOT NULL UNIQUE,
    [Email] NVARCHAR(100) NOT NULL UNIQUE,
    [PasswordHash] NVARCHAR(MAX) NOT NULL,
    [Role] NVARCHAR(20) NOT NULL DEFAULT 'User',  -- Admin, Moderator, User
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL,
    [IsActive] BIT NOT NULL DEFAULT 1
);

-- Create indexes
CREATE INDEX IX_Users_Username ON [dbo].[Users]([Username]);
CREATE INDEX IX_Users_Email ON [dbo].[Users]([Email]);
