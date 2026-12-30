namespace IspManager.Infrastructure.Persistence.Configurations;
internal static class SqlRules
{
    public const string NameCollation = "und-x-icu";
    public static string OneOf<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"{column} IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"))})";
}