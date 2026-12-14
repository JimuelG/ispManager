namespace IspManager.Domain.Common;

public abstract class  AppendOnlyEntity<TId> : BaseEntity<TId>, ICreationAudited
    where TId : struct, IEquatable<TId>
{
    public DateTime CreatedAtUtc { get; private set; }
    public int? CreatedByUserId { get; private set; }
}