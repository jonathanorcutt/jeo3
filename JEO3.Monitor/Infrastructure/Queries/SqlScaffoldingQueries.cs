namespace JEO3.Monitor
{
    public static class SqlScaffoldingQueries
    {
        #region Database
        public const string DropDatabaseQuery = @"
USE master;

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'{0}')
BEGIN
    ALTER DATABASE [{0}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [{0}];
END";
        public const string CreateDatabaseQuery = "IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = '{0}') BEGIN EXEC('CREATE DATABASE {0}'); END";
        #endregion

        #region Schema
        public const string AppSchemaName = "App";
        public const string CreateSchemaNameQuery = "IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = '{0}') BEGIN EXEC('CREATE SCHEMA {0}'); END";
        #endregion

        #region Tables
        public const string CreateTablesQuery = @"
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[" + AppSchemaName + @"].[MonitorInstance]') AND type in (N'U'))
BEGIN
    CREATE TABLE [" + AppSchemaName + @"].[MonitorInstance](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [UserName] [nvarchar](50) NOT NULL,
        [MachineName] [nvarchar](100) NOT NULL,
        [ApiBaseUrl] [nvarchar](100) NOT NULL,
        [UseDemoWaitMode] [bit] NOT NULL DEFAULT ((1)),
        [TimestampLastRegistered] [datetime] NULL,
        [TimestampLastActive] [datetime] NULL,
        CONSTRAINT [PK_MonitorInstance] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[" + AppSchemaName + @"].[VisitorLog]') AND type in (N'U'))
BEGIN
    CREATE TABLE [" + AppSchemaName + @"].[VisitorLog] (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        RequestPath NVARCHAR(500) NOT NULL,
        IpAddress NVARCHAR(50) NOT NULL,
        UserAgent NVARCHAR(MAX) NULL,
        Timestamp DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[" + AppSchemaName + @"].[ExceptionLog]') AND type in (N'U'))
BEGIN
    CREATE TABLE [" + AppSchemaName + @"].[ExceptionLog](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [TimeStamp] [datetime2](3) NULL,
        [UserName] [nvarchar](75) NULL,
        [Type] [nvarchar](260) NOT NULL,
        [Namespace] [nvarchar](260) NULL,
        [Class] [nvarchar](260) NOT NULL,
        [Method] [nvarchar](260) NULL,
        [LineNumber] [nvarchar](50) NULL,
        [Message] [nvarchar](4000) NOT NULL,
        [AttemptedMethod] [nvarchar](512) NULL,
        [AttemptedMethodReturnType] [nvarchar](512) NULL,
        [AttemptedMethodSignature] [nvarchar](512) NULL,
        [ClassFullName] [nvarchar](512) NULL,
        [StackTrace] [nvarchar](max) NOT NULL,
        [AssemblyFilePath] [nvarchar](260) NULL,
        [AssemblyVersion] [nvarchar](64) NULL,
     CONSTRAINT [PK_ExceptionLog] PRIMARY KEY CLUSTERED ([Id] ASC) ON [PRIMARY]) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY];
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[WaitRateSample]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[WaitRateSample] (
        [WaitRateSampleId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL, 
        [TotalWaitMsPerSec] FLOAT NOT NULL,
        [TotalWaitingTasksPerSec] FLOAT NOT NULL,
        [ElapsedSeconds] FLOAT NOT NULL,
        CONSTRAINT [PK_{0}_WaitRateSample] PRIMARY KEY CLUSTERED ([Timestamp] ASC) -- 🌟 Key for MetaUpsert
    ) WITH (DATA_COMPRESSION = PAGE);
END;


IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[WaitStatRow]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[WaitStatRow] (
        [WaitStatRowId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL, 
        [WaitType] NVARCHAR(60) NOT NULL, 
        [WaitingTasksCount] BIGINT NOT NULL,
        [WaitTimeMs] BIGINT NOT NULL,
        [MaxWaitTimeMs] BIGINT NOT NULL,
        [SignalWaitTimeMs] BIGINT NOT NULL,
        CONSTRAINT [PK_{0}_WaitStatRow] PRIMARY KEY CLUSTERED ([WaitStatRowId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[WaitTypeRate]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[WaitTypeRate] (
        [WaitTypeRateId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL, 
        [WaitType] NVARCHAR(128) NOT NULL, 
        [WaitMsPerSec] FLOAT NOT NULL,
        [WaitingTasksPerSec] FLOAT NOT NULL,
        [SignalWaitMsPerSec] FLOAT NOT NULL,
        CONSTRAINT [PK_{0}_WaitTypeRate] PRIMARY KEY CLUSTERED ([WaitTypeRateId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[ActiveRequestRow]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[ActiveRequestRow] (
        [ActiveRequestRowId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL,
        [SessionId] INT NOT NULL,
        [BlockingSessionId] INT NULL,
        [WaitType] NVARCHAR(128) NOT NULL,
        [WaitTimeSec] FLOAT NOT NULL,
        [Status] VARCHAR(25) NOT NULL, 
        [Command] VARCHAR(100) NOT NULL, 
        [DatabaseName] NVARCHAR(128) NOT NULL,
        [LoginName] NVARCHAR(128) NOT NULL,
        [HostName] NVARCHAR(128) NOT NULL,
        [ProgramName] NVARCHAR(256) NOT NULL,
        [CpuTimeMs] INT NOT NULL,
        [LogicalReads] BIGINT NOT NULL,
        [PhysicalReads] BIGINT NOT NULL,
        [Writes] BIGINT NOT NULL,
        [OpenTxnCount] INT NOT NULL,
        [PercentComplete] FLOAT NOT NULL,
        [StatementText] NVARCHAR(MAX) NOT NULL,
        [IsBlocked] BIT NOT NULL,
        CONSTRAINT [PK_{0}_ActiveRequestRow] PRIMARY KEY CLUSTERED ([ActiveRequestRowId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

-- 1. Create the persistent tracking table if it does not exist
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[BlockingRow]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[BlockingRow] (
        [BlockingRowId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL,
        [SessionId] INT NOT NULL,
        [BlockingSessionId] INT NOT NULL,
        [IsBlocked] BIT NOT NULL,
        [Status] VARCHAR(25) NOT NULL,
        [LoginName] NVARCHAR(128) NOT NULL,
        [HostName] NVARCHAR(128) NOT NULL,
        [ProgramName] NVARCHAR(256) NOT NULL,
        [Command] VARCHAR(100) NOT NULL,
        [WaitType] NVARCHAR(128) NOT NULL,
        [WaitTimeSec] FLOAT NOT NULL,
        [RequestStartTime] DATETIME2(3) NULL,
        [TransactionBeginTime] DATETIME2(3) NULL,
        [OpenTranDurationSec] FLOAT NULL,
        [QueryText] NVARCHAR(MAX) NOT NULL,
        [IsVictim] BIT NOT NULL,
        [WaitResource] NVARCHAR(256) NULL,
        [IsolationLevel] VARCHAR(30) NULL,
        [MemoryGrantMb] FLOAT NULL,
        [SqlHandle] VARCHAR(130) NULL,
        [PlanHandle] VARCHAR(130) NULL,
        [StatementStartOffset] INT NULL,
        [StatementEndOffset] INT NULL,
        CONSTRAINT [PK_{0}_BlockingRow] PRIMARY KEY CLUSTERED ([BlockingRowId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[TopExpensiveQueryRow]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[TopExpensiveQueryRow] (
        [TopExpensiveQueryRowId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL,
        [SqlHandleHex] VARCHAR(130) NOT NULL,
        [PlanHandleHex] VARCHAR(130) NOT NULL,
        [DatabaseName] NVARCHAR(128) NOT NULL,
        [QueryText] NVARCHAR(MAX) NOT NULL,
        [ExecutionCount] BIGINT NOT NULL,
        [TotalElapsedMs] FLOAT NOT NULL,
        [AvgElapsedMs] FLOAT NOT NULL,
        [MaxElapsedMs] FLOAT NOT NULL,
        [TotalCpuMs] FLOAT NOT NULL,
        [AvgCpuMs] FLOAT NOT NULL,
        [MaxCpuMs] FLOAT NOT NULL,
        [TotalLogicalReads] BIGINT NOT NULL,
        [AvgLogicalReads] FLOAT NOT NULL,
        [MaxLogicalReads] BIGINT NOT NULL,
        [TotalLogicalWrites] BIGINT NOT NULL,
        [AvgLogicalWrites] FLOAT NOT NULL,
        [MaxLogicalWrites] BIGINT NOT NULL,
        [TotalIo] BIGINT NOT NULL,
        [AvgIo] FLOAT NOT NULL,
        [MaxIo] BIGINT NOT NULL,
        [QueryImpact] FLOAT NOT NULL,
        [LastExecutionTime] DATETIME2(3) NOT NULL,
        [StatementStartOffset] INT NULL,
        [StatementEndOffset] INT NULL,
        CONSTRAINT [PK_{0}_TopExpensiveQueryRow] PRIMARY KEY CLUSTERED ([TopExpensiveQueryRowId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[PerformanceMetricRow]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[PerformanceMetricRow] (
        [PerformanceMetricRowId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL,
        [CpuPercent] FLOAT NOT NULL,
        [MemoryUsagePercent] FLOAT NOT NULL,
        [TotalServerMemoryMb] FLOAT NOT NULL,
        [TargetServerMemoryMb] FLOAT NOT NULL,
        [SqlMemoryUsageMb] FLOAT NOT NULL,
        [PageLifeExpectancy] FLOAT NOT NULL,
        [IoStallReadMs] FLOAT NOT NULL,
        [IoStallWriteMs] FLOAT NOT NULL,
        [BatchRequestsPerSec] FLOAT NOT NULL,
        [UserConnections] FLOAT NOT NULL,
        CONSTRAINT [PK_{0}_PerformanceMetricRow] PRIMARY KEY CLUSTERED ([PerformanceMetricRowId] ASC)
    ) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[DeadlockEvent]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[DeadlockEvent] (
        [DeadlockEventId] BIGINT IDENTITY(1,1) NOT NULL,
        [Timestamp] DATETIME2(3) NOT NULL,
        [VictimSessionId] INT NOT NULL,
        [RawXml] XML NOT NULL,
        [FileName] NVARCHAR(260) NULL,
        [FileOffset] BIGINT NULL,
        CONSTRAINT [PK_{0}_DeadlockEvent] PRIMARY KEY CLUSTERED ([DeadlockEventId] ASC)
    );
END;

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[{0}].[DeadlockParticipant]') AND type in (N'U'))
BEGIN
    CREATE TABLE [{0}].[DeadlockParticipant] (
        [Timestamp] DATETIME2(3) NOT NULL, 
        [SessionId] INT NOT NULL, 
        [DeadlockEventId] BIGINT NOT NULL, 
        [LoginName] NVARCHAR(128) NOT NULL,
        [HostName] NVARCHAR(128) NOT NULL,
        [ProgramName] NVARCHAR(256) NOT NULL,
        [LastStatement] NVARCHAR(MAX) NOT NULL,
        [IsVictim] BIT NOT NULL, 
        CONSTRAINT [PK_{0}_DeadlockParticipant] PRIMARY KEY CLUSTERED ([Timestamp] ASC, [SessionId] ASC), -- 🌟 Key for MetaUpsert
        CONSTRAINT [FK_{0}_DeadlockParticipant_DeadlockEvent] FOREIGN KEY ([DeadlockEventId])
            REFERENCES [{0}].[DeadlockEvent] ([DeadlockEventId])
            ON DELETE CASCADE
    ) WITH (DATA_COMPRESSION = PAGE);

    CREATE NONCLUSTERED INDEX [IX_{0}_DeadlockParticipant_DeadlockEventId]
        ON [{0}].[DeadlockParticipant] ([DeadlockEventId] ASC)
        WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[{0}].[FK_{0}_DeadlockParticipant_DeadlockEvent]'))
BEGIN
    ALTER TABLE [{0}].[DeadlockParticipant] WITH CHECK
    ADD CONSTRAINT [FK_{0}_DeadlockParticipant_DeadlockEvent] FOREIGN KEY ([DeadlockEventId])
        REFERENCES [{0}].[DeadlockEvent] ([DeadlockEventId])
        ON DELETE CASCADE;
END;


IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_ExceptionLog_ExceptionDate')
BEGIN
    CREATE NONCLUSTERED INDEX IX_ExceptionLog_ExceptionDate
    ON " + AppSchemaName + @".ExceptionLog (Timestamp DESC);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_ExceptionLog_Message_Date')
BEGIN
    -- Find exceptions coming from a specific class/method
    CREATE NONCLUSTERED INDEX IX_ExceptionLog_Message_Date
    ON " + AppSchemaName + @".ExceptionLog
    (
	    Message,
        Timestamp DESC
    )
    WHERE Message IS NOT NULL;
END;


IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_{0}_WaitRateSample_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[WaitRateSample]'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_{0}_WaitRateSample_Timestamp] ON [{0}].[WaitRateSample] ([Timestamp] ASC) 
    INCLUDE ([TotalWaitMsPerSec], [TotalWaitingTasksPerSec], [ElapsedSeconds]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_{0}_WaitStatRow_Timestamp_WaitType' AND object_id = OBJECT_ID(N'[{0}].[WaitStatRow]'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_{0}_WaitStatRow_Timestamp_WaitType] ON [{0}].[WaitStatRow] ([Timestamp] ASC, [WaitType] ASC) 
    INCLUDE ([WaitingTasksCount], [WaitTimeMs], [MaxWaitTimeMs], [SignalWaitTimeMs]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_{0}_WaitTypeRate_Timestamp_WaitType' AND object_id = OBJECT_ID(N'[{0}].[WaitTypeRate]'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_{0}_WaitTypeRate_Timestamp_WaitType] ON [{0}].[WaitTypeRate] ([Timestamp] ASC, [WaitType] ASC) 
    INCLUDE ([WaitMsPerSec], [WaitingTasksPerSec], [SignalWaitMsPerSec]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_{0}_ActiveRequestRow_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[ActiveRequestRow]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_{0}_ActiveRequestRow_Timestamp] ON [{0}].[ActiveRequestRow] ([Timestamp] ASC) 
    INCLUDE ([SessionId], [BlockingSessionId], [WaitType], [WaitTimeSec], [Status], [Command], [DatabaseName], [LoginName], [CpuTimeMs], [LogicalReads], [Writes]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_{0}_BlockingRow_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[BlockingRow]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_{0}_BlockingRow_Timestamp] ON [{0}].[BlockingRow] ([Timestamp] ASC)
    INCLUDE ([SessionId], [BlockingSessionId], [IsBlocked], [Status], [LoginName], [WaitType], [WaitTimeSec], [OpenTranDurationSec]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_{0}_TopExpensiveQueryRow_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[TopExpensiveQueryRow]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_{0}_TopExpensiveQueryRow_Timestamp] ON [{0}].[TopExpensiveQueryRow] ([Timestamp] ASC)
    INCLUDE ([SqlHandleHex], [PlanHandleHex], [DatabaseName], [ExecutionCount], [TotalElapsedMs], [AvgElapsedMs], [MaxElapsedMs], [TotalCpuMs], [AvgCpuMs], [MaxCpuMs], [TotalLogicalReads], [AvgLogicalReads], [MaxLogicalReads], [QueryImpact], [LastExecutionTime]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_{0}_PerformanceMetricRow_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[PerformanceMetricRow]'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_{0}_PerformanceMetricRow_Timestamp] ON [{0}].[PerformanceMetricRow] ([Timestamp] ASC)
    INCLUDE ([CpuPercent], [MemoryUsagePercent], [TotalServerMemoryMb], [TargetServerMemoryMb], [SqlMemoryUsageMb], [PageLifeExpectancy], [IoStallReadMs], [IoStallWriteMs], [BatchRequestsPerSec], [UserConnections]) WITH (DATA_COMPRESSION = PAGE);
END;

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_{0}_DeadlockEvent_Timestamp' AND object_id = OBJECT_ID(N'[{0}].[DeadlockEvent]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_{0}_DeadlockEvent_Timestamp] ON [{0}].[DeadlockEvent] ([Timestamp] ASC) 
    INCLUDE ([VictimSessionId]);
END;

-- Existing installs: add the file/offset watermark columns that sp_ProcessLow uses to resume reading.
IF COL_LENGTH('[{0}].[DeadlockEvent]', 'FileName') IS NULL
BEGIN
    ALTER TABLE [{0}].[DeadlockEvent] ADD [FileName] NVARCHAR(260) NULL, [FileOffset] BIGINT NULL;
END;

-- Dedicated deadlock-only XE session (server-level). Without permission this is skipped and sp_ProcessLow falls back to system_health.
BEGIN TRY
    IF NOT EXISTS (SELECT 1 FROM sys.server_event_sessions WHERE name = N'JEO3_Deadlocks')
    BEGIN
        CREATE EVENT SESSION [JEO3_Deadlocks] ON SERVER
        ADD EVENT sqlserver.xml_deadlock_report
        ADD TARGET package0.event_file (SET filename = N'JEO3_Deadlocks', max_file_size = 5, max_rollover_files = 2)
        WITH (MAX_DISPATCH_LATENCY = 1 SECONDS, STARTUP_STATE = ON);
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.dm_xe_sessions WHERE name = N'JEO3_Deadlocks')
    BEGIN
        ALTER EVENT SESSION [JEO3_Deadlocks] ON SERVER STATE = START;
    END;
END TRY
BEGIN CATCH
    PRINT 'JEO3_Deadlocks session not created; sp_ProcessLow will read system_health.';
END CATCH;";
        #endregion

        #region Procedures
        // ── HIGH FREQUENCY PROCEDURE
        public const string ProcessProcedureHighName = "[{0}].[sp_ProcessHigh]";
        public const string CreateProcessProcedureHigh = @"
CREATE OR ALTER PROCEDURE " + ProcessProcedureHighName + @"
(
     @IsInitialLoad BIT = 0,
     @MinTimestamp DATETIME2 = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @CurrentTime DATETIME2 = SYSUTCDATETIME();
    DECLARE @FallbackTime DATETIME = DATEADD(HOUR, -3, GETUTCDATE());
    DECLARE @QueryFilter DATETIME = COALESCE(@MinTimestamp, @FallbackTime);
    -- BUG - FIX - MonitorInstance table doesnt specify environment type
    DECLARE @UseDemoWaitMode BIT = (SELECT TOP 1 [UseDemoWaitMode] FROM [" + AppSchemaName + @"].[MonitorInstance] ORDER BY [Id] DESC);

    IF OBJECT_ID('tempdb..#TempWaitStats') IS NOT NULL
    BEGIN
        DROP TABLE #TempWaitStats;
    END;
    IF OBJECT_ID('tempdb..#TempPerformance') IS NOT NULL
    BEGIN
        DROP TABLE #TempPerformance;
    END;

    IF @QueryFilter < @FallbackTime 
    BEGIN 
        SET @QueryFilter = @FallbackTime; 
    END;

    IF @IsInitialLoad = 1
    BEGIN
        SELECT * FROM [{0}].[WaitStatRow] WHERE [Timestamp] >= @QueryFilter ORDER BY [Timestamp] ASC;
        SELECT * FROM [{0}].[PerformanceMetricRow] WHERE [Timestamp] >= @QueryFilter ORDER BY [Timestamp] ASC;    
    END
    ELSE
    BEGIN
        CREATE TABLE #TempWaitStats (
            [Timestamp] DATETIME, [WaitType] NVARCHAR(60), [WaitingTasksCount] BIGINT, 
            [WaitTimeMs] BIGINT, [MaxWaitTimeMs] BIGINT, [SignalWaitTimeMs] BIGINT
        );

        CREATE TABLE #TempPerformance (
            [Timestamp] DATETIME, [CpuPercent] INT, [MemoryUsagePercent] DECIMAL(5,2), [TotalServerMemoryMb] FLOAT, 
            [TargetServerMemoryMb] FLOAT, [SqlMemoryUsageMb] FLOAT, [PageLifeExpectancy] BIGINT, 
            [IoStallReadMs] BIGINT, [IoStallWriteMs] BIGINT, [BatchRequestsPerSec] BIGINT, [UserConnections] BIGINT
        );
       
        IF @UseDemoWaitMode = 1
            BEGIN
                INSERT INTO #TempWaitStats
                SELECT TOP (35)
                    @CurrentTime AS Timestamp, wait_type AS WaitType, waiting_tasks_count AS WaitingTasksCount,
                    wait_time_ms AS WaitTimeMs, max_wait_time_ms AS MaxWaitTimeMs, signal_wait_time_ms AS SignalWaitTimeMs
                FROM sys.dm_os_wait_stats WITH (NOLOCK)
                WHERE 
                    (waiting_tasks_count > 0 OR wait_time_ms > 0 OR max_wait_time_ms > 0 OR signal_wait_time_ms > 0)
                    AND wait_type NOT IN (
                        'SLEEP_TASK', 'SLEEP_SYSTEMTASK', 'SLEEP_DBSTARTUP', 'SLEEP_DBTASK', 'SLEEP_TEMPDBSTARTUP',
                        'SLEEP_MASTERDBREADY', 'SLEEP_MASTERMDREADY', 'SLEEP_MASTERUPGRADED', 'SLEEP_MSDBSTARTUP',
                        'SLEEP_BUFFERPOOL_FREEPAGES', 'BROKER_TO_FLUSH', 'BROKER_TASK_STOP', 'BROKER_EVENTHANDLER',
                        'BROKER_TRANSMITTER', 'CHECKPOINT_QUEUE', 'DBMIRROR_EVENTS_QUEUE', 'DISPATCHER_QUEUE_SEMAPHORE',
                        'CLR_AUTO_EVENT', 'CLR_MANUAL_EVENT', 'CLR_SEMAPHORE', 'FT_IFTS_SCHEDULER_IDLE_WAIT',
                        'HADR_FILESTREAM_IOMGR_IOCOMPLETION', 'HADR_WORK_QUEUE', 'LAZYWRITER_SLEEP', 'LOGMGR_QUEUE',
                        'ONDEMAND_TASK_QUEUE', 'REQUEST_FOR_DEADLOCK_SEARCH', 'RESOURCE_QUEUE', 'SERVER_IDLE_CHECK',
                        'SNI_HTTP_ACCEPT', 'SP_SERVER_DIAGNOSTICS_SLEEP', 'SQLTRACE_BUFFER_FLUSH', 'SQLTRACE_INCREMENTAL_FLUSH_SLEEP',
                        'WAITFOR', 'XE_DISPATCHER_WAIT', 'XE_TIMER_EVENT', 'XE_LIVE_TARGET_TVF', 'NUMA_STATIC_PRIMARY_ALLOC_QUEUE',
                        'DIRTY_PAGE_POLL', 'QDS_ASYNC_QUEUE', 'QDS_CLEANUP_STALE_QUERIES_TASK_MAIN_LOOP_SLEEP'
                    );
            END
        ELSE
            BEGIN
                INSERT INTO #TempWaitStats
                SELECT TOP (35)
                    @CurrentTime AS Timestamp, wait_type AS WaitType, waiting_tasks_count AS WaitingTasksCount,
                    wait_time_ms AS WaitTimeMs, max_wait_time_ms AS MaxWaitTimeMs, signal_wait_time_ms AS SignalWaitTimeMs
                FROM sys.dm_os_wait_stats WITH (NOLOCK)
                WHERE 
                    (waiting_tasks_count > 0 OR wait_time_ms > 0 OR max_wait_time_ms > 0 OR signal_wait_time_ms > 0)
                    -- ============================================================================
                    -- MODE 1 (ACTIVE): PRODUCTION / TRUE BOTTLENECK FILTER
                    -- Excludes all idle background worker loops, queues, and OS preemptive naps
                    -- so only genuine user/query waits (I/O, locks, CPU, network) are recorded.
                    -- Best paired with YAxis Type = AxisType.Log (Min = 1) on idle databases.
                    -- ============================================================================
                    AND wait_type NOT LIKE N'SLEEP_%'
                    AND wait_type NOT LIKE N'%_QUEUE'
                    AND wait_type NOT LIKE N'BROKER_%'
                    AND wait_type NOT LIKE N'HADR_%'
                    AND wait_type NOT LIKE N'XE_%'
                    AND wait_type NOT LIKE N'QDS_%'
                    AND wait_type NOT LIKE N'PREEMPTIVE_%'
                    AND wait_type NOT LIKE N'PWAIT_%'
                    AND wait_type NOT IN (
                        N'SOS_WORK_DISPATCHER', N'DIRTY_PAGE_POLL', N'DISPATCHER_QUEUE_SEMAPHORE',
                        N'CLR_AUTO_EVENT', N'CLR_MANUAL_EVENT', N'CLR_SEMAPHORE',
                        N'FT_IFTS_SCHEDULER_IDLE_WAIT', N'ONDEMAND_TASK_QUEUE',
                        N'REQUEST_FOR_DEADLOCK_SEARCH', N'RESOURCE_QUEUE', N'SERVER_IDLE_CHECK',
                        N'SNI_HTTP_ACCEPT', N'SP_SERVER_DIAGNOSTICS_SLEEP', N'SQLTRACE_BUFFER_FLUSH',
                        N'SQLTRACE_INCREMENTAL_FLUSH_SLEEP', N'UCS_SESSION_REGISTRATION',
                        N'WAITFOR', N'WAIT_XTP_OFFLINE_CKPT_NEW_LOG', N'WAIT_XTP_HOST_WAIT',
                        N'WAIT_XTP_CKPT_CLOSE'
                    );
            
                    -- ============================================================================
                    -- MODE 2 (COMMENTED OUT): RAW / HIGH-ACTIVITY DISPLAY FODDER
                    -- Swap Mode 1 for Mode 2 if you want background OS/queue timers included
                    -- to generate higher-amplitude chart movement without running load tests.
                    -- ============================================================================
                    --AND wait_type NOT LIKE N'SLEEP_%'
                    --AND wait_type NOT LIKE N'BROKER_%'
                    --AND wait_type NOT LIKE N'XE_%'
                    --AND wait_type NOT LIKE N'QDS_%'
                    --AND wait_type NOT LIKE N'PWAIT_%'
                    --AND wait_type NOT IN (
                    --    N'SOS_WORK_DISPATCHER', N'CHECKPOINT_QUEUE', N'DIRTY_PAGE_POLL',
                    --    N'DISPATCHER_QUEUE_SEMAPHORE', N'CLR_AUTO_EVENT', N'CLR_MANUAL_EVENT',
                    --    N'CLR_SEMAPHORE', N'DBMIRROR_EVENTS_QUEUE', N'FT_IFTS_SCHEDULER_IDLE_WAIT',
                    --    N'HADR_FILESTREAM_IOMGR_IOCOMPLETION', N'HADR_WORK_QUEUE', N'LAZYWRITER_SLEEP',
                    --    N'LOGMGR_QUEUE', N'ONDEMAND_TASK_QUEUE', N'REQUEST_FOR_DEADLOCK_SEARCH',
                    --    N'RESOURCE_QUEUE', N'SERVER_IDLE_CHECK', N'SNI_HTTP_ACCEPT',
                    --    N'SP_SERVER_DIAGNOSTICS_SLEEP', N'SQLTRACE_BUFFER_FLUSH',
                    --    N'SQLTRACE_INCREMENTAL_FLUSH_SLEEP', N'UCS_SESSION_REGISTRATION',
                    --    N'WAITFOR', N'WAIT_XTP_OFFLINE_CKPT_NEW_LOG', N'WAIT_XTP_HOST_WAIT',
                    --    N'WAIT_XTP_CKPT_CLOSE'
                    --);

            END;

        INSERT INTO [{0}].[WaitStatRow] SELECT * FROM #TempWaitStats;
" + @"
    /* Performance snapshot */
        ;WITH AggregatedCounters AS (
            SELECT
                MAX(CASE WHEN pc.counter_name = N'Total Server Memory (KB)' THEN pc.cntr_value END) * 1.0 / 1024 AS TotalServerMemoryMb,
                MAX(CASE WHEN pc.counter_name = N'Target Server Memory (KB)' THEN pc.cntr_value END) * 1.0 / 1024 AS TargetServerMemoryMb,
                MAX(CASE WHEN pc.counter_name = N'Page life expectancy' THEN pc.cntr_value END) AS PageLifeExpectancy,
                MAX(CASE WHEN pc.counter_name = N'Batch Requests/sec' THEN pc.cntr_value END) AS BatchRequestsPerSec,
                MAX(CASE WHEN pc.counter_name = N'User Connections' THEN pc.cntr_value END) AS UserConnections
            FROM sys.dm_os_performance_counters AS pc WITH (NOLOCK)
            WHERE
                pc.counter_name IN (
                    N'Total Server Memory (KB)',
                    N'Target Server Memory (KB)',
                    N'Page life expectancy',
                    N'Batch Requests/sec',
                    N'User Connections'
                )
                AND (
                    pc.object_name LIKE N'%Memory Manager%'
                    OR pc.object_name LIKE N'%Buffer Manager%'
                    OR pc.object_name LIKE N'%SQL Statistics%'
                    OR pc.object_name LIKE N'%General Statistics%'
                )
        ),
        CpuSnapshot AS (
            SELECT TOP 1
                ISNULL(x.record.value('(./Record/SchedulerMonitorEvent/SystemHealth/ProcessUtilization)[1]', 'int'), 0) AS CpuPercent
            FROM (
                SELECT CAST(record AS XML) AS record
                FROM sys.dm_os_ring_buffers WITH (NOLOCK)
                WHERE ring_buffer_type = N'RING_BUFFER_SCHEDULER_MONITOR'
                  AND record LIKE '%<SystemHealth>%'
            ) AS x
            ORDER BY x.record.value('(./Record/@time)[1]', 'bigint') DESC
        ),
        IoSnapshot AS (
            SELECT
                ISNULL(SUM(io_stall_read_ms), 0) AS IoStallReadMs,
                ISNULL(SUM(io_stall_write_ms), 0) AS IoStallWriteMs
            FROM sys.dm_io_virtual_file_stats(NULL, NULL)
        )
        INSERT INTO #TempPerformance
        SELECT
            @CurrentTime AS Timestamp,
            cpu.CpuPercent,
            ISNULL(CAST((CAST(proc_mem.physical_memory_in_use_kb AS FLOAT) / NULLIF(sys_mem.total_physical_memory_kb, 0)) * 100 AS DECIMAL(5, 2)), 0.00) AS MemoryUsagePercent,
            counters.TotalServerMemoryMb,
            counters.TargetServerMemoryMb,
            CAST(proc_mem.physical_memory_in_use_kb AS FLOAT) / 1024.0 AS SqlMemoryUsageMb,
            counters.PageLifeExpectancy,
            io.IoStallReadMs,
            io.IoStallWriteMs,
            counters.BatchRequestsPerSec,
            counters.UserConnections
        FROM sys.dm_os_sys_memory AS sys_mem WITH (NOLOCK)
        CROSS JOIN sys.dm_os_process_memory AS proc_mem WITH (NOLOCK)
        CROSS JOIN IoSnapshot AS io
        CROSS JOIN AggregatedCounters AS counters
        CROSS JOIN CpuSnapshot AS cpu;

        -- This will now safely transfer exactly 1 row per transaction run
        INSERT INTO [{0}].[PerformanceMetricRow] SELECT * FROM #TempPerformance;

        SELECT * FROM #TempWaitStats;
        SELECT * FROM #TempPerformance;

        DROP TABLE #TempWaitStats;
        DROP TABLE #TempPerformance;
    END
END";

        // ── MEDIUM FREQUENCY PROCEDURE
        public const string ProcessProcedureMediumName = "[{0}].[sp_ProcessMedium]";
        public const string CreateProcessProcedureMedium = @"
CREATE OR ALTER PROCEDURE " + ProcessProcedureMediumName + @"
(
     @IsInitialLoad BIT = 0,
     @MinTimestamp DATETIME2 = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CurrentTime DATETIME = GETUTCDATE();
    DECLARE @FallbackTime DATETIME = DATEADD(HOUR, -3, GETUTCDATE());
    -- Use the passed timestamp, otherwise default to 3 hours ago (safety net)
    DECLARE @QueryFilter DATETIME = COALESCE(@MinTimestamp, @FallbackTime);
    
    -- Dynamic variable for Expensive Queries: start from the last known record, or the filter if empty
    DECLARE @LastTopExpensiveQueryTime DATETIME = COALESCE((SELECT MAX(Timestamp) FROM [{0}].[TopExpensiveQueryRow]), @QueryFilter);

    IF OBJECT_ID('tempdb..#TempActiveRequests') IS NOT NULL
    BEGIN
        DROP TABLE #TempActiveRequests;
    END;
    IF OBJECT_ID('tempdb..#TempBlockingRows') IS NOT NULL
    BEGIN
        DROP TABLE #TempBlockingRows;
    END;
    IF OBJECT_ID('tempdb..#TempExpensiveQueries') IS NOT NULL
    BEGIN
        DROP TABLE #TempExpensiveQueries;
    END;

    -- Safety Cap: If someone passes a date older than 3 hours, force it to 3 hours to prevent huge loads
    IF @QueryFilter < @FallbackTime 
    BEGIN 
        SET @QueryFilter = @FallbackTime; 
    END;

    IF @IsInitialLoad = 1
    BEGIN
        SELECT * FROM [{0}].[ActiveRequestRow] WHERE [Timestamp] >= @QueryFilter ORDER BY [Timestamp] ASC;        
        SELECT * FROM [{0}].[BlockingRow] WHERE [Timestamp] >= @QueryFilter ORDER BY [Timestamp] ASC;    
        SELECT * FROM [{0}].[TopExpensiveQueryRow] WHERE [Timestamp] >= @QueryFilter ORDER BY [Timestamp] ASC;
    END
    ELSE
    BEGIN
        CREATE TABLE #TempActiveRequests (
            [Timestamp] DATETIME, [SessionId] INT, [BlockingSessionId] INT, [WaitType] NVARCHAR(60), [WaitTimeSec] NUMERIC(18,3), 
            [Status] NVARCHAR(30), [Command] NVARCHAR(32), [DatabaseName] NVARCHAR(128), [LoginName] NVARCHAR(128), [HostName] NVARCHAR(128), 
            [ProgramName] NVARCHAR(128), [CpuTimeMs] INT, [LogicalReads] BIGINT, [PhysicalReads] BIGINT, [Writes] BIGINT, 
            [OpenTxnCount] INT, [PercentComplete] REAL, [StatementText] NVARCHAR(MAX), [IsBlocked] INT
        );

        CREATE TABLE #TempBlockingRows (
            [Timestamp] DATETIME, [SessionId] INT, [BlockingSessionId] INT, [IsBlocked] INT, [Status] NVARCHAR(30), 
            [LoginName] NVARCHAR(128), [HostName] NVARCHAR(128), [ProgramName] NVARCHAR(128), [Command] NVARCHAR(32), 
            [WaitType] NVARCHAR(60), [WaitTimeSec] NUMERIC(18,3), [RequestStartTime] DATETIME, [TransactionBeginTime] DATETIME, 
            [OpenTranDurationSec] INT, [QueryText] NVARCHAR(MAX), [IsVictim] INT,
            [WaitResource] NVARCHAR(256), [IsolationLevel] VARCHAR(30), [MemoryGrantMb] FLOAT, [SqlHandle] VARCHAR(130), 
            [PlanHandle] VARCHAR(130), [StatementStartOffset] INT, [StatementEndOffset] INT
        );

        CREATE TABLE #TempExpensiveQueries (
            [Timestamp] DATETIME, [SqlHandleHex] VARCHAR(130), [PlanHandleHex] VARCHAR(130), [DatabaseName] NVARCHAR(128), 
            [QueryText] NVARCHAR(MAX), [ExecutionCount] BIGINT, [TotalElapsedMs] FLOAT, [AvgElapsedMs] FLOAT, [MaxElapsedMs] FLOAT, 
            [TotalCpuMs] FLOAT, [AvgCpuMs] FLOAT, [MaxCpuMs] FLOAT, [TotalLogicalReads] BIGINT, [AvgLogicalReads] FLOAT, 
            [MaxLogicalReads] BIGINT, [TotalLogicalWrites] BIGINT, [AvgLogicalWrites] FLOAT, [MaxLogicalWrites] BIGINT, 
            [TotalIo] BIGINT, [AvgIo] FLOAT, [MaxIo] BIGINT, [QueryImpact] FLOAT, [LastExecutionTime] DATETIME,
            [StatementStartOffset] INT, [StatementEndOffset] INT
        );

        INSERT INTO #TempActiveRequests
        SELECT TOP 50    
            @CurrentTime AS Timestamp, r.session_id AS SessionId, r.blocking_session_id AS BlockingSessionId,
            COALESCE(r.wait_type, 'UNKNOWN') AS WaitType, ISNULL(r.wait_time, 0) / 1000.0 AS WaitTimeSec,    
            r.status AS Status, r.command AS Command, ISNULL(DB_NAME(r.database_id), '') AS DatabaseName,    
            ISNULL(s.login_name, '') AS LoginName, ISNULL(s.host_name, '') AS HostName, ISNULL(s.program_name, '') AS ProgramName,    
            ISNULL(r.cpu_time, 0) AS CpuTimeMs, ISNULL(r.logical_reads, 0) AS LogicalReads, ISNULL(r.reads, 0) AS PhysicalReads,    
            ISNULL(r.writes, 0) AS Writes, ISNULL(r.open_transaction_count, 0) AS OpenTxnCount, ISNULL(r.percent_complete, 0) AS PercentComplete,    
            ISNULL(SUBSTRING(t.text, (r.statement_start_offset / 2) + 1, ((CASE r.statement_end_offset WHEN -1 THEN DATALENGTH(t.text) ELSE r.statement_end_offset END - r.statement_start_offset) / 2) + 1), '') AS StatementText,
            (CASE WHEN r.blocking_session_id > 0 THEN 1 ELSE 0 END) AS IsBlocked
        FROM sys.dm_exec_requests r WITH (NOLOCK)
        JOIN sys.dm_exec_sessions s WITH (NOLOCK) ON r.session_id = s.session_id
        OUTER APPLY sys.dm_exec_sql_text(r.sql_handle) t
        WHERE r.session_id > 50 AND r.session_id <> @@SPID;

        INSERT INTO [{0}].[ActiveRequestRow] SELECT * FROM #TempActiveRequests;

        -- 1. Identify all active blocking relationships directly from requests
        WITH RawBlocking AS (
            SELECT 
                r.session_id AS BlockedSessionId, 
                r.blocking_session_id AS BlockingSessionId
            FROM sys.dm_exec_requests r WITH (NOLOCK) 
            WHERE r.blocking_session_id <> 0
        ),

        -- 2. Find the Root Blockers (Sessions that are blocking others but NOT blocked themselves)
        RootBlockers AS (
            SELECT DISTINCT 
                BlockingSessionId AS SessionId,
                CAST(0 AS SMALLINT) AS DirectBlockingSessionId, -- FIXED: Force data type matching
                1 AS ChainLevel,
                CAST(BlockingSessionId AS VARCHAR(MAX)) AS BlockChainPath,
                BlockingSessionId AS RootBlockingSessionId
            FROM RawBlocking
            WHERE BlockingSessionId NOT IN (SELECT BlockedSessionId FROM RawBlocking)
        ),

        -- 3. Recursively build the full chain hierarchy down to the last victims
        BlockingHierarchy AS (
            -- Anchor: Start with the root blockers
            SELECT SessionId, DirectBlockingSessionId, ChainLevel, BlockChainPath, RootBlockingSessionId 
            FROM RootBlockers

            UNION ALL

            -- Recursive Step: Add the sessions being blocked by the previous tier
            SELECT 
                rb.BlockedSessionId AS SessionId,
                rb.BlockingSessionId AS DirectBlockingSessionId, -- This is a SMALLINT
                bh.ChainLevel + 1 AS ChainLevel,
                bh.BlockChainPath + ' -> ' + CAST(rb.BlockedSessionId AS VARCHAR(MAX)) AS BlockChainPath,
                bh.RootBlockingSessionId
            FROM RawBlocking rb
            INNER JOIN BlockingHierarchy bh ON rb.BlockingSessionId = bh.SessionId
        ),

        -- 4. Deduplicate connection handles to account for Multiple Active Result Sets (MARS)
        UniqueConnections AS (
            SELECT 
                session_id, 
                MAX(most_recent_sql_handle) AS most_recent_sql_handle
            FROM sys.dm_exec_connections WITH (NOLOCK)
            GROUP BY session_id
        )

        -- 5. Final select and insert into your temp table
        INSERT INTO #TempBlockingRows
        (
            [Timestamp], [SessionId], [BlockingSessionId], [IsBlocked], [Status], 
            [LoginName], [HostName], [ProgramName], [Command], [WaitType], 
            [WaitTimeSec], [RequestStartTime], [TransactionBeginTime], [OpenTranDurationSec], [QueryText], 
            [IsVictim], [WaitResource], [IsolationLevel], [MemoryGrantMb], [SqlHandle], 
            [PlanHandle], [StatementStartOffset], [StatementEndOffset]
        )
        SELECT 
            [Timestamp], [SessionId], [BlockingSessionId], [IsBlocked], [Status], 
            [LoginName], [HostName], [ProgramName], [Command], [WaitType], 
            [WaitTimeSec], [RequestStartTime], [TransactionBeginTime], [OpenTranDurationSec], [QueryText], 
            [IsVictim], [WaitResource], [IsolationLevel], [MemoryGrantMb], [SqlHandle], 
            [PlanHandle], [StatementStartOffset], [StatementEndOffset]
        FROM
        (
            SELECT
                @CurrentTime AS Timestamp, 
                s.session_id AS SessionId, 
                h.DirectBlockingSessionId AS BlockingSessionId,
                (CASE WHEN h.DirectBlockingSessionId > 0 THEN 1 ELSE 0 END) AS IsBlocked, 
                s.status AS Status,
                ISNULL(s.login_name, '') AS LoginName, 
                ISNULL(s.host_name, '') AS HostName, 
                ISNULL(s.program_name, '') AS ProgramName, 
                ISNULL(r.command, 'IDLE') AS Command,
                COALESCE(r.wait_type, 'NOT_WAITING') AS WaitType, 
                ISNULL(r.wait_time, 0) / 1000.0 AS WaitTimeSec, 
                r.start_time AS RequestStartTime,
                tat.transaction_begin_time AS TransactionBeginTime,
                CASE 
                    WHEN tat.transaction_begin_time IS NOT NULL 
                    THEN DATEDIFF(SECOND, tat.transaction_begin_time, SYSDATETIME()) 
                    ELSE NULL 
                END AS OpenTranDurationSec,
                -- Bulletproof Query Text extraction:
                -- 1. Check active request text -> 2. Check connection text -> 3. Fallback to input buffer
                COALESCE(t.text, ib.event_info, '') AS QueryText, 
                (CASE WHEN h.DirectBlockingSessionId > 0 THEN 1 ELSE 0 END) AS IsVictim,

                ISNULL(r.wait_resource, '') AS WaitResource,
                CASE s.transaction_isolation_level 
                    WHEN 0 THEN 'Unspecified' WHEN 1 THEN 'ReadUncommitted' 
                    WHEN 2 THEN 'ReadCommitted' WHEN 3 THEN 'RepeatableRead' 
                    WHEN 4 THEN 'Serializable' WHEN 5 THEN 'Snapshot' 
                    ELSE 'Unknown' END AS IsolationLevel,
                    ISNULL(r.granted_query_memory, 0) * 8.0 / 1024.0 AS MemoryGrantMb, -- Convert 8KB pages to MB
                    -- The Magic Fallback Fix: If active request handle is gone, pull the connection layer handle!
                    CONVERT(VARCHAR(130), COALESCE(r.sql_handle, c.most_recent_sql_handle), 1) AS SqlHandle,
                    CONVERT(VARCHAR(130), r.plan_handle, 1) AS PlanHandle,
                    ISNULL(r.statement_start_offset, 0) AS StatementStartOffset,
                    ISNULL(r.statement_end_offset, -1) AS StatementEndOffset
            FROM BlockingHierarchy h
            JOIN sys.dm_exec_sessions s WITH (NOLOCK) ON s.session_id = h.SessionId
            LEFT JOIN sys.dm_exec_requests r WITH (NOLOCK) ON r.session_id = s.session_id
            LEFT JOIN UniqueConnections c ON c.session_id = s.session_id
            LEFT JOIN sys.dm_tran_session_transactions tst WITH (NOLOCK) ON tst.session_id = s.session_id AND tst.is_user_transaction = 1
            LEFT JOIN sys.dm_tran_active_transactions tat WITH (NOLOCK) ON tat.transaction_id = tst.transaction_id
            OUTER APPLY sys.dm_exec_sql_text(COALESCE(r.sql_handle, c.most_recent_sql_handle)) t
            OUTER APPLY sys.dm_exec_input_buffer(s.session_id, NULL) ib
        ) X;

        INSERT INTO [{0}].[BlockingRow] SELECT * FROM #TempBlockingRows;


        INSERT INTO #TempExpensiveQueries (
            Timestamp, SqlHandleHex, PlanHandleHex, DatabaseName, QueryText,
            ExecutionCount, TotalElapsedMs, AvgElapsedMs, MaxElapsedMs,    
            TotalCpuMs, AvgCpuMs, MaxCpuMs, TotalLogicalReads, AvgLogicalReads, 
            MaxLogicalReads, TotalLogicalWrites, AvgLogicalWrites, MaxLogicalWrites,    
            TotalIo, AvgIo, MaxIo, QueryImpact, LastExecutionTime,
            StatementStartOffset, StatementEndOffset
        )
        SELECT 
            Timestamp, SqlHandleHex, PlanHandleHex, DatabaseName, QueryText,
            ExecutionCount, TotalElapsedMs, AvgElapsedMs, MaxElapsedMs,    
            TotalCpuMs, AvgCpuMs, MaxCpuMs, TotalLogicalReads, AvgLogicalReads, 
            MaxLogicalReads, TotalLogicalWrites, AvgLogicalWrites, MaxLogicalWrites,    
            TotalIo, AvgIo, MaxIo, QueryImpact, LastExecutionTime,
            StatementStartOffset, StatementEndOffset
        FROM 
        (
            SELECT TOP 50
                @CurrentTime AS Timestamp,
                sys.fn_varbintohexstr(qs.sql_handle) AS SqlHandleHex,
                sys.fn_varbintohexstr(qs.plan_handle) AS PlanHandleHex,
                ISNULL(DB_NAME(st.dbid), '<Unknown>') AS DatabaseName,
                ISNULL(SUBSTRING(st.text, (qs.statement_start_offset / 2) + 1, ((CASE qs.statement_end_offset WHEN -1 THEN DATALENGTH(st.text) ELSE qs.statement_end_offset END - qs.statement_start_offset) / 2) + 1), '') AS QueryText,
                qs.execution_count AS ExecutionCount,    
                qs.total_elapsed_time / 1000.0 AS TotalElapsedMs,
                (qs.total_elapsed_time / 1000.0) / NULLIF(qs.execution_count, 0) AS AvgElapsedMs,
                qs.max_elapsed_time / 1000.0 AS MaxElapsedMs,    
                qs.total_worker_time / 1000.0 AS TotalCpuMs,
                (qs.total_worker_time / 1000.0) / NULLIF(qs.execution_count, 0) AS AvgCpuMs,
                qs.max_worker_time / 1000.0 AS MaxCpuMs,    
                qs.total_logical_reads AS TotalLogicalReads,
                (qs.total_logical_reads * 1.0) / NULLIF(qs.execution_count, 0) AS AvgLogicalReads,
                qs.max_logical_reads AS MaxLogicalReads,    
                qs.total_logical_writes AS TotalLogicalWrites,
                (qs.total_logical_writes * 1.0) / NULLIF(qs.execution_count, 0) AS AvgLogicalWrites,
                qs.max_logical_writes AS MaxLogicalWrites,    
                (qs.total_logical_reads + qs.total_logical_writes) AS TotalIo,
                ((qs.total_logical_reads + qs.total_logical_writes) * 1.0) / NULLIF(qs.execution_count, 0) AS AvgIo,
                (qs.max_logical_reads + qs.max_logical_writes) AS MaxIo,
                LOG10(CASE WHEN ((qs.total_worker_time * 3) + qs.total_logical_reads + qs.total_logical_writes) <= 0 THEN 1 ELSE ((qs.total_worker_time * 3) + qs.total_logical_reads + qs.total_logical_writes) END) AS QueryImpact,
                qs.last_execution_time AS LastExecutionTime,
                CAST(qs.statement_start_offset AS INT) AS StatementStartOffset,
                CAST(qs.statement_end_offset AS INT) AS StatementEndOffset
            FROM sys.dm_exec_query_stats AS qs WITH (NOLOCK)
            CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
                --sys.dm_exec_requests - session id
            WHERE qs.last_execution_time >= CAST(@LastTopExpensiveQueryTime AT TIME ZONE 'UTC' AT TIME ZONE 'Eastern Standard Time' AS DATETIME2) AND st.text NOT LIKE '%sys.dm_exec_query_stats%'
        ) Y;

        INSERT INTO [{0}].[TopExpensiveQueryRow] SELECT * FROM #TempExpensiveQueries;

        SELECT * FROM #TempActiveRequests;
        SELECT * FROM #TempBlockingRows;
        SELECT * FROM #TempExpensiveQueries;

        DROP TABLE #TempActiveRequests;
        DROP TABLE #TempBlockingRows;
        DROP TABLE #TempExpensiveQueries;
    END
END";

        // ── LOW FREQUENCY PROCEDURE
        public const string ProcessProcedureLowName = "[{0}].[sp_ProcessLow]";
        public const string CreateProcessProcedureLow = @"
CREATE OR ALTER PROCEDURE " + ProcessProcedureLowName + @"
(
    @IsInitialLoad BIT = 0,
    @MinTimestamp DATETIME2 = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FallbackTime DATETIME2 = DATEADD(HOUR, -3, SYSUTCDATETIME());
    DECLARE @QueryFilter DATETIME2 = COALESCE(@MinTimestamp, @FallbackTime);

    IF @QueryFilter < @FallbackTime
    BEGIN
        SET @QueryFilter = @FallbackTime;
    END;

    DECLARE @LastDeadlockEventTime DATETIME2 = COALESCE(
        (SELECT MAX([Timestamp]) FROM [{0}].[DeadlockEvent]),
        @QueryFilter
    );

    IF @IsInitialLoad = 1
    BEGIN
        -- Explicit columns so the new FileName/FileOffset watermark columns never reach the client.
        SELECT [DeadlockEventId], [Timestamp], [VictimSessionId], [RawXml]
        FROM [{0}].[DeadlockEvent]
        WHERE [Timestamp] >= @QueryFilter
        ORDER BY [Timestamp] ASC;
        RETURN;
    END;

    -- Prefer the dedicated deadlock session; fall back to system_health until it is running.
    DECLARE @SessionTag NVARCHAR(50) = CASE WHEN EXISTS (SELECT 1 FROM sys.dm_xe_sessions WHERE name = N'JEO3_Deadlocks') THEN N'JEO3_Deadlocks' ELSE N'system_health' END;
    DECLARE @FilePattern NVARCHAR(260) = @SessionTag + N'*.xel';

    -- Resume point: the last file/offset we read from this same session, so each poll only reads new events.
    DECLARE @LastFile NVARCHAR(260), @LastOffset BIGINT;

    SELECT TOP (1) @LastFile = [FileName], @LastOffset = [FileOffset]
    FROM [{0}].[DeadlockEvent]
    WHERE [FileName] LIKE N'%' + @SessionTag + N'%'
    ORDER BY [DeadlockEventId] DESC;

    IF OBJECT_ID('tempdb..#TempDeadlocks') IS NOT NULL
    BEGIN
        DROP TABLE #TempDeadlocks;
    END;

    CREATE TABLE #TempDeadlocks
    (
        [Timestamp] DATETIME2,
        [VictimSessionId] VARCHAR(50),
        [RawXml] XML,
        [FileName] NVARCHAR(260),
        [FileOffset] BIGINT
    );

    -- Second attempt re-reads from the start if the remembered file has rolled over.
    DECLARE @Attempt INT = 0;

    WHILE @Attempt < 2
    BEGIN
        BEGIN TRY
            INSERT INTO #TempDeadlocks ([Timestamp], [VictimSessionId], [RawXml], [FileName], [FileOffset])
            SELECT
                CAST(r.timestamp_utc AS DATETIME2(3)),
                x.EventXml.value('(event/data[@name=""xml_report""]/value/deadlock/process-list/process[@id = ../../victim-list/victimProcess/@id]/@spid)[1]', 'varchar(50)'),
                x.EventXml.query('event/data[@name=""xml_report""]/value/deadlock'),
                r.file_name,
                r.file_offset
            FROM sys.fn_xe_file_target_read_file(@FilePattern, NULL, @LastFile, @LastOffset) AS r
            CROSS APPLY (SELECT CAST(r.event_data AS XML) AS EventXml) AS x
            WHERE r.object_name = 'xml_deadlock_report'
              AND CAST(r.timestamp_utc AS DATETIME2(3)) > @LastDeadlockEventTime;

            BREAK;
        END TRY
        BEGIN CATCH
            IF @Attempt = 1
            BEGIN
                THROW;
            END;

            SELECT @LastFile = NULL, @LastOffset = NULL, @Attempt = 1;
        END CATCH;
    END;

    INSERT INTO [{0}].[DeadlockEvent] ([Timestamp], [VictimSessionId], [RawXml], [FileName], [FileOffset])
    OUTPUT inserted.[DeadlockEventId], inserted.[Timestamp], inserted.[VictimSessionId], inserted.[RawXml]
    SELECT [Timestamp], [VictimSessionId], [RawXml], [FileName], [FileOffset]
    FROM #TempDeadlocks
    ORDER BY [Timestamp] ASC;

    DROP TABLE #TempDeadlocks;
END;";

        // ── UPDATE Demo Flag PROCEDURE
        public const string ProcedureUpdateDemoWaitFlagName = $"[{AppSchemaName}].[sp_MonitorInstance_UpdateDemoWaitFlag]";
        public const string CreateProcedureUpdateDemoWaitFlag = @"
CREATE OR ALTER PROCEDURE " + ProcedureUpdateDemoWaitFlagName + @"
(
     @DemoWaitModeValue BIT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    -- BUG - FIX - MonitorInstance table doesnt specify environment type
    UPDATE target
    SET [UseDemoWaitMode] = COALESCE(@DemoWaitModeValue, CAST([UseDemoWaitMode] ^ 1 AS BIT))
    OUTPUT INSERTED.[UseDemoWaitMode]
    FROM (
        SELECT TOP 1 [Id], [UseDemoWaitMode]
        FROM [" + AppSchemaName + @"].[MonitorInstance]
        ORDER BY [Id] DESC
    ) AS target;
END;";

        // Exceptions
        public const string CreateExceptionLogProcedureName = $"[{AppSchemaName}].[sp_InsertExceptionLog]";
        public const string CreateExceptionLogProcedure = @"
CREATE OR ALTER PROCEDURE " + CreateExceptionLogProcedureName + @"
    @TimeStamp DATETIME2,
    @UserName NVARCHAR(75),
    @Type NVARCHAR(260),
    @Namespace NVARCHAR(260),
    @Class NVARCHAR(260),
    @Method NVARCHAR(260),
    @LineNumber NVARCHAR(50),
    @Message NVARCHAR(4000),
    @AttemptedMethod NVARCHAR(512),
    @AttemptedMethodReturnType NVARCHAR(512),
    @AttemptedMethodSignature NVARCHAR(512),
    @StackTrace NVARCHAR(MAX),
    @ClassFullName NVARCHAR(512),
    @AssemblyFilePath NVARCHAR(260),
    @AssemblyVersion NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [" + AppSchemaName + @"].[ExceptionLog]
    (
        TimeStamp,
        UserName,
        Type,
        Namespace,
        Class,
        Method,
        LineNumber,
        Message,
        AttemptedMethod,
        AttemptedMethodReturnType,
        AttemptedMethodSignature,
        StackTrace,
        ClassFullName,
        AssemblyFilePath,
        AssemblyVersion
    )
    VALUES
    (
        @TimeStamp,
        @UserName,
        @Type,
        @Namespace,
        @Class,
        @Method,
        @LineNumber,
        @Message,
        @AttemptedMethod,
        @AttemptedMethodReturnType,
        @AttemptedMethodSignature,
        @StackTrace,
        @ClassFullName,
        @AssemblyFilePath,
        @AssemblyVersion
    );
END;
";
        #endregion

        #region Retrieval
        public const string SelectFromUserTable = @"SELECT * FROM [{0}].[{1}] WHERE Timestamp >= '{2}' ORDER BY Timestamp ASC";
        public const string SelectMaxTimestampFromUserTable = @"SELECT MAX(Timestamp) AS [Timestamp] FROM [{0}].[{1}] WITH(NOLOCK) WHERE Timestamp >= '{2}'";

        public const string DeadlockCounterQuery = @"SELECT CAST(cntr_value AS BIGINT) AS DeadlockCount FROM sys.dm_os_performance_counters WHERE object_name LIKE N'%:Locks%' AND counter_name = N'Number of Deadlocks/sec' AND instance_name = N'_Total';";

        #endregion

        #region Update
        public const string InsertUpdateMonitorInstanceQuery = @"
                UPDATE [" + AppSchemaName + @"].[MonitorInstance] WITH (UPDLOCK, HOLDLOCK)
                SET [TimestampLastActive] = '{4}'
                WHERE [ApiBaseUrl] = '{2}';

                IF @@ROWCOUNT = 0
                BEGIN
                    INSERT INTO [" + AppSchemaName + @"].[MonitorInstance] 
                        ([UserName], [MachineName], [ApiBaseUrl], [TimestampLastRegistered], [TimestampLastActive], [UseDemoWaitMode])
                    VALUES 
                        ('{0}', '{1}', '{2}', '{3}', '{4}', {5});
                END;";
        #endregion

        #region Purge
        public const string PurgeDataQuery = @"
                        DELETE FROM [{0}].WaitStatRow WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE()); 
                        DELETE FROM [{0}].WaitTypeRate WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].WaitRateSample WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE()); 
                        DELETE FROM [{0}].ActiveRequestRow WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].BlockingRow WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].TopExpensiveQueryRow WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].PerformanceMetricRow WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].DeadlockEvent WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
                        DELETE FROM [{0}].DeadlockParticipant WHERE Timestamp < DATEADD(hour, -{1}, GETUTCDATE());
";
        #endregion

        #region Diagnostic Procedures
        public const string CreateTableRowCountsProcedureName = $"[{AppSchemaName}].[sp_ViewTableRowCounts]";
        public static string CreateTableRowCountsProcedure = @"

CREATE OR ALTER PROCEDURE " + CreateTableRowCountsProcedureName + @"
AS
BEGIN

    -- DEV
    DROP TABLE IF EXISTS #temp{0}Stats;

    CREATE TABLE #temp{0}Stats (
        TableName VARCHAR(50),
        RowCnt INT
    );

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'ExceptionLog', COUNT(*) FROM [" + AppSchemaName + @"].[MonitorInstance] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'ExceptionLog', COUNT(*) FROM [" + AppSchemaName + @"].[ExceptionLog] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'VisitorLog', COUNT(*) FROM [" + AppSchemaName + @"].[VisitorLog] WITH(NOLOCK);

    -- Separate, isolated insert statements to avoid optimization and resource contention
    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'ActiveRequestRow', COUNT(*) FROM [{0}].[ActiveRequestRow] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'BlockingRow', COUNT(*) FROM [{0}].[BlockingRow] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'DeadlockEvent', COUNT(*) FROM [{0}].[DeadlockEvent] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'DeadlockParticipant', COUNT(*) FROM [{0}].[DeadlockParticipant] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'PerformanceMetricRow', COUNT(*) FROM [{0}].[PerformanceMetricRow] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'TopExpensiveQueryRow', COUNT(*) FROM [{0}].[TopExpensiveQueryRow] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'WaitRateSample', COUNT(*) FROM [{0}].[WaitRateSample] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'WaitStatRow', COUNT(*) FROM [{0}].[WaitStatRow] WITH(NOLOCK);

    INSERT INTO #temp{0}Stats (TableName, RowCnt)
    SELECT 'WaitTypeRate', COUNT(*) FROM [{0}].[WaitTypeRate] WITH(NOLOCK);

    -- PROD
    DROP TABLE IF EXISTS #temp{1}Stats;

    CREATE TABLE #temp{1}Stats (
        TableName VARCHAR(50),
        RowCnt INT
    );

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'ExceptionLog', COUNT(*) FROM [{1}].[MonitorInstance] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'ExceptionLog', COUNT(*) FROM [{1}].[ExceptionLog] WITH(NOLOCK);

    -- Separate, isolated insert statements to avoid optimization and resource contention
    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'ActiveRequestRow', COUNT(*) FROM [{1}].[ActiveRequestRow] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'BlockingRow', COUNT(*) FROM [{1}].[BlockingRow] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'DeadlockEvent', COUNT(*) FROM [{1}].[DeadlockEvent] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'DeadlockParticipant', COUNT(*) FROM [{1}].[DeadlockParticipant] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'PerformanceMetricRow', COUNT(*) FROM [{1}].[PerformanceMetricRow] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'TopExpensiveQueryRow', COUNT(*) FROM [{1}].[TopExpensiveQueryRow] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'WaitRateSample', COUNT(*) FROM [{1}].[WaitRateSample] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'WaitStatRow', COUNT(*) FROM [{1}].[WaitStatRow] WITH(NOLOCK);

    INSERT INTO #temp{1}Stats (TableName, RowCnt)
    SELECT 'WaitTypeRate', COUNT(*) FROM [{1}].[WaitTypeRate] WITH(NOLOCK);

    -- Output results sequentially ordered
    SELECT 
        TableName, 
        RowCnt 
    FROM #temp{0}Stats 
    UNION 
    SELECT 
        TableName, 
        RowCnt 
    FROM #temp{1}Stats 
    ORDER BY 
        TableName;
END";
        #endregion
    }
}