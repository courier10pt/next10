namespace Next.Store.Database;

public static class DatabaseBootstrap
{
    /// <summary>
    /// Returns the path of the database in <paramref name="dataFolder"/>. When it does not exist yet and
    /// <paramref name="legacyDatabasePath"/> points to an existing database, that database is copied first.
    /// The legacy database itself is never modified.
    /// </summary>
    public static (string DatabasePath, bool CopiedFromLegacy) Prepare(string dataFolder, string? legacyDatabasePath)
    {
        var databasePath = Path.Combine(dataFolder, Db.DefaultFileName);
        if (IsSameFile(databasePath, legacyDatabasePath))
            throw new InvalidOperationException(
                $"The data folder contains the legacy database {legacyDatabasePath}, which must not be modified. Choose another data folder.");

        Directory.CreateDirectory(dataFolder);

        if (File.Exists(databasePath))
            return (databasePath, false);

        if (!string.IsNullOrWhiteSpace(legacyDatabasePath) && File.Exists(legacyDatabasePath))
        {
            File.Copy(legacyDatabasePath, databasePath);
            return (databasePath, true);
        }

        return (databasePath, false);
    }

    public static bool IsSameFile(string path, string? otherPath)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(otherPath))
            return false;

        static string Normalize(string p)
        {
            var full = Path.GetFullPath(p);
            return File.Exists(full) && new FileInfo(full).ResolveLinkTarget(returnFinalTarget: true) is { } target
                ? target.FullName
                : full;
        }

        return string.Equals(Normalize(path), Normalize(otherPath),
            OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }
}
