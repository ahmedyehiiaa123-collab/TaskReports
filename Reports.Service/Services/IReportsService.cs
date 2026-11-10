using Reports.Service.Classes.Common;
using Reports.Service.Requests;
using Reports.Service.Classes.Responses;

namespace Reports.Service.Services;

public interface IReportsService
{
    Task<Result<PagedResult<CreatorReportItem>>> GetCreatorsAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<Result<PagedResult<AssigneeReportItem>>> GetAssigneesAsync(ReportFilterRequest request, CancellationToken cancellationToken);
    Task<Result<PagedResult<TeamReportItem>>> GetTeamReportAsync(TeamReportRequest request, CancellationToken cancellationToken);
}
