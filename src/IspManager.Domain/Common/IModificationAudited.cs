namespace IspManager.Domain.Common;

public interface IModificationAudited : ICreationAudited
{
    DateTime? UpdatedAtUtc { get; }
    int? UpdatedByUserId { get; }
}