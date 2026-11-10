using Microsoft.AspNetCore.Mvc;
using TaskReports.Api.DTOs.Requests;
using TaskReports.Api.DTOs.Responses;
using TaskReports.Api.Services;

namespace TaskReports.Api.Controllers;

[Route("api/reports")]
public class ReportsController : ApiBaseController
{
    private readonly IReportsService _reportsService;

    public ReportsController(IReportsService reportsService)
    {
        _reportsService = reportsService;
    }

    [HttpGet("creators")]
    [EndpointSummary("Task totals by creator")]
    [EndpointDescription("Both date filters apply to task group start date. TotalCount is null on an empty page after page one.")]
    [ProducesResponseType(typeof(PagedResult<CreatorReportItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CreatorReportItem>>> GetCreators(
        [FromQuery] ReportFilterRequest request, CancellationToken cancellationToken)
        => ToActionResult(await _reportsService.GetCreatorsAsync(request, cancellationToken));

    [HttpGet("assignees")]
    [EndpointSummary("Task totals by assignee")]
    [EndpointDescription("Both date filters apply to task group start date. TotalCount is null on an empty page after page one.")]
    [ProducesResponseType(typeof(PagedResult<AssigneeReportItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AssigneeReportItem>>> GetAssignees(
        [FromQuery] ReportFilterRequest request, CancellationToken cancellationToken)
        => ToActionResult(await _reportsService.GetAssigneesAsync(request, cancellationToken));

    [HttpGet("team-report")]
    [EndpointSummary("Team Report: loads, average rating and working hours")]
    [EndpointDescription("Dates filter task group start and end dates respectively. WorkingHours is not filtered by date. TotalCount is null on an empty page after page one.")]
    [ProducesResponseType(typeof(PagedResult<TeamReportItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TeamReportItem>>> GetTeamReport(
        [FromQuery] TeamReportRequest request, CancellationToken cancellationToken)
        => ToActionResult(await _reportsService.GetTeamReportAsync(request, cancellationToken));

}
