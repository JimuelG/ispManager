namespace IspManager.Domain.Common;

public abstract class AuditableEntity : BaseEntity, IModificationAudited
{
    public DateTime CreatedAtUtc { get; private set; }
    public int? CreatedByUserId { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public int? UpdatedByUserId { get; private set; }

    public uint RowVersion { get; private set; }
}