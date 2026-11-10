namespace Reports.Service.Classes.Responses;

public class TeamReportItem
{
    public int ProfileId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? DepartmentNameAr { get; set; }
    public string? ImageUrl { get; set; }
    public int TotalTasks { get; set; }
    public decimal ExpectedLoad { get; set; }
    public decimal ActualLoad { get; set; }
    public decimal AverageRate { get; set; }
    public decimal PerformanceRate { get; set; }
    public decimal WorkingHours { get; set; }
}
