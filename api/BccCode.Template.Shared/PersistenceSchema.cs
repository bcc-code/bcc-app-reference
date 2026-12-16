using System.Text.RegularExpressions;

namespace BccCode.Template;

/// <summary>
/// The app's base schema (ADR 0027): <c>public</c>, or <c>pr&lt;N&gt;</c> in a PR preview. Wolverine's tables and the migration
/// history are in it. A module's tables are in a schema of its own (ADR 0033), which in a preview is prefixed with the base
/// schema (<see cref="Of"/>), so a preview's tables are all in <c>pr&lt;N&gt;</c> and <c>pr&lt;N&gt;_*</c>.
/// </summary>
public static partial class PersistenceSchema
{
    public const string Key = "Persistence:Schema";
    public const string Default = "public";

    public static string Read(IConfiguration configuration)
    {
        var value = configuration[Key];
        if (string.IsNullOrWhiteSpace(value))
            return Default;
        if (!ValidName().IsMatch(value))
            throw new InvalidOperationException($"{Key} must match ^[a-z_][a-z0-9_]{{0,62}}$, but is '{value}'.");
        return value;
    }

    /// <summary>
    /// Where a table the model puts in <paramref name="schema"/> (a module's, <c>notes</c>) is for the base schema
    /// <paramref name="baseSchema"/>: the same schema for <c>public</c> or none, <c>pr12_notes</c> for the preview <c>pr12</c>.
    /// </summary>
    public static string Of(string? baseSchema, string schema)
    {
        return baseSchema is null or Default ? schema : $"{baseSchema}_{schema}";
    }

    [GeneratedRegex("^[a-z_][a-z0-9_]{0,62}$")]
    private static partial Regex ValidName();
}
