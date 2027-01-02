using IspManager.Domain.Users;

namespace IspManager.Tests.Domain.Users;

public class UserPasswordTests
{
    private static User NewUser() => User.Create("ana", "Ana Cruz", UserRole.Cashier, "hash-1");

    [Fact]
    public void A_new_user_does_not_have_to_change_the_password() =>
        Assert.False(NewUser().MustChangePassword);

    [Fact]
    public void A_password_change_can_be_required()
    {
        var user = NewUser();

        user.RequirePasswordChange();

        Assert.True(user.MustChangePassword);
    }

    [Fact]
    public void Changing_the_password_ends_the_requirement()
    {
        var user = NewUser();
        user.RequirePasswordChange();

        user.ChangePassword("hash-2");

        Assert.False(user.MustChangePassword);
    }
}