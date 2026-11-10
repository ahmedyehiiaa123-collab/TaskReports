using Microsoft.AspNetCore.Mvc;
using Reports.Service.Classes.Common;

namespace Reports.Service.Controllers;


[ApiController]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public abstract class ApiBaseController : ControllerBase
{
    protected ActionResult ToActionResult(Result result)
    {
        return result.IsSuccess ? new OkResult() : ToProblem(result.Errors);
    }

    protected ActionResult ToActionResult<T>(Result<T> result)
    {
        return result.IsSuccess ? new OkObjectResult(result.Data) : ToProblem(result.Errors);
    }

    public static ObjectResult ToProblem(IReadOnlyList<Error> errors)
    {
        var problem = ProblemResponseFactory.Create(errors);
        return new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" }
        };
    }
}
