IF OBJECT_ID(N'[dbo].[M_Maintenance_Area]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Maintenance_Area] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [DeletedAt] DATETIME2 NULL
    );
END

IF OBJECT_ID(N'[dbo].[M_Discipline]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Discipline] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[M_Unit_Area]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Unit_Area] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Code] NVARCHAR(MAX) NOT NULL,
        [Name] NVARCHAR(MAX) NOT NULL,
        [Status] BIT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [DeletedAt] DATETIME2 NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[M_Equipment_Type]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Equipment_Type] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL,
        [DisciplineId] INT NULL,
        [Status] BIT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [DeletedAt] DATETIME2 NULL
    );
END
GO

IF COL_LENGTH('dbo.M_Equipment_Type', 'DisciplineId') IS NULL
BEGIN
    ALTER TABLE [dbo].[M_Equipment_Type]
    ADD [DisciplineId] INT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[M_Configuration]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Configuration] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [DueDateMapping] INT NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [UpdatedBy] INT NOT NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[M_MA_Unit_Area]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_MA_Unit_Area] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MaintenanceAreaId] INT NOT NULL,
        [UnitAreaId] INT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[M_Users]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[M_Users] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Name] NVARCHAR(MAX) NOT NULL,
        [Email] NVARCHAR(256) NOT NULL,
        [Password] NVARCHAR(MAX) NOT NULL,
        [Role] INT NOT NULL,
        [MaintenanceAreaId] INT NULL,
        [DisciplineId] INT NULL,
        [Status] BIT NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [DeletedAt] DATETIME2 NULL
    );
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes 
    WHERE name = N'IX_M_Users_Email' AND object_id = OBJECT_ID(N'[dbo].[M_Users]')
)
BEGIN
    CREATE UNIQUE INDEX [IX_M_Users_Email] ON [dbo].[M_Users]([Email]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMapping]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMapping] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UnitAreaId] INT NOT NULL,
        [EquipmentTypeId] INT NOT NULL,
        [TagNumber] NVARCHAR(200) NOT NULL,
        [Description] NVARCHAR(MAX) NOT NULL,
        [CriticalRating] INT NOT NULL,
        [Progress] DECIMAL(5,2) NOT NULL DEFAULT(0.00),
        [Status] INT NOT NULL DEFAULT(0),
        [IsFinalApprove] BIT NOT NULL DEFAULT(0),
        [CreatedAt] DATETIME2 NOT NULL,
        [UpdatedAt] DATETIME2 NOT NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [DeletedAt] DATETIME2 NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMapping]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.EquipmentMapping', 'Description') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMapping] ADD [Description] NVARCHAR(MAX) NOT NULL DEFAULT('');
    END
    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes 
        WHERE name = N'IX_EquipmentMapping_TagNumber' AND object_id = OBJECT_ID(N'[dbo].[EquipmentMapping]')
    )
    BEGIN
        ALTER TABLE [dbo].[EquipmentMapping] ALTER COLUMN [TagNumber] NVARCHAR(200) NOT NULL;
        CREATE UNIQUE INDEX [IX_EquipmentMapping_TagNumber] ON [dbo].[EquipmentMapping]([TagNumber]);
    END
    IF COL_LENGTH('dbo.EquipmentMapping', 'IsFinalApprove') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMapping] ADD [IsFinalApprove] BIT NOT NULL DEFAULT(0);
    END
    IF COL_LENGTH('dbo.EquipmentMapping', 'DeletedAt') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMapping] ADD [DeletedAt] DATETIME2 NULL;
    END
END
GO

IF OBJECT_ID(N'[dbo].[MappingImages]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MappingImages] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Name] NVARCHAR(255) NOT NULL,
        [Path] NVARCHAR(500) NOT NULL,
        [Size] BIGINT NULL,
        [IsThumbnail] BIT NOT NULL CONSTRAINT [DF_MappingImages_IsThumbnail] DEFAULT(0),
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MappingImages_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MappingImages_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MappingImages]  WITH CHECK ADD  CONSTRAINT [FK_MappingImages_EquipmentMapping] FOREIGN KEY([EquipmentMappingId])
    REFERENCES [dbo].[EquipmentMapping] ([Id]);

    ALTER TABLE [dbo].[MappingImages]  WITH CHECK ADD  CONSTRAINT [FK_MappingImages_CreatedBy_User] FOREIGN KEY([CreatedBy])
    REFERENCES [dbo].[M_Users] ([Id]);

    ALTER TABLE [dbo].[MappingImages]  WITH CHECK ADD  CONSTRAINT [FK_MappingImages_UpdatedBy_User] FOREIGN KEY([UpdatedBy])
    REFERENCES [dbo].[M_Users] ([Id]);
END
GO

IF OBJECT_ID(N'[dbo].[FileManagement]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[FileManagement] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Name] NVARCHAR(255) NOT NULL,
        [Path] NVARCHAR(1000) NOT NULL,
        [Extension] NVARCHAR(50) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_FileManagement_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_FileManagement_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[FileManagement]  WITH CHECK ADD  CONSTRAINT [FK_FileManagement_EquipmentMapping] FOREIGN KEY([EquipmentMappingId])
    REFERENCES [dbo].[EquipmentMapping] ([Id]);

    ALTER TABLE [dbo].[FileManagement]  WITH CHECK ADD  CONSTRAINT [FK_FileManagement_CreatedBy_User] FOREIGN KEY([CreatedBy])
    REFERENCES [dbo].[M_Users] ([Id]);

    ALTER TABLE [dbo].[FileManagement]  WITH CHECK ADD  CONSTRAINT [FK_FileManagement_UpdatedBy_User] FOREIGN KEY([UpdatedBy])
    REFERENCES [dbo].[M_Users] ([Id]);

    CREATE INDEX [IX_FileManagement_EquipmentMappingId] ON [dbo].[FileManagement]([EquipmentMappingId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingActivity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingActivity] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Name] NVARCHAR(255) NOT NULL,
        [Remark] NVARCHAR(1000) NULL,
        [StatusNyCheck] INT NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_StatusNyCheck] DEFAULT(0),
        [StatusMapping] INT NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_StatusMapping] DEFAULT(0),
        [StatusActivity] INT NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_StatusActivity] DEFAULT(0),
        [StatusReady] INT NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_StatusReady] DEFAULT(0),
        [Progress] DECIMAL(5,2) NOT NULL DEFAULT(0.00),
        [CurrentRoleId] INT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivity_UpdatedAt] DEFAULT(GETUTCDATE()),
        [MappingStatusUpdatedAt] DATETIME2(0) NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingActivity] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivity_EquipmentMapping]
        FOREIGN KEY([EquipmentMappingId]) REFERENCES [dbo].[EquipmentMapping]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivity] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivity_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivity] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivity_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingActivity_EquipmentMappingId]
        ON [dbo].[EquipmentMappingActivity]([EquipmentMappingId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingActivity]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.EquipmentMappingActivity', 'MappingStatusUpdatedAt') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMappingActivity]
        ADD [MappingStatusUpdatedAt] DATETIME2(0) NULL;
    END
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingInstallation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingInstallation] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingActivityId] INT NOT NULL,
        [Order] INT NOT NULL,
        [Name] NVARCHAR(255) NOT NULL,
        [Status] BIT NOT NULL CONSTRAINT [DF_EquipmentMappingInstallation_Status] DEFAULT(0),
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingInstallation_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingInstallation_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingInstallation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInstallation_Activity]
        FOREIGN KEY([EquipmentMappingActivityId]) REFERENCES [dbo].[EquipmentMappingActivity]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingInstallation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInstallation_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingInstallation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInstallation_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingInstallation_EquipmentMappingActivityId]
        ON [dbo].[EquipmentMappingInstallation]([EquipmentMappingActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingLog] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingActivityId] INT NOT NULL,
        [Note] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingLog_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingLog_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingLog] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingLog_Activity]
        FOREIGN KEY([EquipmentMappingActivityId]) REFERENCES [dbo].[EquipmentMappingActivity]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingLog] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingLog_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingLog] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingLog_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingLog_EquipmentMappingActivityId]
        ON [dbo].[EquipmentMappingLog]([EquipmentMappingActivityId]);
END
GO



IF OBJECT_ID(N'[dbo].[EquipmentMappingActivityApproval]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingActivityApproval] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingActivityId] INT NOT NULL,
        [Status] BIT NOT NULL CONSTRAINT [DF_EquipmentMappingActivityApproval_Status] DEFAULT(0),
        [Reason] NVARCHAR(MAX) NULL,
        [RoleId] INT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivityApproval_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivityApproval_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingActivityApproval] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityApproval_Activity]
        FOREIGN KEY([EquipmentMappingActivityId]) REFERENCES [dbo].[EquipmentMappingActivity]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityApproval] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityApproval_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityApproval] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityApproval_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingActivityApproval_EquipmentMappingActivityId]
        ON [dbo].[EquipmentMappingActivityApproval]([EquipmentMappingActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingInformation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingInformation] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Label] NVARCHAR(255) NOT NULL,
        [Value] NVARCHAR(MAX) NOT NULL,
        [IsDefault] BIT NOT NULL CONSTRAINT [DF_EquipmentMappingInformation_IsDefault] DEFAULT(0),
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingInformation_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingInformation_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingInformation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInformation_EquipmentMapping]
        FOREIGN KEY([EquipmentMappingId]) REFERENCES [dbo].[EquipmentMapping]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingInformation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInformation_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingInformation] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingInformation_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingInformation_EquipmentMappingId]
        ON [dbo].[EquipmentMappingInformation]([EquipmentMappingId]);
END
GO


IF OBJECT_ID(N'[dbo].[EquipmentMappingActivityIssue]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingActivityIssue] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingActivityId] INT NOT NULL,
        [Description] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivityIssue_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_EquipmentMappingActivityIssue_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[EquipmentMappingActivityIssue] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityIssue_Activity]
        FOREIGN KEY([EquipmentMappingActivityId]) REFERENCES [dbo].[EquipmentMappingActivity]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityIssue] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityIssue_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityIssue] WITH CHECK ADD CONSTRAINT [FK_EquipmentMappingActivityIssue_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingActivityIssue_EquipmentMappingActivityId]       
        ON [dbo].[EquipmentMappingActivityIssue]([EquipmentMappingActivityId]);      
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringActivity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringActivity] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Name] NVARCHAR(MAX) NOT NULL,
        [Monitoring] NVARCHAR(MAX) NOT NULL,
        [ItemToBeFollowUp] NVARCHAR(MAX) NOT NULL,
        [Description] NVARCHAR(MAX) NOT NULL,
        [Pic] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringActivity_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringActivity_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivity_EquipmentMapping]
        FOREIGN KEY([EquipmentMappingId]) REFERENCES [dbo].[EquipmentMapping]([Id]);

    ALTER TABLE [dbo].[MonitoringActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivity_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivity_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringActivity_EquipmentMappingId]
        ON [dbo].[MonitoringActivity]([EquipmentMappingId]);
END
GO

IF COL_LENGTH('dbo.MonitoringActivity', 'AttachmentPath') IS NULL
BEGIN
    ALTER TABLE dbo.MonitoringActivity
    ADD AttachmentPath NVARCHAR(500) NULL;
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringIssue]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringIssue] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Description] NVARCHAR(MAX) NOT NULL,
        [Status] BIT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringIssue_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringIssue_UpdatedAt] DEFAULT(GETUTCDATE()),
        [ClosedAt] DATETIME2(0) NULL,
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [ClosedBy] INT NULL
    );

    ALTER TABLE [dbo].[MonitoringIssue] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssue_EquipmentMapping]
        FOREIGN KEY([EquipmentMappingId]) REFERENCES [dbo].[EquipmentMapping]([Id]);

    ALTER TABLE [dbo].[MonitoringIssue] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssue_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringIssue] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssue_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringIssue] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssue_ClosedBy_User]
        FOREIGN KEY([ClosedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringIssue_EquipmentMappingId]
        ON [dbo].[MonitoringIssue]([EquipmentMappingId]);
END
GO

IF COL_LENGTH('dbo.MonitoringIssue', 'AttachmentPath') IS NULL
BEGIN
    ALTER TABLE dbo.MonitoringIssue
    ADD AttachmentPath NVARCHAR(500) NULL;
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringRepairActivity]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringRepairActivity] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingId] INT NOT NULL,
        [Title] NVARCHAR(MAX) NOT NULL,
        [Notes] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivity_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivity_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL,
        [StartDate] DATETIME2(0) NOT NULL,
        [EndDate] DATETIME2(0) NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringRepairActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivity_EquipmentMapping]
        FOREIGN KEY([EquipmentMappingId]) REFERENCES [dbo].[EquipmentMapping]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivity_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivity] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivity_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringRepairActivity_EquipmentMappingId]
        ON [dbo].[MonitoringRepairActivity]([EquipmentMappingId]);
    
    ALTER TABLE [dbo].[MonitoringRepairActivity] ALTER COLUMN EndDate DateTime2 NULL
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringRepairActivityFiles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringRepairActivityFiles] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MonitoringRepairActivityId] INT NOT NULL,
        [FilePath] NVARCHAR(500) NOT NULL,
        [OriginalFileName] NVARCHAR(255) NOT NULL,
        [FileSize] BIGINT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL
            CONSTRAINT [DF_MonitoringRepairActivityFiles_CreatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringRepairActivityFiles] WITH CHECK ADD
        CONSTRAINT [FK_MonitoringRepairActivityFiles_Activity]
        FOREIGN KEY ([MonitoringRepairActivityId])
        REFERENCES [dbo].[MonitoringRepairActivity]([Id])
        ON DELETE CASCADE;

    ALTER TABLE [dbo].[MonitoringRepairActivityFiles] WITH CHECK ADD
        CONSTRAINT [FK_MonitoringRepairActivityFiles_CreatedBy_User]
        FOREIGN KEY ([CreatedBy])
        REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringRepairActivityFiles_ActivityId]
        ON [dbo].[MonitoringRepairActivityFiles]([MonitoringRepairActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringRepairActivityInstallation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringRepairActivityInstallation] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MonitoringRepairActivityId] INT NOT NULL,
        [Name] NVARCHAR(MAX) NOT NULL,
        [Status] BIT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivityInstallation_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivityInstallation_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringRepairActivityInstallation] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityInstallation_Activity]
        FOREIGN KEY([MonitoringRepairActivityId]) REFERENCES [dbo].[MonitoringRepairActivity]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivityInstallation] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityInstallation_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivityInstallation] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityInstallation_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringRepairActivityInstallation_ActivityId]
        ON [dbo].[MonitoringRepairActivityInstallation]([MonitoringRepairActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringRepairActivityLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringRepairActivityLog] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MonitoringRepairActivityId] INT NOT NULL,
        [Note] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivityLog_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringRepairActivityLog_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringRepairActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityLog_Activity]
        FOREIGN KEY([MonitoringRepairActivityId]) REFERENCES [dbo].[MonitoringRepairActivity]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityLog_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringRepairActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringRepairActivityLog_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringRepairActivityLog_ActivityId]
        ON [dbo].[MonitoringRepairActivityLog]([MonitoringRepairActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringActivityLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringActivityLog] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MonitoringActivityId] INT NOT NULL,
        [Note] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringActivityLog_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringActivityLog_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivityLog_Activity]
        FOREIGN KEY([MonitoringActivityId]) REFERENCES [dbo].[MonitoringActivity]([Id]);

    ALTER TABLE [dbo].[MonitoringActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivityLog_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringActivityLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringActivityLog_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringActivityLog_ActivityId]
        ON [dbo].[MonitoringActivityLog]([MonitoringActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[MonitoringIssueLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[MonitoringIssueLog] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MonitoringIssueId] INT NOT NULL,
        [Note] NVARCHAR(MAX) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringIssueLog_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_MonitoringIssueLog_UpdatedAt] DEFAULT(GETUTCDATE()),
        [CreatedBy] INT NOT NULL,
        [UpdatedBy] INT NOT NULL
    );

    ALTER TABLE [dbo].[MonitoringIssueLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssueLog_Issue]
        FOREIGN KEY([MonitoringIssueId]) REFERENCES [dbo].[MonitoringIssue]([Id]);

    ALTER TABLE [dbo].[MonitoringIssueLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssueLog_CreatedBy_User]
        FOREIGN KEY([CreatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[MonitoringIssueLog] WITH CHECK ADD CONSTRAINT [FK_MonitoringIssueLog_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy]) REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_MonitoringIssueLog_IssueId]
        ON [dbo].[MonitoringIssueLog]([MonitoringIssueId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingActivityNotification]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EquipmentMappingActivityNotification] (
        [Id] BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EquipmentMappingActivityId] INT NOT NULL,
        [RecipientRole] INT NOT NULL,
        [Message] NVARCHAR(500) NOT NULL,
        [IsRead] BIT NOT NULL CONSTRAINT [DF_EquipmentMappingActivityNotification_IsRead] DEFAULT(0),
        [StatusEmail] BIT NOT NULL CONSTRAINT [DF_EquipmentMappingActivityNotification_StatusEmail] DEFAULT(0),
        [CreatedBy] INT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL 
            CONSTRAINT [DF_EquipmentMappingActivityNotification_CreatedAt] DEFAULT(GETUTCDATE()),
        [UpdatedBy] INT NOT NULL,
        [UpdatedAt] DATETIME2(0) NOT NULL 
            CONSTRAINT [DF_EquipmentMappingActivityNotification_UpdatedAt] DEFAULT(GETUTCDATE())
    );

    ALTER TABLE [dbo].[EquipmentMappingActivityNotification] WITH CHECK ADD
        CONSTRAINT [FK_EquipmentMappingActivityNotification_Activity]
        FOREIGN KEY([EquipmentMappingActivityId])
        REFERENCES [dbo].[EquipmentMappingActivity]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityNotification] WITH CHECK ADD
        CONSTRAINT [FK_EquipmentMappingActivityNotification_CreatedBy_User]
        FOREIGN KEY([CreatedBy])
        REFERENCES [dbo].[M_Users]([Id]);

    ALTER TABLE [dbo].[EquipmentMappingActivityNotification] WITH CHECK ADD
        CONSTRAINT [FK_EquipmentMappingActivityNotification_UpdatedBy_User]
        FOREIGN KEY([UpdatedBy])
        REFERENCES [dbo].[M_Users]([Id]);

    CREATE INDEX [IX_EquipmentMappingActivityNotification_ActivityId]
        ON [dbo].[EquipmentMappingActivityNotification]([EquipmentMappingActivityId]);
END
GO

IF OBJECT_ID(N'[dbo].[EquipmentMappingActivityNotification]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.EquipmentMappingActivityNotification', 'Message') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMappingActivityNotification]
        ADD [Message] NVARCHAR(500) NOT NULL
            CONSTRAINT [DF_EquipmentMappingActivityNotification_Message] DEFAULT('');
    END

    IF COL_LENGTH('dbo.EquipmentMappingActivityNotification', 'IsRead') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMappingActivityNotification]
        ADD [IsRead] BIT NOT NULL
            CONSTRAINT [DF_EquipmentMappingActivityNotification_IsRead] DEFAULT(0);
    END

    IF COL_LENGTH('dbo.EquipmentMappingActivityNotification', 'StatusEmail') IS NULL
    BEGIN
        ALTER TABLE [dbo].[EquipmentMappingActivityNotification]
        ADD [StatusEmail] BIT NOT NULL
            CONSTRAINT [DF_EquipmentMappingActivityNotification_StatusEmail] DEFAULT(0);
    END
END
GO

IF COL_LENGTH('dbo.EquipmentMappingInformation', 'Key') IS NULL
BEGIN
    ALTER TABLE [dbo].[EquipmentMappingInformation]
    ADD [Key] VARCHAR(255) NULL;
END
GO

IF COL_LENGTH('dbo.MonitoringRepairActivity', 'Progress') IS NULL
BEGIN
    ALTER TABLE [dbo].[MonitoringRepairActivity]
    ADD [Progress] DECIMAL(5,2) NOT NULL DEFAULT 0;
END
GO
