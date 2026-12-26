namespace IspManager.Domain.Common;

public static class ImagePath
{
    public const int MaxLength = 260;
    public static string Relative(string relativePath)
    {
        var path = Guard.NotBlank(relativePath, "Image path", MaxLength);

        if (path.Contains(':') || path[0] is '\\' or '/' || path.Split('\\', '/').Contains(".."))
        {
            throw new DomainException("The image path must be inside the image folder.");
        }

        return path;
    }
}