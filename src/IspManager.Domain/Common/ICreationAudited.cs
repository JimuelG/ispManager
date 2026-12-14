namespace IspManager.Domain.Common;

public interface ICreationAudited
{
    DateTime CreatedAtUtc { get; }
    int? CreatedByUserId { get; }
}