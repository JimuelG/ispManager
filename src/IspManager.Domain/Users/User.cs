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
    public bool MustChangePassword { get; private set; }
    public int FailedSignInCount { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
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
    { 
        PasswordHash = Guard.NotBlank(newPasswordHash, "Password hash", PasswordHashMaxLength);
        MustChangePassword = false;
    }

    public void RequirePasswordChange() => MustChangePassword = true;

    public void Deactivate() => IsActive = false;
    public void Reactivate() => IsActive = true;

    public bool IsLockedOut(DateTime utcNow) =>
        LockedUntilUtc is { } lockedUntil && lockedUntil > utcNow;

    public void RecordFailedSignIn(DateTime utcNow, int maxFailedAttempts, int lockoutMinutes)
    {
        var maxAttemps = Guard.AtLeast(maxFailedAttempts, 1, "Maximum failed sign-in attempts");
        var minutes = Guard.AtLeast(lockoutMinutes, 1, "Lockout time (minutes)");

        if (IsLockedOut(utcNow))
        {
            return;
        }

        LockedUntilUtc = null;
        FailedSignInCount++;

        if (FailedSignInCount >= maxFailedAttempts)
        {
            LockedUntilUtc = utcNow.AddMinutes(minutes);
            FailedSignInCount = 0;
        }
    }

    public void RecordSignIn(DateTime utcNow)
    {
        LastSignInAtUtc = utcNow;
        FailedSignInCount = 0;
        LockedUntilUtc = null;
    }

    public void Unlock()
    {
        FailedSignInCount = 0;
        LockedUntilUtc = null;
    }

    private static UserRole EnsureKnownRole(UserRole role) =>
        Enum.IsDefined(role) ? role : throw new DomainException("Unknown role.");
}