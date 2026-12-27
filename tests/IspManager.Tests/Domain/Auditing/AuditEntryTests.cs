using System.Reflection;
using IspManager.Domain.Auditing;
using IspManager.Domain.Network;

namespace IspManager.Tests.Domain.Auditing;

public class AuditEntryTests
{
    private static Dictionary<string, object?> Values(string key, object? value) => new() { [key] = value };

    [Fact]
    public void An_update_stores_the_old_and_new_values_as_json()
    {
        var entry = AuditEntry.Create(
            "Customer", "5", AuditAction.Updated, Values("FullName", "Juan"), Values("FullName", "Juan Cruz"));

        Assert.Equal("Customer", entry.EntityName);
        Assert.Equal("5", entry.EntityId);
        Assert.Equal(AuditAction.Updated, entry.Action);
        Assert.Equal("{\"FullName\":\"Juan\"}", entry.OldValues);
        Assert.Equal("{\"FullName\":\"Juan Cruz\"}", entry.NewValues);
    }

    [Theory]
    [InlineData("PasswordHash")]
    [InlineData("PppoePasswordEncrypted")]
    [InlineData("Network.PppoePasswordEncrypted")]
    public void Passwords_are_never_stored(string propertyName)
    {
        var entry = AuditEntry.Create(
            "User", "1", AuditAction.Updated, Values(propertyName, "old-secret"), Values(propertyName, "new-secret"));

        var hidden = "{\"" + propertyName + "\":\"(hidden)\"}";
        Assert.Equal(hidden, entry.OldValues);
        Assert.Equal(hidden, entry.NewValues);
    }

    [Fact]
    public void The_password_length_setting_is_not_hidden()
    {
        var entry = AuditEntry.Create(
            "SystemSettings", "1", AuditAction.Created, null, Values("MinimumPasswordLength", 12));

        Assert.Null(entry.OldValues);
        Assert.Equal("{\"MinimumPasswordLength\":12}", entry.NewValues);
    }

    [Fact]
    public void Every_password_property_in_the_Domain_is_hidden()
    {
        var names = typeof(AuditEntry).Assembly.GetTypes()
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Where(property => property.PropertyType == typeof(string) && property.Name.Contains("Password"))
            .Select(property => property.Name)
            .ToList();

        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.True(AuditEntry.IsSecret(name), $"{name} would be written to the audit log."));
    }

    [Fact]
    public void Enums_are_stored_by_name_and_names_stay_readable()
    {
        var values = new Dictionary<string, object?>
        {
            ["ConnectionType"] = ConnectionType.StaticIp,
            ["Barangay"] = "Peñaflor",
        };

        var entry = AuditEntry.Create("Customer", "5", AuditAction.Deleted, values, null);

        Assert.Equal("{\"ConnectionType\":\"StaticIp\",\"Barangay\":\"Peñaflor\"}", entry.OldValues);
        Assert.Null(entry.NewValues);
    }

    [Fact]
    public void An_entry_needs_old_or_new_values()
    {
        Assert.Throws<ArgumentException>(
            () => AuditEntry.Create("Customer", "5", AuditAction.Updated, null, null));
    }
}