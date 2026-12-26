namespace NossoSabor.Domain.Common;

/// <summary>Entidade com identidade: duas entidades são iguais quando têm o mesmo Id.</summary>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct
{
    public TId Id { get; protected init; }

    public bool Equals(Entity<TId>? other) =>
        other is not null && GetType() == other.GetType() && Id.Equals(other.Id);

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}

/// <summary>Raiz de agregado: único ponto de entrada para alterar o agregado.</summary>
public abstract class AggregateRoot<TId> : Entity<TId>
    where TId : struct;
