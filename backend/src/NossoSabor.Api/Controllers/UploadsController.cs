using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Images;

namespace NossoSabor.Api.Controllers;

public sealed record UploadResponse(string Url);

[Route("api/uploads")]
[Authorize(Roles = Roles.Editors)]
public sealed class UploadsController(ImageService images) : ApiControllerBase
{
    private const long MultipartOverhead = 64 * 1024;

    [HttpPost("images")]
    [RequestSizeLimit(ImageService.MaxBytes + MultipartOverhead)]
    public async Task<ActionResult<UploadResponse>> UploadImage(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var result = await images.UploadAsync(stream, file.Length, cancellationToken);

        return result.IsSuccess ? new UploadResponse(result.Value) : ProblemFor(result.Error!);
    }
}
