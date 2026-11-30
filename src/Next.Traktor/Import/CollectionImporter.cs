using Next.Store.TrackFiles;
using Next.Traktor.Nml;
using Next.Tracks;

namespace Next.Traktor.Import;

public sealed record ImportProgress(int Processed, int? Total, string Message);

public sealed record ImportReport(
    UpsertSummary Tracks,
    int SkippedFactoryContent,
    int SkippedMissingKey,
    IReadOnlyList<string> Errors,
    int Playlists)
{
    public override string ToString() =>
        $"{Tracks.Added} added, {Tracks.Updated} updated, {Tracks.Unchanged} unchanged; " +
        $"skipped {SkippedFactoryContent} factory and {SkippedMissingKey} keyless tracks; " +
        $"{Errors.Count} errors; {Playlists} playlists";
}

/// <summary>Imports a Traktor collection.nml into the next database.</summary>
public sealed class CollectionImporter(TrackFileDataContext context)
{
    public int BatchSize { get; init; } = 500;

    public Task<ImportReport> ImportAsync(string nmlPath, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default) =>
        Task.Run(() => Import(nmlPath, progress, cancellationToken), cancellationToken);

    public ImportReport Import(string nmlPath, IProgress<ImportProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var total = CollectionReader.ReadEntryCount(nmlPath);
        progress?.Report(new(0, total, $"Reading {nmlPath}"));

        int processed = 0, factory = 0, keyless = 0;
        int added = 0, updated = 0, unchanged = 0, skipped = 0;
        var errors = new List<string>();
        var batch = new List<TrackFile>(BatchSize);

        void Flush()
        {
            if (batch.Count == 0) return;
            var summary = context.TrackFiles.UpsertMany(batch);
            added += summary.Added;
            updated += summary.Updated;
            unchanged += summary.Unchanged;
            skipped += summary.Skipped;
            batch.Clear();
            progress?.Report(new(processed, total, $"Imported {processed} entries"));
        }

        foreach (var result in CollectionReader.Read(nmlPath))
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed++;

            switch (result.Status)
            {
                case EntryReadStatus.Ok:
                    batch.Add(result.Entry!.ToTrackFile());
                    if (batch.Count >= BatchSize) Flush();
                    break;
                case EntryReadStatus.SkippedFactoryContent:
                    factory++;
                    break;
                case EntryReadStatus.SkippedMissingKey:
                    keyless++;
                    break;
                default:
                    errors.Add(result.Message ?? $"Failed to read entry #{result.Index}");
                    break;
            }
        }
        Flush();

        progress?.Report(new(processed, total, "Reading playlists"));
        var playlists = PlaylistReader.Read(nmlPath, context.TrackFiles.GetByPath);
        context.Playlists.ReplaceAll(playlists);

        var report = new ImportReport(new UpsertSummary(added, updated, unchanged, skipped), factory, keyless, errors, playlists.Count);
        progress?.Report(new(processed, total, $"Import complete: {report}"));
        return report;
    }
}
