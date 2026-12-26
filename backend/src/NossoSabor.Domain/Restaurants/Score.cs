using NossoSabor.Domain.Common;

namespace NossoSabor.Domain.Restaurants;

/// <summary>Nota de 0.5 a 5, variando de meio em meio ponto (meia estrela).</summary>
public sealed record Score
{
    public const decimal Min = 0.5m;
    public const decimal Max = 5m;
    public const decimal Step = 0.5m;

    private Score(decimal value) => Value = value;

    public decimal Value { get; }

    public static Score Create(decimal value)
    {
        if (value is < Min or > Max || value % Step != 0)
            throw new DomainException("score.invalid", $"A nota deve estar entre {Min} e {Max}, em passos de {Step}.");

        return new Score(value);
    }

    public static Score? CreateOptional(decimal? value) => value is { } v ? Create(v) : null;

    /// <summary>Arredonda uma média de notas para exibição (uma casa, 4.25 → 4.3).</summary>
    public static decimal RoundAverage(decimal average) => Math.Round(average, 1, MidpointRounding.AwayFromZero);

    public override string ToString() => Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
}
