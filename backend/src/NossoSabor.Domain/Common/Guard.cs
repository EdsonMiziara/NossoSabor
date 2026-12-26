namespace NossoSabor.Domain.Common;

/// <summary>Validações reutilizáveis para proteger as invariantes do domínio.</summary>
public static class Guard
{
    public static string Required(string? value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{field}.required", $"O campo '{field}' é obrigatório.");

        return MaxLength(value.Trim(), maxLength, field);
    }

    public static string? Optional(string? value, int maxLength, string field) =>
        string.IsNullOrWhiteSpace(value) ? null : MaxLength(value.Trim(), maxLength, field);

    public static string? OptionalUrl(string? value, int maxLength, string field)
    {
        var url = Optional(value, maxLength, field);
        if (url is null) return null;

        var isAbsoluteHttp = Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        var isRelative = url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal);

        return isAbsoluteHttp || isRelative
            ? url
            : throw new DomainException($"{field}.invalid", $"O campo '{field}' deve ser uma URL válida.");
    }

    private static string MaxLength(string value, int maxLength, string field) =>
        value.Length <= maxLength
            ? value
            : throw new DomainException($"{field}.too_long", $"O campo '{field}' deve ter no máximo {maxLength} caracteres.");
}
