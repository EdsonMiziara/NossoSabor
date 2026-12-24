using Microsoft.AspNetCore.Mvc;
using NossoSabor.Application.Common;

namespace NossoSabor.Api.Web;

/// <summary>Converte os <see cref="Result"/> dos casos de uso em respostas HTTP padronizadas (RFC 9457).</summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> FromResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ProblemFor(result.Error!);

    protected IActionResult FromResult(Result result) =>
        result.IsSuccess ? NoContent() : ProblemFor(result.Error!);

    protected ObjectResult ProblemFor(Error error)
    {
        var problem = Problem(statusCode: StatusCodeFor(error.Type), title: error.Message);
        if (problem.Value is ProblemDetails details)
            details.Extensions["code"] = error.Code;
        return problem;
    }

    private static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError,
    };
}
