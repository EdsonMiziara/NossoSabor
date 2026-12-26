using NossoSabor.Domain.Users;

namespace NossoSabor.Api.Web;

/// <summary>Quem pode usar cada endpoint, para o [Authorize(Roles = ...)].</summary>
internal static class Roles
{
    public const string ClaimType = "role";

    /// <summary>O dono do site: cuida das contas.</summary>
    public const string AccountManagers = nameof(UserRole.SuperAdmin);

    /// <summary>Publicam avaliações e excluem restaurantes.</summary>
    public const string Authors = nameof(UserRole.Admin) + "," + AccountManagers;

    /// <summary>Cadastram e editam restaurantes e enviam fotos.</summary>
    public const string Editors = nameof(UserRole.Moderator) + "," + Authors;
}
