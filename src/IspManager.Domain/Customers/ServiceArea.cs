using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;

public class ServiceArea : AuditableEntity, IAggregateRoot
{
    public const int NameMaxLength = 100;

    private ServiceArea()
    {

    }

    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public static ServiceArea Create(string name) => new()
    {
        Name = Guard.NotBlank(name, "Service area name", NameMaxLength),
        IsActive = true,
    };


    public void Rename(string name) =>
        Name = Guard.NotBlank(name, "Service area name", NameMaxLength);

    public void Deactivate() => IsActive = false;
    public void Reactivate() => IsActive = true;
}