using Reports.Service.Requests;
using Reports.Service.Classes.Responses;

namespace Reports.Service.Persistence.Repositories;

public interface IReportsRepository
{
    Task<PagedResult<CreatorReportItem>> GetCreatorsAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<PagedResult<AssigneeReportItem>> GetAssigneesAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<PagedResult<TeamReportItem>> GetTeamReportAsync(TeamReportRequest request, CancellationToken cancellationToken);
}
