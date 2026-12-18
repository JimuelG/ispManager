using IspManager.Domain.Common;
using IspManager.Domain.Users;

namespace IspManager.Tests.Domain.Users;

public class UserTests
{
    private const int MaxAttempts = 5;
    private const int LockoutMinutes = 15;

    private static readonly DateTime Now = new(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc);

    private static User NewUser() => User.Create("ana", "Ana Cruz", UserRole.Cashier, "hash-1");

    private static void FailSignIn(User user, int times, DateTime at)
    {
        for (var i = 0; i < times; i++)
        {
            user.RecordFailedSignIn(at, MaxAttempts, LockoutMinutes);
        }
    }

    private static User NewLockedUser()
    {
        var user = NewUser();
        FailSignIn(user, MaxAttempts, Now);
        return user;
    }

    [Fact]
    public void Create_trims_and_lowercases_the_username_and_starts_active()
    {
        var user = User.Create("  Ana.Cruz ", " Ana Cruz ", UserRole.Cashier, "hash-1");

        Assert.Equal("ana.cruz", user.Username);
        Assert.Equal("Ana Cruz", user.FullName);
        Assert.Equal("hash-1", user.PasswordHash);
        Assert.Equal(UserRole.Cashier, user.Role);
        Assert.True(user.IsActive);
        Assert.Null(user.LastSignInAtUtc);
        Assert.Equal(0, user.FailedSignInCount);
        Assert.Null(user.LockedUntilUtc);
    }

    [Theory]
    [InlineData("", "Ana Cruz", "hash-1", "Username is required.")]
    [InlineData("ana", "  ", "hash-1", "Full name is required.")]
    [InlineData("ana", "Ana Cruz", "", "Password hash is required.")]
    public void Create_rejects_missing_values(string username, string fullName, string passwordHash, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => User.Create(username, fullName, UserRole.Cashier, passwordHash));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void Create_rejects_an_unknown_role()
    {
        var error = Assert.Throws<DomainException>(
            () => User.Create("ana", "Ana Cruz", (UserRole)99, "hash-1"));

        Assert.Equal("Unknown role.", error.Message);
    }

    [Fact]
    public void A_user_can_be_deactivated_and_reactivated()
    {
        var user = NewUser();

        user.Deactivate();
        Assert.False(user.IsActive);

        user.Reactivate();
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Role_name_and_password_can_be_changed()
    {
        var user = NewUser();

        user.ChangeRole(UserRole.Technician);
        user.ChangeFullName("Ana C. Reyes");
        user.ChangePassword("hash-2");

        Assert.Equal(UserRole.Technician, user.Role);
        Assert.Equal("Ana C. Reyes", user.FullName);
        Assert.Equal("hash-2", user.PasswordHash);
    }

    [Fact]
    public void ChangePassword_rejects_a_blank_hash()
    {
        var user = NewUser();

        Assert.Throws<DomainException>(() => user.ChangePassword("  "));

        Assert.Equal("hash-1", user.PasswordHash);
    }

    [Fact]
    public void RecordSignIn_stores_the_time()
    {
        var user = NewUser();
        var signedInAt = new DateTime(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc);

        user.RecordSignIn(signedInAt);

        Assert.Equal(signedInAt, user.LastSignInAtUtc);
    }

    [Fact]
    public void A_new_user_is_not_locked_out() =>
        Assert.False(NewUser().IsLockedOut(Now));

    [Fact]
    public void Failed_sign_ins_below_the_limit_do_not_lock_the_account()
    {
        var user = NewUser();

        FailSignIn(user, MaxAttempts - 1, Now);

        Assert.Equal(MaxAttempts - 1, user.FailedSignInCount);
        Assert.False(user.IsLockedOut(Now));
    }

    [Fact]
    public void Reaching_the_limit_locks_the_account_for_the_lockout_time()
    {
        var user = NewLockedUser();

        Assert.Equal(Now.AddMinutes(LockoutMinutes), user.LockedUntilUtc);
        Assert.Equal(0, user.FailedSignInCount);
        Assert.True(user.IsLockedOut(Now));
        Assert.True(user.IsLockedOut(Now.AddMinutes(LockoutMinutes - 1)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(LockoutMinutes)));
    }

    [Fact]
    public void After_the_lockout_ends_the_user_gets_a_fresh_set_of_attempts()
    {
        var user = NewLockedUser();
        var later = Now.AddMinutes(LockoutMinutes + 1);

        user.RecordFailedSignIn(later, MaxAttempts, LockoutMinutes);

        Assert.False(user.IsLockedOut(later));
        Assert.Equal(1, user.FailedSignInCount);
        Assert.Null(user.LockedUntilUtc);
    }

    [Fact]
    public void A_failed_sign_in_while_locked_changes_nothing()
    {
        var user = NewLockedUser();

        user.RecordFailedSignIn(Now.AddMinutes(1), MaxAttempts, LockoutMinutes);

        Assert.Equal(Now.AddMinutes(LockoutMinutes), user.LockedUntilUtc);
        Assert.Equal(0, user.FailedSignInCount);
    }

    [Fact]
    public void A_successful_sign_in_clears_the_failed_attempts()
    {
        var user = NewUser();
        FailSignIn(user, 3, Now);

        user.RecordSignIn(Now.AddMinutes(1));

        Assert.Equal(0, user.FailedSignInCount);
        Assert.Null(user.LockedUntilUtc);
    }

    [Fact]
    public void Unlock_ends_a_lockout_early()
    {
        var user = NewLockedUser();

        user.Unlock();

        Assert.False(user.IsLockedOut(Now));
        Assert.Null(user.LockedUntilUtc);
        Assert.Equal(0, user.FailedSignInCount);
    }

    [Theory]
    [InlineData(0, 15)]
    [InlineData(5, 0)]
    public void RecordFailedSignIn_rejects_bad_limits(int maxAttempts, int lockoutMinutes)
    {
        var user = NewUser();

        Assert.Throws<DomainException>(() => user.RecordFailedSignIn(Now, maxAttempts, lockoutMinutes));

        Assert.Equal(0, user.FailedSignInCount);
    }
}