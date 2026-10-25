using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.Api.Controllers;

[Route("api/stats")]
public sealed class StatsController(IRestaurantQueries queries) : ApiControllerBase
{
    [HttpGet]
    public Task<StatsDto> Get(CancellationToken cancellationToken) => queries.GetStatsAsync(cancellationToken);
}
