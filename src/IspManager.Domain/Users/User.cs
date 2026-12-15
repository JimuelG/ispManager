using IspManager.Domain.Common;

namespace IspManager.Domain.Users;

public class User : AuditableEntity, IAggregateRoot
{
    public const int UsernameMaxLength = 50;
    public const int FullnameMaxLength = 100;
    public const int PasswordHashMaxLength = 500;

    private User()
    {

    }

    public string Username { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? LastSignInAtUtc { get; private set; }

    public static User Create(string username, string fullName, UserRole role, string passwordHash)
    {
        return new User
        {
            Username = Guard.NotBlank(username, "Username", UsernameMaxLength).ToLowerInvariant(),
            FullName = Guard.NotBlank(fullName, "Full name", FullnameMaxLength),
            PasswordHash = Guard.NotBlank(passwordHash, "Password hash", PasswordHashMaxLength),
            Role = EnsureKnownRole(role),
            IsActive = true
        };
    }

    public void ChangeFullName(string fullName) =>
        FullName = Guard.NotBlank(fullName, "Full name", FullnameMaxLength);

    public void ChangeRole(UserRole role)
        => Role = EnsureKnownRole(role);

    public void ChangePassword(string newPasswordHash)
        => PasswordHash = Guard.NotBlank(newPasswordHash, "Password hash", PasswordHashMaxLength);

    public void Deactivate() => IsActive = false;
    public void Reactivate() => IsActive = true;

    public void RecordSignIn(DateTime utcNow) => LastSignInAtUtc = utcNow;

    private static UserRole EnsureKnownRole(UserRole role) =>
        Enum.IsDefined(role) ? role : throw new DomainException("Unknown role.");
}