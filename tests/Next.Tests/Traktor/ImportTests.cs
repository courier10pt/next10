using Next.Store.Database;
using Next.Store.TrackFiles;
using Next.Traktor.Import;

namespace Next.Tests.Traktor;

public sealed class ImportTests : IDisposable
{
    private readonly TempDirectory temp = new();

    public void Dispose() => temp.Dispose();

    private TrackFileDataContext Load() => TrackFileDataContext.Load(temp.File(Db.DefaultFileName));

    [Fact]
    public void ImportsAndReimportsIdempotently()
    {
        using (var context = Load())
        {
            var progress = new List<ImportProgress>();
            var report = new CollectionImporter(context).Import(TestFiles.MiniCollection, new Progress(progress.Add));
            Assert.Equal(34, report.Tracks.Added);
            Assert.Empty(report.Errors);
            Assert.Equal(34, progress.Last().Processed);
        }

        using (var context = Load())
        {
            Assert.Equal(34, context.TrackFiles.Count);
            var report = new CollectionImporter(context).Import(TestFiles.MiniCollection);
            Assert.Equal(new UpsertSummary(0, 0, 34, 0), report.Tracks);
        }
    }

    [Fact]
    public void ReimportUpdatesChangedMetadataButKeepsDeliberateComments()
    {
        var anotherDayPath = @"M:\music\releases\4-hero---creating-patterns\05---4-hero---another-day.flac";
        var shellPath = @"M:\music\releases\abdulla-rashim---a-shell-of-speed\02---abdulla-rashim---a-shell-of-speed.flac";

        using (var context = Load())
        {
            new CollectionImporter(context).Import(TestFiles.MiniCollection);
            var shell = context.TrackFiles.GetByPath(shellPath)!;
            context.Stores.TrackFiles.UpdateComment(shell.DatabaseId, "from file tags", new DateTime(2023, 1, 1));
        }

        var modified = temp.WriteFile("collection.nml", File.ReadAllText(TestFiles.MiniCollection)
            .Replace("BPM=\"150.434006\"", "BPM=\"151.000000\"")
            .Replace("COMMENT=\" \"", "COMMENT=\"changed in traktor\""));

        using (var context = Load())
        {
            var report = new CollectionImporter(context).Import(modified);
            Assert.True(report.Tracks.Updated >= 1);
        }

        using (var context = Load())
        {
            Assert.Equal(151.0, context.TrackFiles.GetByPath(anotherDayPath)!.BPM);
            Assert.Equal("from file tags", context.TrackFiles.GetByPath(shellPath)!.Comment);
        }
    }

    private sealed class Progress(Action<ImportProgress> report) : IProgress<ImportProgress>
    {
        public void Report(ImportProgress value) => report(value);
    }
}
