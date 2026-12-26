using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.Api.Controllers;

/// <summary>As avaliações de um restaurante: a do autor logado ("me") e a que os autores escrevem juntos ("joint").</summary>
[Route("api/restaurants/{restaurantId:guid}/reviews")]
[Authorize(Roles = Roles.Authors)]
public sealed class ReviewsController(ReviewService reviews) : ApiControllerBase
{
    [HttpPut("me")]
    public async Task<ActionResult<RestaurantDetailDto>> Save(Guid restaurantId, SaveReviewCommand command, CancellationToken cancellationToken) =>
        FromResult(await reviews.SaveMyReviewAsync(restaurantId, command, cancellationToken));

    [HttpDelete("me")]
    public async Task<IActionResult> Delete(Guid restaurantId, CancellationToken cancellationToken) =>
        FromResult(await reviews.DeleteMyReviewAsync(restaurantId, cancellationToken));

    [HttpPut("joint")]
    public async Task<ActionResult<RestaurantDetailDto>> SaveJoint(Guid restaurantId, SaveJointReviewCommand command, CancellationToken cancellationToken) =>
        FromResult(await reviews.SaveJointReviewAsync(restaurantId, command, cancellationToken));
}
