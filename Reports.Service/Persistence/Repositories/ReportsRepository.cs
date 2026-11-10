using System.Data;
using Microsoft.Data.SqlClient;
using Reports.Service.Requests;
using Reports.Service.Classes.Responses;

namespace Reports.Service.Persistence.Repositories;

public class ReportsRepository : IReportsRepository
{
    private readonly string _connectionString;

    public ReportsRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Reports")
            ?? throw new InvalidOperationException("Reports connection string is missing.");
    }

    public async Task<PagedResult<CreatorReportItem>> GetCreatorsAsync(
        ReportFilterRequest request, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateCommand("dbo.Tasks_Reports_Creator_V2", connection, request);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new PagedResult<CreatorReportItem>
        {
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = request.PageNumber == 1 ? 0 : null
        };

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Items.Add(new CreatorReportItem
            {
                ProfileId = reader.GetInt32(reader.GetOrdinal("ProfileID")),
                UserDisplayName = reader.GetString(reader.GetOrdinal("UserDisplayName")),
                JobTitle = ReadNullableString(reader, "JobTitle"),
                DepartmentName = ReadNullableString(reader, "DepartmentName"),
                DepartmentNameAr = ReadNullableString(reader, "DepartmentNameAr"),
                ImageUrl = ReadNullableString(reader, "ImageUrl"),
                SpaceId = ReadNullableInt(reader, "SpaceId"),
                DepartmentId = ReadNullableInt(reader, "DepartmentId"),
                TotalTasks = reader.GetInt32(reader.GetOrdinal("TotalTasks")),
                TotalRepeatedTasks = reader.GetInt32(reader.GetOrdinal("TotalRepeatedTasks")),
                NonRepeatedTasks = reader.GetInt32(reader.GetOrdinal("NonRepeatedTasks")),
                RepeatedPercentage = ReadNullableDecimal(reader, "RepeatedPercentage")
            });
            result.TotalCount = reader.GetInt32(reader.GetOrdinal("TotalCount"));
        }

        return result;
    }

    public async Task<PagedResult<AssigneeReportItem>> GetAssigneesAsync(
        ReportFilterRequest request, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateCommand("dbo.Tasks_Reports_Assignees_V2", connection, request);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new PagedResult<AssigneeReportItem>
        {
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = request.PageNumber == 1 ? 0 : null
        };

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Items.Add(new AssigneeReportItem
            {
                ProfileId = reader.GetInt32(reader.GetOrdinal("ProfileID")),
                UserDisplayName = reader.GetString(reader.GetOrdinal("UserDisplayName")),
                JobTitle = ReadNullableString(reader, "JobTitle"),
                DepartmentName = ReadNullableString(reader, "DepartmentName"),
                DepartmentNameAr = ReadNullableString(reader, "DepartmentNameAr"),
                ImageUrl = ReadNullableString(reader, "ImageUrl"),
                SpaceId = ReadNullableInt(reader, "SpaceId"),
                DepartmentId = ReadNullableInt(reader, "DepartmentId"),
                TotalTasks = reader.GetInt32(reader.GetOrdinal("TotalTasks")),
                TotalOverDueTasks = reader.GetInt32(reader.GetOrdinal("TotalOverDueTasks")),
                CompletedTasks = reader.GetInt32(reader.GetOrdinal("CompletedTasks"))
            });
            result.TotalCount = reader.GetInt32(reader.GetOrdinal("TotalCount"));
        }

        return result;
    }

    public async Task<PagedResult<TeamReportItem>> GetTeamReportAsync(
        TeamReportRequest request, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateCommand("dbo.Tasks_Reports_WorkingHoursTotals_V2", connection, request);
        command.Parameters.Add("@JobID", SqlDbType.BigInt).Value = request.JobId;

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var result = new PagedResult<TeamReportItem>
        {
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = request.PageNumber == 1 ? 0 : null
        };

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Items.Add(new TeamReportItem
            {
                ProfileId = reader.GetInt32(reader.GetOrdinal("ProfileID")),
                DisplayName = reader.GetString(reader.GetOrdinal("DisplayName")),
                DepartmentId = ReadNullableInt(reader, "DepartmentId"),
                DepartmentName = ReadNullableString(reader, "DepartmentName"),
                DepartmentNameAr = ReadNullableString(reader, "DepartmentNameAr"),
                ImageUrl = ReadNullableString(reader, "ImageUrl"),
                TotalTasks = reader.GetInt32(reader.GetOrdinal("TotalTasks")),
                ExpectedLoad = reader.GetDecimal(reader.GetOrdinal("ExpectedLoad")),
                ActualLoad = reader.GetDecimal(reader.GetOrdinal("ActualLoad")),
                AverageRate = reader.GetDecimal(reader.GetOrdinal("AverageRate")),
                PerformanceRate = reader.GetDecimal(reader.GetOrdinal("PerformanceRate")),
                WorkingHours = reader.GetDecimal(reader.GetOrdinal("WorkingHours"))
            });
            result.TotalCount = reader.GetInt32(reader.GetOrdinal("TotalCount"));
        }

        return result;
    }

    private static SqlCommand CreateCommand(string procedure, SqlConnection connection, ReportFilterRequest request)
    {
        var command = new SqlCommand(procedure, connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add("@SpaceID", SqlDbType.BigInt).Value = request.SpaceId;
        command.Parameters.Add("@DepartmentID", SqlDbType.BigInt).Value = request.DepartmentId;
        command.Parameters.Add("@ManagerID", SqlDbType.BigInt).Value = request.ManagerId;
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 250).Value = (object?)request.Search ?? DBNull.Value;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = (object?)request.StartDate?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)request.EndDate?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value;
        command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = request.PageNumber;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = request.PageSize;

        return command;
    }

    private static string? ReadNullableString(SqlDataReader reader, string column)
    {
        int index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? null : reader.GetString(index);
    }

    private static int? ReadNullableInt(SqlDataReader reader, string column)
    {
        int index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? null : reader.GetInt32(index);
    }

    private static decimal? ReadNullableDecimal(SqlDataReader reader, string column)
    {
        int index = reader.GetOrdinal(column);
        return reader.IsDBNull(index) ? null : reader.GetDecimal(index);
    }
}
