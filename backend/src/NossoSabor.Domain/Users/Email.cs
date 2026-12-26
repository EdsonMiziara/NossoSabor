using System.Net.Mail;
using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Users;

/// <summary>E-mail normalizado (minúsculo, sem espaços) e com formato válido.</summary>
public sealed record Email
{
    public const int MaxLength = 256;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string? value)
    {
        var normalized = Guard.Required(value, MaxLength, "email").ToLowerInvariant();

        if (!MailAddress.TryCreate(normalized, out var parsed) || parsed.Address != normalized)
            throw new DomainException("email.invalid", "E-mail inválido.");

        return new Email(normalized);
    }

    public override string ToString() => Value;
}
