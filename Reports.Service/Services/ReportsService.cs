using Reports.Service.Classes.Common;
using Reports.Service.Requests;
using Reports.Service.Classes.Responses;
using Reports.Service.Persistence.Repositories;

namespace Reports.Service.Services;

public class ReportsService : IReportsService
{
    private readonly IReportsRepository _repository;

    public ReportsService(IReportsRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PagedResult<CreatorReportItem>>> GetCreatorsAsync(
        ReportFilterRequest request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetCreatorsAsync(request, cancellationToken);
        return Result<PagedResult<CreatorReportItem>>.Success(data);
    }

    public async Task<Result<PagedResult<AssigneeReportItem>>> GetAssigneesAsync(
        ReportFilterRequest request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetAssigneesAsync(request, cancellationToken);
        return Result<PagedResult<AssigneeReportItem>>.Success(data);
    }

    public async Task<Result<PagedResult<TeamReportItem>>> GetTeamReportAsync(
        TeamReportRequest request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetTeamReportAsync(request, cancellationToken);
        return Result<PagedResult<TeamReportItem>>.Success(data);
    }
}
