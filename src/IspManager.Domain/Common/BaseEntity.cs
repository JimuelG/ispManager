namespace IspManager.Domain.Common;

public abstract class BaseEntity<TId>
    where TId : struct, IEquatable<TId>
{
    public TId Id { get; protected set; }
}

public abstract class BaseEntity : BaseEntity<int>;