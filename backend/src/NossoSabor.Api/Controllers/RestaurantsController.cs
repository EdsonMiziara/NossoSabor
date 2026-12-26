using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.Api.Controllers;

[Route("api/restaurants")]
public sealed class RestaurantsController(IRestaurantQueries queries, RestaurantService restaurants) : ApiControllerBase
{
    [HttpGet]
    public Task<PagedResult<RestaurantSummaryDto>> List([FromQuery] RestaurantListQuery query, CancellationToken cancellationToken) =>
        queries.ListAsync(query, cancellationToken);

    [HttpGet("cuisines")]
    public Task<IReadOnlyList<string>> Cuisines(CancellationToken cancellationToken) =>
        queries.GetCuisinesAsync(cancellationToken);

    [HttpGet("{slug}")]
    public async Task<ActionResult<RestaurantDetailDto>> GetBySlug(string slug, CancellationToken cancellationToken) =>
        await queries.GetBySlugAsync(slug, cancellationToken) is { } restaurant
            ? restaurant
            : ProblemFor(RestaurantErrors.NotFound);

    [HttpPost]
    [Authorize(Roles = Roles.Editors)]
    public async Task<ActionResult<RestaurantDetailDto>> Create(SaveRestaurantCommand command, CancellationToken cancellationToken)
    {
        var result = await restaurants.CreateAsync(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetBySlug), new { slug = result.Value.Slug }, result.Value)
            : ProblemFor(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Editors)]
    public async Task<ActionResult<RestaurantDetailDto>> Update(Guid id, SaveRestaurantCommand command, CancellationToken cancellationToken) =>
        FromResult(await restaurants.UpdateAsync(id, command, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.Authors)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        FromResult(await restaurants.DeleteAsync(id, cancellationToken));
}
