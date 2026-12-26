using Microsoft.AspNetCore.Identity;
using NossoSabor.Application.Abstractions;

namespace NossoSabor.Infrastructure.Security;

/// <summary>Adaptador para o hasher do ASP.NET Identity (PBKDF2 com salt e iterações).</summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object NoUser = new();

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(NoUser, passwordHash, password) != PasswordVerificationResult.Failed;
}
