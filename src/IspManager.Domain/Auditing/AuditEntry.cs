using IspManager.Domain.Common;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IspManager.Domain.Auditing;

public enum AuditAction
{
    Created,
    Updated,
    Deleted
}


public class AuditEntry : AppendOnlyEntity<long>, IAggregateRoot
{
    public const int EntityNameMaxLength = 100;
    public const int EntityIdMaxLength = 40;
    public const string HiddenValue = "(hidden)";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private AuditEntry()
    {

    }

    public string EntityName { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public AuditAction Action { get; private set; }
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }

    public static AuditEntry Create(
        string entityName,
        string entityId,
        AuditAction action,
        IReadOnlyDictionary<string, object?>? oldValues,
        IReadOnlyDictionary<string, object?>? newValues)
    {
        if (oldValues is null && newValues is null)
        {
            throw new ArgumentException("An adult entry needs old or new values.");
        }

        return new AuditEntry
        {
            EntityName = Guard.NotBlank(entityName, "Entity name", EntityIdMaxLength),
            EntityId = Guard.NotBlank(entityId, "Entity Id", EntityIdMaxLength),
            Action = action,
            OldValues = ToJson(oldValues),
            NewValues = ToJson(newValues),
        };
    }

    public static bool IsSecret(string propertyName) =>
        propertyName.Contains("PasswordHash", StringComparison.OrdinalIgnoreCase)
        || propertyName.Contains("PasswordEncrypted", StringComparison.OrdinalIgnoreCase);

    private static string? ToJson(IReadOnlyDictionary<string, object?>? values)
    {
        if (values is null)
        {
            return null;
        }

        var safe = values.ToDictionary(
            pair => pair.Key,
            pair => IsSecret(pair.Key) && pair.Value is not null ? HiddenValue : pair.Value);

        return JsonSerializer.Serialize(safe, JsonOptions);
    }
}