using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;

public class Plan : AuditableEntity, IAggregateRoot
{
    public const int NameMaxLength = 100;
    public const int RouterProfileMaxLength = 100;
    public const int MaxSpeedMbps = 10_000;
    public const decimal MinMonthlyRate = 0.01m;
    public const decimal MaxMonthlyRate = 1_000_000m;

    private Plan()
    {

    }

    public string Name { get; private set; } = null!;
    public int DownloadMbps { get; private set; }
    public int UploadMbps { get; private set; }
    public decimal MonthlyRate { get; private set; }
    public string RouterProfile { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public static Plan Create(string name, int downloadMbps, int uploadMbps, decimal monthlyRate, string routerProfile)
    {
        var plan = new Plan { IsActive = true };
        plan.ChangeDetails(name, downloadMbps, uploadMbps, monthlyRate, routerProfile);
        return plan;
    }

    public void ChangeDetails(string name, int downloadMbps, int uploadMbps, decimal monthlyRate, string routerProfile)
    {
        var newName = Guard.NotBlank(name, "Plan name", NameMaxLength);
        var download = Guard.InRange(downloadMbps, 1, MaxSpeedMbps, "Download speed (Mbps)");
        var upload = Guard.InRange(uploadMbps, 1, MaxSpeedMbps, "Upload speed (Mbps)");
        var rate = Guard.Money(monthlyRate, MinMonthlyRate, MaxMonthlyRate, "Monthly rate");
        var profile = Guard.NotBlank(routerProfile, "Router profile", RouterProfileMaxLength);

        Name = newName;
        DownloadMbps = download;
        UploadMbps = upload;
        MonthlyRate = rate;
        RouterProfile = profile;
    }

    public void Deactivate() => IsActive = false;
    public void Reactivate() => IsActive = true;
}
