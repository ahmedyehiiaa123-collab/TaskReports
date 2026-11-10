namespace Reports.Service.Classes.Responses;

public class CreatorReportItem
{
    public int ProfileId { get; set; }
    public string UserDisplayName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? DepartmentName { get; set; }
    public string? DepartmentNameAr { get; set; }
    public string? ImageUrl { get; set; }
    public int? SpaceId { get; set; }
    public int? DepartmentId { get; set; }
    public int TotalTasks { get; set; }
    public int TotalRepeatedTasks { get; set; }
    public int NonRepeatedTasks { get; set; }
    public decimal? RepeatedPercentage { get; set; }
}
