using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.Api.Controllers;

/// <summary>A avaliação do autor logado ("me") para um restaurante.</summary>
[Route("api/restaurants/{restaurantId:guid}/reviews/me")]
[Authorize(Roles = Roles.Authors)]
public sealed class ReviewsController(ReviewService reviews) : ApiControllerBase
{
    [HttpPut]
    public async Task<ActionResult<RestaurantDetailDto>> Save(Guid restaurantId, SaveReviewCommand command, CancellationToken cancellationToken) =>
        FromResult(await reviews.SaveMyReviewAsync(restaurantId, command, cancellationToken));

    [HttpDelete]
    public async Task<IActionResult> Delete(Guid restaurantId, CancellationToken cancellationToken) =>
        FromResult(await reviews.DeleteMyReviewAsync(restaurantId, cancellationToken));
}
