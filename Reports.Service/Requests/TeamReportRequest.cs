using System.ComponentModel.DataAnnotations;

namespace Reports.Service.Requests;

public class TeamReportRequest : ReportFilterRequest
{
    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "JobId cannot be negative.")]
    public long JobId { get; set; }
}
