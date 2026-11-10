using System.Text.Json.Serialization;

namespace TaskReports.Api.Common;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    MethodNotAllowed,
    Failure
}
