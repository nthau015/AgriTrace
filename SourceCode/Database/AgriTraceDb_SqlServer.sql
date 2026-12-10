/* =========================================================================================
   HỆ THỐNG QUẢN LÝ TRUY XUẤT NGUỒN GỐC NÔNG SẢN THEO LÔ (AGRITRACE PLATFORM)
   KỊCH BẢN KHỞI TẠO CƠ SỞ DỮ LIỆU MICROSOFT SQL SERVER
   ========================================================================================= */

IF DB_ID(N'AgriTracePlatformDb') IS NULL
BEGIN
    CREATE DATABASE [AgriTracePlatformDb];
END
GO

USE [AgriTracePlatformDb];
GO

-- 1. ProductCategories
IF OBJECT_ID(N'dbo.ProductCategories', N'U') IS NULL
CREATE TABLE [dbo].[ProductCategories] (
    [CategoryId]   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CategoryName] NVARCHAR(150)     NOT NULL,
    [Description]  NVARCHAR(500)     NULL
);

-- 2. Products
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
CREATE TABLE [dbo].[Products] (
    [ProductId]             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductName]           NVARCHAR(200)     NOT NULL,
    [Description]           NVARCHAR(2000)    NULL,
    [Unit]                  NVARCHAR(30)      NOT NULL,
    [ImageUrl]              NVARCHAR(500)     NULL,
    [IsActive]              BIT               NOT NULL DEFAULT 1,
    [CategoryId]            INT               NOT NULL,
    [ReferencePrice]        DECIMAL(18,2)     NOT NULL DEFAULT 0,
    [CertificationStandard] NVARCHAR(100)     NULL,
    [StorageGuide]          NVARCHAR(300)     NULL,
    CONSTRAINT [FK_Products_ProductCategories] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[ProductCategories]([CategoryId])
);

-- 3. Organizations
IF OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
CREATE TABLE [dbo].[Organizations] (
    [OrganizationId]   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrganizationName] NVARCHAR(250)     NOT NULL,
    [OrganizationType] NVARCHAR(100)     NOT NULL,
    [Address]          NVARCHAR(500)     NOT NULL,
    [PhoneNumber]      NVARCHAR(15)      NOT NULL,
    [Email]            NVARCHAR(256)     NOT NULL,
    [Description]      NVARCHAR(1000)    NULL,
    [IsActive]         BIT               NOT NULL DEFAULT 1,
    [CreatedAt]        DATETIME2         NOT NULL DEFAULT SYSDATETIME()
);

-- 4. Users (UserId NVarChar(450) chuẩn ASP.NET Core Identity theo Mục 2.4.3)
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE [dbo].[Users] (
    [UserId]         NVARCHAR(450) NOT NULL PRIMARY KEY,
    [FullName]       NVARCHAR(150) NOT NULL,
    [Email]          NVARCHAR(256) NOT NULL UNIQUE,
    [PhoneNumber]    NVARCHAR(15)  NOT NULL,
    [PasswordHash]   NVARCHAR(256) NOT NULL,
    [Role]           NVARCHAR(50)  NOT NULL DEFAULT N'Producer',
    [IsActive]       BIT           NOT NULL DEFAULT 1,
    [CreatedAt]      DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    [OrganizationId] INT           NOT NULL,
    CONSTRAINT [FK_Users_Organizations] FOREIGN KEY ([OrganizationId]) REFERENCES [dbo].[Organizations]([OrganizationId])
);

-- 5. Batches
IF OBJECT_ID(N'dbo.Batches', N'U') IS NULL
CREATE TABLE [dbo].[Batches] (
    [BatchId]             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CreatedBy]           NVARCHAR(450)     NOT NULL,
    [ProductId]           INT               NOT NULL,
    [ProducerId]          INT               NOT NULL,
    [BatchCode]           NVARCHAR(50)      NOT NULL UNIQUE,
    [ProductionDate]      DATETIME2         NOT NULL,
    [ExpectedHarvestDate] DATETIME2         NULL,
    [HarvestDate]         DATETIME2         NULL,
    [InitialQuantity]     DECIMAL(18,2)     NOT NULL,
    [Unit]                NVARCHAR(30)      NOT NULL,
    [OriginDescription]   NVARCHAR(500)     NULL,
    [Status]              NVARCHAR(50)      NOT NULL,
    [CreatedAt]           DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    [ParentBatchId]       INT               NULL,
    CONSTRAINT [FK_Batches_Users]         FOREIGN KEY ([CreatedBy])     REFERENCES [dbo].[Users]([UserId]),
    CONSTRAINT [FK_Batches_Products]      FOREIGN KEY ([ProductId])     REFERENCES [dbo].[Products]([ProductId]),
    CONSTRAINT [FK_Batches_Organizations] FOREIGN KEY ([ProducerId])    REFERENCES [dbo].[Organizations]([OrganizationId]),
    CONSTRAINT [FK_Batches_ParentBatch]   FOREIGN KEY ([ParentBatchId]) REFERENCES [dbo].[Batches]([BatchId])
);

-- 6. CultivationRecords
IF OBJECT_ID(N'dbo.CultivationRecords', N'U') IS NULL
CREATE TABLE [dbo].[CultivationRecords] (
    [CultivationRecordId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PerformedBy]         NVARCHAR(450)     NOT NULL,
    [BatchId]             INT               NOT NULL,
    [ActivityType]        NVARCHAR(150)     NOT NULL,
    [ActivityDate]        DATETIME2         NOT NULL,
    [Description]         NVARCHAR(1000)    NULL,
    [MaterialsUsed]       NVARCHAR(500)     NOT NULL,
    [Notes]               NVARCHAR(500)     NULL,
    CONSTRAINT [FK_CultivationRecords_Batches] FOREIGN KEY ([BatchId])     REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_CultivationRecords_Users]   FOREIGN KEY ([PerformedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 7. HarvestRecords
IF OBJECT_ID(N'dbo.HarvestRecords', N'U') IS NULL
CREATE TABLE [dbo].[HarvestRecords] (
    [HarvestRecordId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]         INT               NOT NULL,
    [PerformedBy]     NVARCHAR(450)     NOT NULL,
    [HarvestDate]     DATETIME2         NOT NULL,
    [Quantity]        DECIMAL(18,2)     NOT NULL,
    [Unit]            NVARCHAR(30)      NOT NULL,
    [Notes]           NVARCHAR(500)     NULL,
    CONSTRAINT [FK_HarvestRecords_Batches] FOREIGN KEY ([BatchId])     REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_HarvestRecords_Users]   FOREIGN KEY ([PerformedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 8. PackagingRecords
IF OBJECT_ID(N'dbo.PackagingRecords', N'U') IS NULL
CREATE TABLE [dbo].[PackagingRecords] (
    [PackagingRecordId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]           INT               NOT NULL,
    [PerformedBy]       NVARCHAR(450)     NOT NULL,
    [PackagingDate]     DATETIME2         NOT NULL,
    [Quantity]          INT               NOT NULL,
    [PackageType]       NVARCHAR(200)     NOT NULL,
    [PackageCount]      INT               NOT NULL,
    [Notes]             NVARCHAR(500)     NULL,
    CONSTRAINT [FK_PackagingRecords_Batches] FOREIGN KEY ([BatchId])     REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_PackagingRecords_Users]   FOREIGN KEY ([PerformedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 9. BatchQRCodes
IF OBJECT_ID(N'dbo.BatchQRCodes', N'U') IS NULL
CREATE TABLE [dbo].[BatchQRCodes] (
    [QRCodeId]  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]   INT               NOT NULL,
    [CreatedBy] NVARCHAR(450)     NOT NULL,
    [QRToken]   NVARCHAR(100)     NOT NULL UNIQUE,
    [QRUrl]     NVARCHAR(500)     NOT NULL,
    [CreatedAt] DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    [IsActive]  BIT               NOT NULL DEFAULT 1,
    [ScanCount] INT               NOT NULL DEFAULT 0,
    CONSTRAINT [FK_BatchQRCodes_Batches] FOREIGN KEY ([BatchId])   REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_BatchQRCodes_Users]   FOREIGN KEY ([CreatedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 10. BatchStatusHistories
IF OBJECT_ID(N'dbo.BatchStatusHistories', N'U') IS NULL
CREATE TABLE [dbo].[BatchStatusHistories] (
    [HistoryId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]   INT               NOT NULL,
    [ChangedBy] NVARCHAR(450)     NOT NULL,
    [OldStatus] NVARCHAR(50)      NULL,
    [NewStatus] NVARCHAR(50)      NOT NULL,
    [ChangedAt] DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    [Reason]    NVARCHAR(500)     NOT NULL,
    CONSTRAINT [FK_BatchStatusHistories_Batches] FOREIGN KEY ([BatchId])   REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_BatchStatusHistories_Users]   FOREIGN KEY ([ChangedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 11. QualityInspections
IF OBJECT_ID(N'dbo.QualityInspections', N'U') IS NULL
CREATE TABLE [dbo].[QualityInspections] (
    [InspectionId]            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]                 INT               NOT NULL,
    [InspectorOrganizationId] INT               NOT NULL,
    [InspectorUserId]         NVARCHAR(450)     NOT NULL,
    [InspectionDate]          DATETIME2         NOT NULL,
    [InspectionType]          NVARCHAR(150)     NOT NULL,
    [Result]                  NVARCHAR(50)      NOT NULL,
    [Details]                 NVARCHAR(1500)    NOT NULL,
    [AttachmentUrl]           NVARCHAR(500)     NULL,
    CONSTRAINT [FK_QualityInspections_Batches]       FOREIGN KEY ([BatchId])                 REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_QualityInspections_Organizations] FOREIGN KEY ([InspectorOrganizationId]) REFERENCES [dbo].[Organizations]([OrganizationId]),
    CONSTRAINT [FK_QualityInspections_Users]         FOREIGN KEY ([InspectorUserId])         REFERENCES [dbo].[Users]([UserId])
);

-- 12. BatchTransfers
IF OBJECT_ID(N'dbo.BatchTransfers', N'U') IS NULL
CREATE TABLE [dbo].[BatchTransfers] (
    [TransferId]         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]            INT               NOT NULL,
    [FromOrganizationId] INT               NOT NULL,
    [ToOrganizationId]   INT               NOT NULL,
    [ConfirmedBy]        NVARCHAR(450)     NULL,
    [TransferDate]       DATETIME2         NOT NULL,
    [ReceivedDate]       DATETIME2         NULL,
    [Quantity]           DECIMAL(18,2)     NOT NULL,
    [Unit]               NVARCHAR(30)      NOT NULL,
    [Status]             NVARCHAR(50)      NOT NULL,
    [DeliveryNote]       NVARCHAR(500)     NULL,
    CONSTRAINT [FK_BatchTransfers_Batches]  FOREIGN KEY ([BatchId])            REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_BatchTransfers_FromOrg]  FOREIGN KEY ([FromOrganizationId]) REFERENCES [dbo].[Organizations]([OrganizationId]),
    CONSTRAINT [FK_BatchTransfers_ToOrg]    FOREIGN KEY ([ToOrganizationId])   REFERENCES [dbo].[Organizations]([OrganizationId]),
    CONSTRAINT [FK_BatchTransfers_Users]    FOREIGN KEY ([ConfirmedBy])        REFERENCES [dbo].[Users]([UserId])
);

-- 13. BatchAlerts
IF OBJECT_ID(N'dbo.BatchAlerts', N'U') IS NULL
CREATE TABLE [dbo].[BatchAlerts] (
    [AlertId]                 INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]                 INT               NOT NULL,
    [CreatedBy]               NVARCHAR(450)     NOT NULL,
    [InspectionId]            INT               NULL,
    [InspectorOrganizationId] INT               NULL,
    [AlertType]               NVARCHAR(100)     NOT NULL,
    [Severity]                NVARCHAR(50)      NOT NULL,
    [Title]                   NVARCHAR(250)     NOT NULL,
    [Description]             NVARCHAR(1500)    NOT NULL,
    [CreatedAt]               DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    [Status]                  NVARCHAR(50)      NOT NULL,
    [ResolvedAt]              DATETIME2         NULL,
    CONSTRAINT [FK_BatchAlerts_Batches]            FOREIGN KEY ([BatchId])                 REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_BatchAlerts_Users]              FOREIGN KEY ([CreatedBy])               REFERENCES [dbo].[Users]([UserId]),
    CONSTRAINT [FK_BatchAlerts_QualityInspections] FOREIGN KEY ([InspectionId])            REFERENCES [dbo].[QualityInspections]([InspectionId]),
    CONSTRAINT [FK_BatchAlerts_Organizations]      FOREIGN KEY ([InspectorOrganizationId]) REFERENCES [dbo].[Organizations]([OrganizationId])
);

-- 14. RecallCases
IF OBJECT_ID(N'dbo.RecallCases', N'U') IS NULL
CREATE TABLE [dbo].[RecallCases] (
    [RecallId]    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BatchId]     INT               NOT NULL,
    [CreatedBy]   NVARCHAR(450)     NOT NULL,
    [Reason]      NVARCHAR(500)     NOT NULL,
    [StartDate]   DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
    [Status]      NVARCHAR(50)      NOT NULL,
    [Notes]       NVARCHAR(1000)    NULL,
    [CompletedAt] DATETIME2         NULL,
    CONSTRAINT [FK_RecallCases_Batches] FOREIGN KEY ([BatchId])   REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
    CONSTRAINT [FK_RecallCases_Users]   FOREIGN KEY ([CreatedBy]) REFERENCES [dbo].[Users]([UserId])
);

-- 15. RecallRecipients
IF OBJECT_ID(N'dbo.RecallRecipients', N'U') IS NULL
CREATE TABLE [dbo].[RecallRecipients] (
    [RecallRecipientId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [RecallId]          INT               NOT NULL,
    [OrganizationId]    INT               NOT NULL,
    [TransferId]        INT               NOT NULL,
    [AffectedQuantity]  DECIMAL(18,2)     NOT NULL,
    [Status]            NVARCHAR(50)      NOT NULL,
    [NotifiedAt]        DATETIME2         NULL,
    [ConfirmedAt]       DATETIME2         NULL,
    [Notes]             NVARCHAR(500)     NULL,
    CONSTRAINT [FK_RecallRecipients_RecallCases]    FOREIGN KEY ([RecallId])       REFERENCES [dbo].[RecallCases]([RecallId]) ON DELETE CASCADE,
    CONSTRAINT [FK_RecallRecipients_Organizations]  FOREIGN KEY ([OrganizationId]) REFERENCES [dbo].[Organizations]([OrganizationId]),
    CONSTRAINT [FK_RecallRecipients_BatchTransfers] FOREIGN KEY ([TransferId])     REFERENCES [dbo].[BatchTransfers]([TransferId])
);
-- 16. QrScanLogs
IF OBJECT_ID(N'dbo.QrScanLogs', N'U') IS NULL
CREATE TABLE [dbo].[QrScanLogs] (
    [Id]        INT           IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [QrCode]    NVARCHAR(255) NOT NULL,
    [ScannedAt] DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    [IpAddress] NVARCHAR(100) NULL,
    [UserAgent] NVARCHAR(500) NULL
);
GO
GO
