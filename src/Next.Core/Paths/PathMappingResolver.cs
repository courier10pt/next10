namespace Next.Paths;

/// <summary>
/// Resolves original track paths using prefix mappings. The longest matching prefix wins;
/// matching is case-insensitive and treats <c>\</c> and <c>/</c> as equivalent.
/// Paths without a matching mapping are returned with separators normalized for the host OS.
/// </summary>
public sealed class PathMappingResolver : IPathResolver
{
    private readonly List<(string From, string To)> mappings;

    public PathMappingResolver(IEnumerable<PathMapping> mappings)
    {
        this.mappings = mappings
            .Where(m => !string.IsNullOrWhiteSpace(m.From) && !string.IsNullOrWhiteSpace(m.To))
            .Select(m => (From: Normalize(m.From).TrimEnd('/'), To: m.To.TrimEnd('/', '\\')))
            .OrderByDescending(m => m.From.Length)
            .ToList();
    }

    public string Resolve(string trackPath)
    {
        var normalized = Normalize(trackPath);

        foreach (var (from, to) in mappings)
        {
            if (!normalized.StartsWith(from, StringComparison.OrdinalIgnoreCase))
                continue;

            var rest = normalized[from.Length..];
            if (rest.Length > 0 && rest[0] != '/')
                continue; // prefix must end at a path segment boundary

            return ToHostSeparators(to + rest);
        }

        return ToHostSeparators(normalized);
    }

    private static string Normalize(string path) => path.Trim().Replace('\\', '/');

    private static string ToHostSeparators(string path) =>
        Path.DirectorySeparatorChar == '/' ? path : path.Replace('/', Path.DirectorySeparatorChar);
}
