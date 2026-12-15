using IspManager.Domain.Common;
using IspManager.Domain.Users;

namespace IspManager.Tests.Domain.Users;

public class UserTests
{
    private static User NewUser() => User.Create("ana", "Ana Cruz", UserRole.Cashier, "hash-1");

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
}