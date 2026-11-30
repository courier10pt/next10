using System.Xml;
using System.Xml.Linq;

namespace Next.Traktor.Nml;

public enum EntryReadStatus { Ok, SkippedFactoryContent, SkippedMissingKey, Failed }

public sealed record EntryReadResult(int Index, EntryReadStatus Status, CollectionEntry? Entry, string? Message = null);

/// <summary>Streams the <c>COLLECTION</c> entries of a Traktor NML file (collection.nml or a history file).</summary>
public static class CollectionReader
{
    /// <summary>Value of <c>COLLECTION/@ENTRIES</c>, or null when absent.</summary>
    public static int? ReadEntryCount(string nmlPath)
    {
        using var reader = CreateReader(nmlPath);
        return reader.ReadToFollowing("COLLECTION") && int.TryParse(reader.GetAttribute("ENTRIES"), out var count)
            ? count
            : null;
    }

    /// <summary>
    /// Reads all entries. Factory content ("Native Instruments") and entries without a key are reported
    /// as skipped; malformed entries as failed. Errors in the file itself throw.
    /// </summary>
    public static IEnumerable<EntryReadResult> Read(string nmlPath)
    {
        ValidatePath(nmlPath);

        using var reader = CreateReader(nmlPath);
        if (!reader.ReadToFollowing("NML"))
            throw new FormatException($"{nmlPath} is not a Traktor NML file");
        if (!reader.ReadToFollowing("COLLECTION"))
            yield break;
        if (reader.IsEmptyElement || !reader.ReadToDescendant("ENTRY"))
            yield break;

        var index = 0;
        while (reader.NodeType == XmlNodeType.Element && reader.Name == "ENTRY")
        {
            var element = (XElement)XNode.ReadFrom(reader);
            yield return ReadEntry(index++, element);

            // ReadFrom leaves the reader on the node following the entry: the next entry or </COLLECTION>.
            reader.MoveToContent();
        }
    }

    private static EntryReadResult ReadEntry(int index, XElement element)
    {
        try
        {
            var entry = CollectionEntry.FromXElement(element);
            if (entry.IsFactoryContent)
                return new(index, EntryReadStatus.SkippedFactoryContent, entry, $"Skipping factory content: {entry.Artist} - {entry.Title}");
            if (entry.Key is null)
                return new(index, EntryReadStatus.SkippedMissingKey, entry, $"Skipping track missing key info: {entry.Artist} - {entry.Title}");
            return new(index, EntryReadStatus.Ok, entry);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return new(index, EntryReadStatus.Failed, null, $"Failed to read entry #{index}: {ex.Message}");
        }
    }

    internal static void ValidatePath(string nmlPath)
    {
        if (!string.Equals(Path.GetExtension(nmlPath), ".nml", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"{nmlPath} does not have the .nml extension", nameof(nmlPath));
        if (!File.Exists(nmlPath))
            throw new FileNotFoundException("Traktor NML file not found", nmlPath);
    }

    internal static XmlReader CreateReader(string nmlPath) =>
        XmlReader.Create(nmlPath, new XmlReaderSettings { IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Prohibit });
}
