using System.ComponentModel.DataAnnotations;

namespace TaskReports.Api.DTOs.Requests;

public class ReportFilterRequest : IValidatableObject
{
    [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "SpaceId must be greater than zero.")]
    public long SpaceId { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "DepartmentId cannot be negative.")]
    public long DepartmentId { get; set; }

    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "ManagerId cannot be negative.")]
    public long ManagerId { get; set; }

    [StringLength(250, ErrorMessage = "Search cannot exceed 250 characters.")]
    public string? Search { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be greater than zero.")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 1000, ErrorMessage = "PageSize must be between 1 and 1000.")]
    public int PageSize { get; set; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && StartDate > EndDate)
        {
            yield return new ValidationResult(
                "StartDate must be on or before EndDate.",
                [nameof(StartDate), nameof(EndDate)]);
        }

        if (((long)PageNumber - 1) * PageSize > int.MaxValue)
        {
            yield return new ValidationResult(
                "The requested page offset is too large.",
                [nameof(PageNumber)]);
        }
    }
}
