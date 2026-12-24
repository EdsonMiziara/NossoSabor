namespace NossoSabor.Domain.Common;

/// <summary>Violação de uma regra de negócio (invariante) do domínio.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message) : base(message) => Code = code;

    public DomainException() { Code = "domain.error"; }

    public DomainException(string message) : base(message) { Code = "domain.error"; }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
        Code = "domain.error";
    }

    public string Code { get; }
}
