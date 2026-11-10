using TaskReports.Api.DTOs.Requests;
using TaskReports.Api.DTOs.Responses;

namespace TaskReports.Api.Repositories;

public interface IReportsRepository
{
    Task<PagedResult<CreatorReportItem>> GetCreatorsAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<PagedResult<AssigneeReportItem>> GetAssigneesAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<PagedResult<TeamReportItem>> GetTeamReportAsync(TeamReportRequest request, CancellationToken cancellationToken);
}
