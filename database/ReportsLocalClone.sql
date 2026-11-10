SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF DB_ID(N'TaskedInReportsLocal') IS NULL
BEGIN
    CREATE DATABASE TaskedInReportsLocal;
END
GO

USE TaskedInReportsLocal;
GO

DROP PROCEDURE IF EXISTS dbo.Tasks_Reports_Creator_V2;
GO
DROP PROCEDURE IF EXISTS dbo.Tasks_Reports_Assignees_V2;
GO
DROP PROCEDURE IF EXISTS dbo.Tasks_Reports_WorkingHoursTotals_V2;
GO
DROP PROCEDURE IF EXISTS dbo.Tasks_Reports_WorkingHoursDetails_V2;
GO
DROP VIEW IF EXISTS dbo.Subscription_ProfileMasterData;
GO
DROP TABLE IF EXISTS dbo.TimeSheets;
GO
DROP TABLE IF EXISTS dbo.Tasks;
GO
DROP TABLE IF EXISTS dbo.TaskGroups;
GO
DROP TABLE IF EXISTS dbo.Profiles;
GO
DROP TABLE IF EXISTS dbo.JobTitles;
GO
DROP TABLE IF EXISTS dbo.Departments;
GO

CREATE TABLE dbo.Departments
(
    Id      INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Departments PRIMARY KEY,
    Name    NVARCHAR(MAX) NULL,
    NameAr  NVARCHAR(MAX) NULL
);
GO

CREATE TABLE dbo.JobTitles
(
    Id      INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_JobTitles PRIMARY KEY,
    NameAr  NVARCHAR(MAX) NULL,
    NameEn  NVARCHAR(MAX) NULL
);
GO

CREATE TABLE dbo.Profiles
(
    Id            INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Profiles PRIMARY KEY,
    Name          NVARCHAR(MAX) NOT NULL,
    PhoneNumber   NVARCHAR(MAX) NULL,
    Email         NVARCHAR(MAX) NULL,
    ImageUrl      NVARCHAR(MAX) NULL,
    ManagerId     INT NULL,
    SpaceId       INT NULL,
    DepartmentId  INT NULL,
    JobTitle      NVARCHAR(MAX) NULL,
    JobId         INT NULL
);
GO

CREATE TABLE dbo.TaskGroups
(
    Id                  INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_TaskGroups PRIMARY KEY,
    Title               NVARCHAR(MAX) NOT NULL,
    StartDate           DATETIME2 NOT NULL,
    EndDate             DATETIME2 NOT NULL,
    IsRepeated          BIT NULL,
    TaskGroupType       INT NULL,
    TaskGroupCreatorId  INT NOT NULL,
    IsDeleted           BIT NULL
);
GO

CREATE TABLE dbo.Tasks
(
    Id                 INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Tasks PRIMARY KEY,
    AssigneeId         INT NULL,
    TaskGroupId        INT NOT NULL,
    TaskStateId        INT NOT NULL,
    TaskStateDate      DATETIME2 NOT NULL,
    IsDeleted          BIT NULL,
    EstimatedTime      FLOAT NULL,
    ActualTime         FLOAT NULL,
    Rate               REAL NULL
);
GO

CREATE TABLE dbo.TimeSheets
(
    Id         INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_TimeSheets PRIMARY KEY,
    UserId     INT NOT NULL,
    Hours      INT NOT NULL,
    Minutes    INT NOT NULL,
    IsDeleted  BIT NULL
);
GO

CREATE VIEW dbo.Subscription_ProfileMasterData
AS
SELECT
    p.Id,
    p.Name AS DisplayName,
    p.ImageUrl,
    p.PhoneNumber,
    p.Email,
    p.ManagerId,
    p.SpaceId,
    p.DepartmentId,
    d.Name AS DepartmentName,
    d.NameAr AS DepartmentNameAr,
    p.JobTitle,
    p.JobId,
    j.NameAr AS JobAR,
    j.NameEn AS JobEN
FROM dbo.Profiles p
LEFT JOIN dbo.JobTitles j ON p.JobId = j.Id
LEFT JOIN dbo.Departments d ON p.DepartmentId = d.Id;
GO

CREATE PROCEDURE dbo.Tasks_Reports_Creator_V2
    @SpaceID BIGINT,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL,
    @DepartmentID BIGINT = 0,
    @ManagerID BIGINT = 0,
    @Search NVARCHAR(250) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH TaskGroupStats AS (
        SELECT
            tg.TaskGroupCreatorId,
            tg.Id AS TaskGroupId,
            IsRepeatedFlag = CASE WHEN ISNULL(tg.IsRepeated, 0) = 1 THEN 1 ELSE 0 END,
            NonRepeatedFlag = CASE WHEN ISNULL(tg.IsRepeated, 0) = 0 THEN 1 ELSE 0 END
        FROM dbo.TaskGroups tg
        WHERE ISNULL(tg.IsDeleted, 0) = 0
          AND (@StartDate IS NULL OR CONVERT(DATE, tg.StartDate) >= @StartDate)
          AND (@EndDate IS NULL OR CONVERT(DATE, tg.StartDate) <= @EndDate)
    ),
    AggregatedCreators AS (
        SELECT
            p.Id AS ProfileID,
            p.DisplayName AS UserDisplayName,
            p.JobTitle,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            p.SpaceId,
            p.DepartmentId,
            COUNT(s.TaskGroupId) AS TotalTasks,
            SUM(s.IsRepeatedFlag) AS TotalRepeatedTasks,
            SUM(s.NonRepeatedFlag) AS NonRepeatedTasks,
            CAST(SUM(s.IsRepeatedFlag) * 100.0 / NULLIF(COUNT(s.TaskGroupId), 0) AS DECIMAL(5, 2)) AS RepeatedPercentage
        FROM dbo.Subscription_ProfileMasterData p
        INNER JOIN TaskGroupStats s
            ON p.Id = s.TaskGroupCreatorId
        WHERE p.SpaceId = @SpaceID
          AND (@DepartmentID = 0 OR p.DepartmentId = @DepartmentID)
          AND (@ManagerID = 0 OR p.ManagerId = @ManagerID)
          AND (@Search IS NULL OR p.DisplayName LIKE '%' + @Search + '%')
        GROUP BY
            p.Id,
            p.DisplayName,
            p.JobTitle,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            p.SpaceId,
            p.DepartmentId
        HAVING COUNT(s.TaskGroupId) > 0
    )
    SELECT
        ProfileID,
        UserDisplayName,
        JobTitle,
        DepartmentName,
        DepartmentNameAr,
        ImageUrl,
        SpaceId,
        DepartmentId,
        TotalTasks,
        TotalRepeatedTasks,
        NonRepeatedTasks,
        RepeatedPercentage,
        TotalCount = COUNT(1) OVER()
    FROM AggregatedCreators
    ORDER BY TotalTasks DESC, UserDisplayName ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE PROCEDURE dbo.Tasks_Reports_Assignees_V2
    @SpaceID BIGINT,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL,
    @DepartmentID BIGINT = 0,
    @ManagerID BIGINT = 0,
    @Search NVARCHAR(250) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH TaskStats AS (
        SELECT
            t.AssigneeId,
            t.Id AS TaskId,
            IsSignature = CASE WHEN tg.TaskGroupType = 8 THEN 1 ELSE 0 END,
            IsCompletedFlag = CASE
                WHEN (tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8) AND t.TaskStateId = 2 THEN 1
                ELSE 0
            END,
            IsOverdueFlag = CASE
                WHEN (tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8) AND t.TaskStateId = 2 AND t.TaskStateDate > tg.EndDate THEN 1
                WHEN (tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8) AND t.TaskStateId <> 2 AND GETDATE() > tg.EndDate THEN 1
                ELSE 0
            END
        FROM dbo.Tasks t
        INNER JOIN dbo.TaskGroups tg
            ON t.TaskGroupId = tg.Id
            AND ISNULL(tg.IsDeleted, 0) = 0
            AND (@StartDate IS NULL OR CONVERT(DATE, tg.StartDate) >= @StartDate)
            AND (@EndDate IS NULL OR CONVERT(DATE, tg.StartDate) <= @EndDate)
        WHERE ISNULL(t.IsDeleted, 0) = 0
          AND (t.TaskStateId IN (1, 2, 3))
    ),
    AggregatedAssignees AS (
        SELECT
            p.Id AS ProfileID,
            p.DisplayName AS UserDisplayName,
            p.JobTitle,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            p.SpaceId,
            p.DepartmentId,
            COUNT(s.TaskId) AS TotalTasks,
            SUM(s.IsOverdueFlag) AS TotalOverDueTasks,
            SUM(s.IsCompletedFlag) AS CompletedTasks
        FROM dbo.Subscription_ProfileMasterData p
        INNER JOIN TaskStats s
            ON p.Id = s.AssigneeId
        WHERE p.SpaceId = @SpaceID
          AND (@DepartmentID = 0 OR p.DepartmentId = @DepartmentID)
          AND (@ManagerID = 0 OR p.ManagerId = @ManagerID)
          AND (@Search IS NULL OR p.DisplayName LIKE '%' + @Search + '%')
        GROUP BY
            p.Id,
            p.DisplayName,
            p.JobTitle,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            p.SpaceId,
            p.DepartmentId
        HAVING COUNT(s.TaskId) > 0
    )
    SELECT
        ProfileID,
        UserDisplayName,
        JobTitle,
        DepartmentName,
        DepartmentNameAr,
        ImageUrl,
        SpaceId,
        DepartmentId,
        TotalTasks,
        TotalOverDueTasks,
        CompletedTasks,
        TotalCount = COUNT(1) OVER()
    FROM AggregatedAssignees
    ORDER BY TotalTasks DESC, UserDisplayName ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE PROCEDURE dbo.Tasks_Reports_WorkingHoursTotals_V2
    @SpaceID BIGINT,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL,
    @DepartmentID BIGINT = 0,
    @JobID BIGINT = 0,
    @ManagerID BIGINT = 0,
    @Search NVARCHAR(250) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH TaskLoadStats AS (
        SELECT
            t.AssigneeId,
            EstMinutes = CASE WHEN tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8 THEN CAST(ISNULL(t.EstimatedTime, 0) AS BIGINT) ELSE 0 END,
            ActMinutes = CASE WHEN tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8 THEN CAST(ISNULL(t.ActualTime, 0) AS BIGINT) ELSE 0 END,
            RateValue = CASE WHEN (tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8) AND t.Rate IS NOT NULL AND t.Rate > 0 THEN CAST(t.Rate AS DECIMAL(5, 2)) END
        FROM dbo.Tasks t
        INNER JOIN dbo.TaskGroups tg
            ON t.TaskGroupId = tg.Id
            AND ISNULL(tg.IsDeleted, 0) = 0
            AND (@StartDate IS NULL OR CONVERT(DATE, tg.StartDate) >= @StartDate)
            AND (@EndDate IS NULL OR CONVERT(DATE, tg.EndDate) <= @EndDate)
        WHERE ISNULL(t.IsDeleted, 0) = 0
    ),
    ProfileTimeSheetStats AS (
        SELECT
            ts.UserId,
            TotalTimeSheetMinutes = SUM(CAST(ISNULL(ts.Hours, 0) AS BIGINT) * 60 + CAST(ISNULL(ts.Minutes, 0) AS BIGINT))
        FROM dbo.TimeSheets ts
        WHERE ISNULL(ts.IsDeleted, 0) = 0
        GROUP BY ts.UserId
    ),
    AggregatedHours AS (
        SELECT
            p.Id AS ProfileID,
            p.DisplayName,
            p.DepartmentId,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            COUNT(s.AssigneeId) AS TotalTasks,
            SUM(s.EstMinutes) AS TotalEstMinutes,
            SUM(s.ActMinutes) AS TotalActMinutes,
            CAST(AVG(s.RateValue) AS DECIMAL(4, 2)) AS AverageRate,
            CAST(
                CASE
                    WHEN SUM(s.ActMinutes) > 0 THEN (SUM(CAST(s.EstMinutes AS FLOAT)) * 100.0) / SUM(CAST(s.ActMinutes AS FLOAT))
                    WHEN SUM(s.EstMinutes) > 0 AND SUM(s.ActMinutes) = 0 THEN 100.0
                    ELSE 0.0
                END AS DECIMAL(12, 2)
            ) AS PerformanceRate,
            CAST(ISNULL(ts.TotalTimeSheetMinutes, 0) / 60.0 AS DECIMAL(10, 2)) AS WorkingHours
        FROM dbo.Subscription_ProfileMasterData p
        INNER JOIN TaskLoadStats s
            ON p.Id = s.AssigneeId
        LEFT JOIN ProfileTimeSheetStats ts
            ON p.Id = ts.UserId
        WHERE p.SpaceId = @SpaceID
          AND (@DepartmentID = 0 OR p.DepartmentId = @DepartmentID)
          AND (@JobID = 0 OR p.JobId = @JobID)
          AND (@ManagerID = 0 OR p.ManagerId = @ManagerID)
          AND (@Search IS NULL OR p.DisplayName LIKE '%' + @Search + '%')
        GROUP BY
            p.Id,
            p.DisplayName,
            p.DepartmentId,
            p.DepartmentName,
            p.DepartmentNameAr,
            p.ImageUrl,
            ts.TotalTimeSheetMinutes
    )
    SELECT
        ProfileID,
        DisplayName,
        DepartmentId,
        DepartmentName,
        DepartmentNameAr,
        ImageUrl,
        TotalTasks,
        CAST(TotalEstMinutes / 60.0 AS DECIMAL(10, 2)) AS ExpectedLoad,
        CAST(TotalActMinutes / 60.0 AS DECIMAL(10, 2)) AS ActualLoad,
        ISNULL(AverageRate, 0.00) AS AverageRate,
        ISNULL(PerformanceRate, 0.00) AS PerformanceRate,
        ISNULL(WorkingHours, 0.00) AS WorkingHours,
        TotalCount = COUNT(1) OVER()
    FROM AggregatedHours
    ORDER BY TotalEstMinutes DESC, DisplayName ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE PROCEDURE dbo.Tasks_Reports_WorkingHoursDetails_V2
    @ProfileID BIGINT,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH TaskDetails AS (
        SELECT
            t.Id AS TaskId,
            tg.Id AS TaskGroupId,
            tg.Title,
            t.TaskStateId,
            tg.StartDate,
            tg.EndDate,
            EstMinutes = CAST(ISNULL(t.EstimatedTime, 0) AS BIGINT),
            ActMinutes = CAST(ISNULL(t.ActualTime, 0) AS BIGINT)
        FROM dbo.Tasks t
        INNER JOIN dbo.TaskGroups tg
            ON t.TaskGroupId = tg.Id
            AND ISNULL(tg.IsDeleted, 0) = 0
            AND (tg.TaskGroupType IS NULL OR tg.TaskGroupType <> 8)
            AND (@StartDate IS NULL OR CONVERT(DATE, tg.StartDate) >= @StartDate)
            AND (@EndDate IS NULL OR CONVERT(DATE, tg.EndDate) <= @EndDate)
        WHERE t.AssigneeId = @ProfileID
          AND ISNULL(t.IsDeleted, 0) = 0
    )
    SELECT
        TaskId,
        TaskGroupId,
        Title,
        TaskStateId,
        StartDate,
        EndDate,
        CAST(EstMinutes / 60.0 AS DECIMAL(10, 2)) AS ExpectedLoad,
        CAST(ActMinutes / 60.0 AS DECIMAL(10, 2)) AS ActualLoad,
        TotalCount = COUNT(1) OVER()
    FROM TaskDetails
    ORDER BY StartDate DESC, TaskId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @SpaceId INT = 2143;

BEGIN TRY
    BEGIN TRANSACTION;

    SET IDENTITY_INSERT dbo.Departments ON;
    INSERT dbo.Departments (Id, Name, NameAr) VALUES
        (9001001, N'Engineering',     N'الهندسة'),
        (9001002, N'Operations',      N'العمليات'),
        (9001003, N'Sales',           N'المبيعات'),
        (9001004, N'Human Resources', N'الموارد البشرية');
    SET IDENTITY_INSERT dbo.Departments OFF;

    SET IDENTITY_INSERT dbo.JobTitles ON;
    INSERT dbo.JobTitles (Id, NameAr, NameEn) VALUES
        (9002001, N'مدير',               N'Manager'),
        (9002002, N'قائد فريق',          N'Team Lead'),
        (9002003, N'مطور',               N'Developer'),
        (9002004, N'مهندس ضمان الجودة',  N'QA Engineer'),
        (9002005, N'مصمم',               N'Designer'),
        (9002006, N'محلل',               N'Analyst');
    SET IDENTITY_INSERT dbo.JobTitles OFF;

    SET IDENTITY_INSERT dbo.Profiles ON;
    ;WITH N AS (
        SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects
    )
    INSERT dbo.Profiles (Id, Name, PhoneNumber, Email, ImageUrl, ManagerId, SpaceId, DepartmentId, JobTitle, JobId)
    SELECT
        9003000 + n,
        CONCAT('Seed User ', RIGHT('00' + CAST(n AS VARCHAR(2)), 2)),
        CONCAT('+2010', RIGHT('000000' + CAST(n AS VARCHAR(6)), 6)),
        CONCAT('seed.user', RIGHT('00' + CAST(n AS VARCHAR(2)), 2), '@example.com'),
        CONCAT('https://i.pravatar.cc/150?img=', ((n - 1) % 70) + 1),
        CASE WHEN n <= 4 THEN NULL ELSE 9003001 + ((n - 1) % 4) END,
        @SpaceId,
        9001001 + ((n - 1) % 4),
        NULL,
        9002001 + ((n - 1) % 6)
    FROM N;
    SET IDENTITY_INSERT dbo.Profiles OFF;

    UPDATE p
    SET p.JobTitle = j.NameEn
    FROM dbo.Profiles p
    JOIN dbo.JobTitles j ON j.Id = p.JobId
    WHERE p.Id BETWEEN 9003001 AND 9003050;

    SET IDENTITY_INSERT dbo.TaskGroups ON;
    ;WITH N AS (
        SELECT TOP (120) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects
    )
    INSERT dbo.TaskGroups (Id, Title, StartDate, EndDate, IsRepeated, TaskGroupType, TaskGroupCreatorId, IsDeleted)
    SELECT
        9004000 + n,
        CONCAT('Seed Task Group ', RIGHT('000' + CAST(n AS VARCHAR(3)), 3)),
        DATEADD(DAY, (n * 6) % 730, CAST('2025-01-01' AS DATETIME2(0))),
        DATEADD(DAY, (n * 6) % 730 + 7 + (n % 30), CAST('2025-01-01' AS DATETIME2(0))),
        CASE WHEN n % 5 IN (0, 1) THEN 1 ELSE 0 END,
        CASE WHEN n % 12 = 0 THEN 8 ELSE 1 END,
        9003001 + ((n - 1) / 12),
        CASE WHEN n % 17 = 0 THEN 1 ELSE 0 END
    FROM N;
    SET IDENTITY_INSERT dbo.TaskGroups OFF;

    SET IDENTITY_INSERT dbo.Tasks ON;
    ;WITH N AS (
        SELECT TOP (300) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects
    ),
    T AS (
        SELECT n, k = (n - 1) / 45 FROM N
    )
    INSERT dbo.Tasks (Id, AssigneeId, TaskGroupId, TaskStateId, TaskStateDate, IsDeleted, EstimatedTime, ActualTime, Rate)
    SELECT
        9005000 + n,
        9003001 + ((n - 1) % 45),
        tg.Id,
        CASE WHEN k % 3 = 0 THEN 2 WHEN k % 3 = 1 THEN 1 ELSE 3 END,
        CASE
            WHEN k % 3 = 0 THEN DATEADD(DAY, (k % 9) - 3, tg.EndDate)
            ELSE DATEADD(DAY, (k % 5), tg.StartDate)
        END,
        CASE WHEN n % 25 = 0 THEN 1 ELSE 0 END,
        CASE WHEN n % 7 = 0 THEN NULL ELSE 30 + (n % 8) * 15 END,
        CASE WHEN n % 11 = 0 THEN NULL WHEN n % 13 = 0 THEN 0 ELSE 20 + (n % 9) * 12 END,
        CASE WHEN n % 6 = 0 THEN NULL ELSE (n % 5) + 1 END
    FROM T
    JOIN dbo.TaskGroups tg ON tg.Id = 9004001 + ((n - 1) % 120);
    SET IDENTITY_INSERT dbo.Tasks OFF;

    SET IDENTITY_INSERT dbo.TimeSheets ON;
    ;WITH N AS (
        SELECT TOP (200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM sys.all_objects
    )
    INSERT dbo.TimeSheets (Id, UserId, Hours, Minutes, IsDeleted)
    SELECT
        9006000 + n,
        9003001 + ((n - 1) % 40),
        n % 9,
        (n * 7) % 60,
        CASE WHEN n % 20 = 0 THEN 1 ELSE 0 END
    FROM N;
    SET IDENTITY_INSERT dbo.TimeSheets OFF;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    SET IDENTITY_INSERT dbo.Departments OFF;
    SET IDENTITY_INSERT dbo.JobTitles OFF;
    SET IDENTITY_INSERT dbo.Profiles OFF;
    SET IDENTITY_INSERT dbo.TaskGroups OFF;
    SET IDENTITY_INSERT dbo.Tasks OFF;
    SET IDENTITY_INSERT dbo.TimeSheets OFF;

    THROW;
END CATCH
GO

SELECT 'Departments' AS ObjectName, COUNT(*) AS [Rows] FROM dbo.Departments
UNION ALL SELECT 'JobTitles',  COUNT(*) FROM dbo.JobTitles
UNION ALL SELECT 'Profiles',   COUNT(*) FROM dbo.Profiles
UNION ALL SELECT 'TaskGroups', COUNT(*) FROM dbo.TaskGroups
UNION ALL SELECT 'Tasks',      COUNT(*) FROM dbo.Tasks
UNION ALL SELECT 'TimeSheets', COUNT(*) FROM dbo.TimeSheets;
GO

PRINT 'Smoke test 1/4: creators report';
EXEC dbo.Tasks_Reports_Creator_V2
    @SpaceID = 2143,
    @PageNumber = 1,
    @PageSize = 10;

PRINT 'Smoke test 2/4: assignees report';
EXEC dbo.Tasks_Reports_Assignees_V2
    @SpaceID = 2143,
    @PageNumber = 1,
    @PageSize = 10;

PRINT 'Smoke test 3/4: working hours totals';
EXEC dbo.Tasks_Reports_WorkingHoursTotals_V2
    @SpaceID = 2143,
    @PageNumber = 1,
    @PageSize = 10;

PRINT 'Smoke test 4/4: working hours details for Seed User 01';
EXEC dbo.Tasks_Reports_WorkingHoursDetails_V2
    @ProfileID = 9003001,
    @PageNumber = 1,
    @PageSize = 10;
GO
