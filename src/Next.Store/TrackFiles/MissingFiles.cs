using Next.Paths;
using Next.Tracks;

namespace Next.Store.TrackFiles;

public static class MissingFiles
{
    public static Task<IReadOnlyList<TrackFile>> FindAsync(
        IEnumerable<TrackFile> trackFiles, IPathResolver resolver, CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<TrackFile>>(() => trackFiles
            .TakeWhile(_ => !cancellationToken.IsCancellationRequested)
            .Where(tf => !resolver.Exists(tf.Path))
            .Order()
            .ToList(), cancellationToken);
}
