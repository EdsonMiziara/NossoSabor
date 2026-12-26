using Microsoft.AspNetCore.Mvc;
using NossoSabor.Api.Web;
using NossoSabor.Application.Accounts;

namespace NossoSabor.Api.Controllers;

/// <summary>Perfil público dos autores, para a página "Sobre nós".</summary>
[Route("api/authors")]
public sealed class AuthorsController(IAccountQueries queries) : ApiControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AuthorDto>> List(CancellationToken cancellationToken) => queries.ListAuthorsAsync(cancellationToken);
}
