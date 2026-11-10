using System.Text.Json.Serialization;

namespace Reports.Service.Classes.Common;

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
