using System.Text.Json;

namespace Next.App.Services;

/// <summary>Reads and writes <see cref="AppSettings"/> as JSON, by default in <c>~/.config/next10/settings.json</c>.</summary>
public sealed class SettingsStore(string filePath)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string DefaultFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "next10", "settings.json");

    public string FilePath { get; } = filePath;

    public bool Exists => File.Exists(FilePath);

    /// <summary>The stored settings, or detected defaults when there are none (yet).</summary>
    public AppSettings Load()
    {
        if (!Exists)
            return DetectDefaults();

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? DetectDefaults();
        }
        catch (JsonException)
        {
            return DetectDefaults();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
    }

    /// <summary>Looks for a database of the original next application and a Traktor collection in the usual places.</summary>
    public static AppSettings DetectDefaults()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrEmpty(documents) || documents == home)
            documents = Path.Combine(home, "Documents");

        var legacyDatabase = new[]
            {
                Path.Combine(documents, "next", "nextdb.sqlite"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "next", "nextdb.sqlite"),
            }
            .FirstOrDefault(File.Exists);

        var nativeInstruments = Path.Combine(documents, "Native Instruments");
        var collection = Directory.Exists(nativeInstruments)
            ? Directory.EnumerateDirectories(nativeInstruments, "Traktor*")
                .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                .Select(d => Path.Combine(d, "collection.nml"))
                .FirstOrDefault(File.Exists)
            : null;

        return new AppSettings
        {
            LegacyDatabasePath = legacyDatabase,
            CollectionNmlPath = collection,
        };
    }
}
