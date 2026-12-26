using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Restaurants;

/// <summary>Identificador amigável para URLs, ex.: "cobbos-cafe".</summary>
public sealed partial record Slug
{
    public const int MaxLength = 140;

    private Slug(string value) => Value = value;

    public string Value { get; }

    /// <summary>Gera o slug a partir de um texto livre, removendo acentos e caracteres especiais.</summary>
    public static Slug FromText(string text)
    {
        var withoutAccents = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                withoutAccents.Append(char.ToLowerInvariant(c));
        }

        var slug = InvalidChars().Replace(withoutAccents.ToString(), "-").Trim('-');
        if (slug.Length == 0)
            throw new DomainException("slug.empty", "Não foi possível gerar um endereço a partir do nome.");

        return new Slug(slug.Length > MaxLength - 4 ? slug[..(MaxLength - 4)].TrimEnd('-') : slug);
    }

    /// <summary>Reconstrói um slug já existente (ex.: vindo da URL ou do banco).</summary>
    public static Slug Parse(string value) =>
        ValidFormat().IsMatch(value) && value.Length <= MaxLength
            ? new Slug(value)
            : throw new DomainException("slug.invalid", "Endereço inválido.");

    public static bool TryParse(string value, out Slug? slug)
    {
        slug = ValidFormat().IsMatch(value) && value.Length <= MaxLength ? new Slug(value) : null;
        return slug is not null;
    }

    /// <summary>Variação numerada para desempate, ex.: "cobbos-cafe-2".</summary>
    public Slug WithSuffix(int number) => new($"{Value}-{number}");

    public override string ToString() => Value;

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex InvalidChars();

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex ValidFormat();
}
