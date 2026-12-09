CREATE TABLE [Hmpps].[CachedResponse] (
    [Id]           UNIQUEIDENTIFIER NOT NULL,
    [Crn]          NVARCHAR (16)    NOT NULL,
    [Endpoint]     NVARCHAR (100)   NOT NULL,
    [Payload]      NVARCHAR (MAX)   NOT NULL,
    [ContentHash]  CHAR (64)        NOT NULL,
    [IsValid]      BIT              NOT NULL,
    [FetchedAtUtc] DATETIME2 (7)    NOT NULL,
    [LastVerifiedAtUtc] DATETIME2 (7) NOT NULL,
    [InvalidatedAtUtc] DATETIME2 (7) NULL
);
GO

ALTER TABLE [Hmpps].[CachedResponse]
    ADD CONSTRAINT [PK_CachedResponse] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

CREATE NONCLUSTERED INDEX [IX_CachedResponse_Crn_Endpoint_IsValid]
    ON [Hmpps].[CachedResponse]([Crn] ASC, [Endpoint] ASC, [IsValid] ASC)
    INCLUDE ([FetchedAtUtc], [LastVerifiedAtUtc]);
GO

