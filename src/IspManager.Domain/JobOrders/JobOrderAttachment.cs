using IspManager.Domain.Common;

namespace IspManager.Domain.JobOrders;
public class JobOrderAttachment : AuditableEntity
{
    public const int CaptionMaxLength = 200;

    private JobOrderAttachment()
    {

    }

    public int JobOrderId { get; private set; }
    public string ImagePath { get; private set; } = null!;
    public string? Caption { get; private set; }

    internal static JobOrderAttachment Create(string relativePath, string? caption) => new()
    {
        ImagePath = Common.ImagePath.Relative(relativePath),
        Caption = string.IsNullOrWhiteSpace(caption) ? null : Guard.NotBlank(caption, "Caption", CaptionMaxLength),
    };
}