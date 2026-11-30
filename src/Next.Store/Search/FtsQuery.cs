using System.Text;
using System.Text.RegularExpressions;

namespace Next.Store.Search;

/// <summary>
/// Translates user input into a safe SQLite FTS5 query.
/// <list type="bullet">
/// <item><c>dead tv</c> → all words must match a prefix of a word (in any searchable column)</item>
/// <item><c>"dead tv"</c> → exact phrase</item>
/// <item><c>artist:dead</c>, <c>title:</c>, <c>release:</c>, <c>comment:</c>, <c>tag:</c>, <c>key:</c>, <c>path:</c> → restrict to a column</item>
/// </list>
/// User input never produces an FTS5 syntax error.
/// </summary>
public static partial class FtsQuery
{
    public static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["artist"] = "artist",
        ["title"] = "title",
        ["release"] = "release",
        ["album"] = "release",
        ["comment"] = "comment",
        ["tag"] = "tags",
        ["tags"] = "tags",
        ["key"] = "key",
        ["path"] = "path",
        ["file"] = "path",
    };

    /// <summary>Columns searched when no field is given (path is excluded to avoid noise).</summary>
    public const string DefaultColumns = "{artist title release comment tags key}";

    [GeneratedRegex("""(?:(?<field>[A-Za-z]+):)?(?:"(?<phrase>[^"]*)"?|(?<word>[^\s"]+))""")]
    private static partial Regex TermPattern();

    /// <returns>The FTS5 query, or null when the input contains nothing searchable.</returns>
    public static string? Build(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var terms = new List<string>();

        foreach (Match match in TermPattern().Matches(input))
        {
            var field = match.Groups["field"];
            string? column = null;
            if (field.Success && !Fields.TryGetValue(field.Value, out column))
            {
                // Not a known field: treat "foo:bar" as plain text.
                column = null;
            }

            string term;
            if (match.Groups["phrase"].Success)
            {
                var phrase = match.Groups["phrase"].Value;
                if (field.Success && column is null) phrase = $"{field.Value} {phrase}";
                if (!HasSearchableCharacters(phrase)) continue;
                term = Quote(phrase);
            }
            else
            {
                var word = match.Groups["word"].Value;
                if (field.Success && column is null) word = $"{field.Value}:{word}";
                if (!HasSearchableCharacters(word)) continue;
                term = Quote(word) + "*";
            }

            terms.Add(column is null ? $"{DefaultColumns} : {term}" : $"{column} : {term}");
        }

        return terms.Count == 0 ? null : string.Join(" AND ", terms);
    }

    private static string Quote(string text) => $"\"{text.Replace("\"", "\"\"")}\"";

    private static bool HasSearchableCharacters(string text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(rune))
                return true;
        }
        return false;
    }
}
