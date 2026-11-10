using Microsoft.AspNetCore.Mvc;
using Reports.Service.Classes.Common;
using Reports.Service.Controllers;

internal static class ResultPatternChecks
{
    public static void Run()
    {
        var controller = new TestController();
        if (controller.Convert(Result.Success()) is not OkResult)
            throw new Exception("Non-generic success should return HTTP 200.");

        var payload = new { Name = "Report" };
        var success = controller.Convert(Result<object>.Success(payload)) as OkObjectResult;
        if (success?.StatusCode != 200 || !ReferenceEquals(success.Value, payload))
            throw new Exception("Generic success should return the data directly.");

        var statuses = new Dictionary<ErrorType, int>
        {
            [ErrorType.Validation] = 400,
            [ErrorType.NotFound] = 404,
            [ErrorType.Conflict] = 409,
            [ErrorType.Unauthorized] = 401,
            [ErrorType.Forbidden] = 403,
            [ErrorType.MethodNotAllowed] = 405,
            [ErrorType.Failure] = 500
        };

        foreach (var entry in statuses)
        {
            var error = new Error("Test.Error", "Test description.", entry.Key);
            var result = controller.Convert(Result<string>.Failure(error)) as ObjectResult;
            if (result?.StatusCode != entry.Value ||
                result.Value is not ProblemDetails problem ||
                problem.Status != entry.Value ||
                problem.Title != error.Code ||
                !result.ContentTypes.Contains("application/problem+json"))
                throw new Exception("Incorrect error mapping: " + entry.Key);
        }

        var multiple = controller.Convert(Result.Failure(
            new Error("First", "First error.", ErrorType.Validation),
            new Error("Second", "Second error.", ErrorType.NotFound))) as ObjectResult;
        if (multiple?.StatusCode != 400 ||
            multiple.Value is not ProblemDetails details ||
            details.Extensions["errors"] is not IReadOnlyList<Error> errors ||
            errors.Count != 2)
            throw new Exception("First error must determine status; all errors must be preserved.");

        bool rejected = false;
        try { Result<string>.Failure(); }
        catch (ArgumentException) { rejected = true; }
        if (!rejected) throw new Exception("Empty failure should be rejected.");

        if (ApiBaseController.ToProblem(Array.Empty<Error>()).StatusCode != 500)
            throw new Exception("Empty error list should have a safe fallback.");

        Console.WriteLine("PASS Result success/failure, seven status mappings, multiple errors and empty-error guards");
    }

    private sealed class TestController : ApiBaseController
    {
        public ActionResult Convert(Result result) => ToActionResult(result);
        public ActionResult Convert<T>(Result<T> result) => ToActionResult(result);
    }
}
