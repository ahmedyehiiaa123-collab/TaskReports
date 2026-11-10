using TaskReports.Api.Common;
using TaskReports.Api.DTOs.Requests;
using TaskReports.Api.DTOs.Responses;

namespace TaskReports.Api.Services;

public interface IReportsService
{
    Task<Result<PagedResult<CreatorReportItem>>> GetCreatorsAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<Result<PagedResult<AssigneeReportItem>>> GetAssigneesAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<Result<PagedResult<TeamReportItem>>> GetTeamReportAsync(TeamReportRequest request, CancellationToken cancellationToken);
}
