# Task Reports local database clone

Self-contained SQL Server LocalDB clone of the objects used by the four Task
Reports APIs. Developers can run and modify the report procedures without any
access to the production database.

## What the script creates

| Object | Type | Notes |
|---|---|---|
| `dbo.Departments` | table | minimal columns |
| `dbo.JobTitles` | table | minimal columns |
| `dbo.Profiles` | table | minimal columns |
| `dbo.TaskGroups` | table | minimal columns |
| `dbo.Tasks` | table | minimal columns |
| `dbo.TimeSheets` | table | minimal columns |
| `dbo.Subscription_ProfileMasterData` | view | same shape as production |
| `dbo.Tasks_Reports_Creator_V2` | procedure | cloned |
| `dbo.Tasks_Reports_Assignees_V2` | procedure | cloned |
| `dbo.Tasks_Reports_WorkingHoursTotals_V2` | procedure | cloned, alias fixed |
| `dbo.Tasks_Reports_WorkingHoursDetails_V2` | procedure | cloned, alias fixed |

The legacy views (`Tasks_Reports_CreatorGrand_View`,
`Tasks_Reports_TaksAssigness_View`, `Tasks_Report_MasterTaskView`) and the V1
procedures are **not** included because the V2 procedures do not use them.

## Prerequisites

- SQL Server LocalDB 2019 or 2022 (`SqlLocalDB.msi`).
- SSMS, Azure Data Studio, or `sqlcmd`.

Verify LocalDB is installed and running:

```powershell
sqllocaldb info
sqllocaldb start MSSQLLocalDB
```

If the automatic `MSSQLLocalDB` instance fails to start (`Cannot create an
automatic instance`), create and use a named LocalDB instance instead:

```powershell
sqllocaldb create ReportsDev
sqllocaldb start ReportsDev
```

## Run

From the repository root:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "docs\TaskMGMT\local-db\ReportsLocalClone.sql"
```

If you created the named instance instead, use `-S "(localdb)\ReportsDev"`.
Or open `ReportsLocalClone.sql` in SSMS and execute it.

The script:

1. Creates `TaskedInReportsLocal` if it does not exist.
2. Drops and recreates only the objects listed above.
3. Seeds the larger dataset for `SpaceId = 2143`.
4. Prints row counts and runs four smoke-test `EXEC` statements.

Running it again resets the database to the same state.

## Connection string

```
Server=(localdb)\MSSQLLocalDB;Database=TaskedInReportsLocal;Trusted_Connection=True;TrustServerCertificate=True;
```

For the named instance, replace `MSSQLLocalDB` with `ReportsDev`.

Use this in a small test harness, a console app, or a temporary
`appsettings.Development.json` if you want to call the report procedures from
the API's repository layer.

## Seed inventory

All seeded rows are in `SpaceId = 2143` and use reserved ID ranges.

| Table | Rows | ID range |
|---|---|---|
| `Departments` | 4 | 9001001 - 9001004 |
| `JobTitles` | 6 | 9002001 - 9002006 |
| `Profiles` | 50 | 9003001 - 9003050 |
| `TaskGroups` | 120 | 9004001 - 9004120 |
| `Tasks` | 300 | 9005001 - 9005300 |
| `TimeSheets` | 200 | 9006001 - 9006200 |

Seeded characteristics:

- Profiles 9003001-9003004 are department managers; profiles 9003005-9003050
  report to them.
- Task groups are created by profiles 9003001-9003010 (12 groups each); the
  remaining profiles create no task groups.
- 40% of task groups are repeated, every 12th is a signature group
  (`TaskGroupType = 8`), and every 17th group is soft-deleted.
- Tasks are assigned to profiles 9003001-9003045. Some are deleted, some are
  in states 1/2/3, some are completed late, and some are still open past their
  end date.
- `EstimatedTime` and `ActualTime` are minutes. Some rows have `NULL` or `0`
  actual time; `Rate` is 1-5 or `NULL`.
- Time sheets exist for profiles 9003001-9003040. Profiles 9003041-9003045
  have tasks but no time sheets, so `WorkingHours = 0` is exercised.

## Test matrix

| Report | Procedure | Suggested parameters |
|---|---|---|
| Creators | `Tasks_Reports_Creator_V2` | `@SpaceID=2143`, paging, `@Search=N'Seed User 0'`, `@DepartmentID=9001001`, `@ManagerID=9003001`, `@StartDate='2025-01-01'`, `@EndDate='2026-12-31'` |
| Assignees | `Tasks_Reports_Assignees_V2` | `@SpaceID=2143`, paging, `@Search=N'Seed User 1'`, `@DepartmentID=9001002`, `@ManagerID=9003002` |
| Working hours totals | `Tasks_Reports_WorkingHoursTotals_V2` | `@SpaceID=2143`, paging, `@JobID=9002003`, `@DepartmentID=9001004`, `@ManagerID=9003003`, `@Search=N'Seed User 4'` |
| Working hours details | `Tasks_Reports_WorkingHoursDetails_V2` | `@ProfileID=9003001` (or 9003041 for zero time sheets), `@StartDate`, `@EndDate`, paging |

Representative calls:

```sql
EXEC dbo.Tasks_Reports_Creator_V2
    @SpaceID = 2143, @PageNumber = 1, @PageSize = 10;

EXEC dbo.Tasks_Reports_Assignees_V2
    @SpaceID = 2143, @DepartmentID = 9001001, @PageNumber = 1, @PageSize = 10;

EXEC dbo.Tasks_Reports_WorkingHoursTotals_V2
    @SpaceID = 2143, @Search = N'Seed User', @PageNumber = 1, @PageSize = 10;

EXEC dbo.Tasks_Reports_WorkingHoursDetails_V2
    @ProfileID = 9003001, @PageNumber = 1, @PageSize = 10;
```
