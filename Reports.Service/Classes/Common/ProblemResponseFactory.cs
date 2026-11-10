using Microsoft.AspNetCore.Mvc;

namespace Reports.Service.Classes.Common;

public static class ProblemResponseFactory
{
    public static ProblemDetails Create(IReadOnlyList<Error> errors)
    {
        if (errors.Count == 0)
        {
            errors = new[] { new Error("Server.Error", "An unexpected error occurred.", ErrorType.Failure) };
        }

        var firstError = errors[0];
        var statusCode = firstError.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.MethodNotAllowed => StatusCodes.Status405MethodNotAllowed,
            _ => StatusCodes.Status500InternalServerError
        };

        return new ProblemDetails
        {
            Status = statusCode,
            Title = firstError.Code,
            Detail = firstError.Description,
            Extensions = { ["errors"] = errors }
        };
    }
}
