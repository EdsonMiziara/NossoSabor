namespace NossoSabor.Domain.Common;

/// <summary>Confirma, de forma atômica, as alterações feitas nos agregados.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
