using System.Collections.Specialized;
using Dapper;
using Microsoft.Data.Sqlite;
using Next.Store.TrackFiles;
using Next.Tracks;

namespace Next.Store.Search;

/// <summary>
/// Full-text index over the track collection, backed by an in-memory SQLite FTS5 table.
/// Rows are keyed by <see cref="TrackFile.DatabaseId"/>. Being in memory, the index is rebuilt on startup and
/// leaves the schema of the (shared) next database untouched.
/// </summary>
public sealed class TrackSearchIndex : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly Lock sync = new();
    private TrackFileCollection? attached;

    public TrackSearchIndex()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        connection.Execute("""
            create virtual table tracks_fts using fts5(
                artist, title, release, comment, tags, key, path,
                tokenize = 'unicode61 remove_diacritics 2'
            );
            """);
    }

    public int Count
    {
        get { lock (sync) return connection.ExecuteScalar<int>("select count(*) from tracks_fts"); }
    }

    public void Rebuild(IEnumerable<TrackFile> trackFiles)
    {
        lock (sync)
        {
            using var transaction = connection.BeginTransaction();
            connection.Execute("delete from tracks_fts", transaction: transaction);
            foreach (var trackFile in trackFiles)
                Insert(trackFile, transaction);
            transaction.Commit();
        }
    }

    public void Upsert(TrackFile trackFile)
    {
        lock (sync)
        {
            using var transaction = connection.BeginTransaction();
            connection.Execute("delete from tracks_fts where rowid = @id", new { id = trackFile.DatabaseId }, transaction);
            Insert(trackFile, transaction);
            transaction.Commit();
        }
    }

    public void Remove(int databaseId)
    {
        lock (sync)
            connection.Execute("delete from tracks_fts where rowid = @id", new { id = databaseId });
    }

    /// <summary>Database ids of matching tracks, best match first. See <see cref="FtsQuery"/> for the syntax.</summary>
    public IReadOnlyList<int> Search(string? query, int limit = 200)
    {
        var ftsQuery = FtsQuery.Build(query);
        if (ftsQuery is null)
            return [];

        lock (sync)
        {
            try
            {
                return connection.Query<int>("""
                    select rowid from tracks_fts
                    where tracks_fts match @ftsQuery
                    order by bm25(tracks_fts, 10.0, 10.0, 5.0, 1.0, 3.0, 2.0, 0.5)
                    limit @limit
                    """, new { ftsQuery, limit }).ToList();
            }
            catch (SqliteException)
            {
                return [];
            }
        }
    }

    /// <summary>Keeps the index in sync with changes to <paramref name="collection"/>.</summary>
    public void Attach(TrackFileCollection collection)
    {
        Detach();
        attached = collection;
        collection.CollectionChanged += OnCollectionChanged;
        Rebuild(collection.Snapshot());
    }

    public void Detach()
    {
        if (attached is not null)
            attached.CollectionChanged -= OnCollectionChanged;
        attached = null;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
            case NotifyCollectionChangedAction.Replace:
                foreach (var trackFile in e.NewItems?.OfType<TrackFile>() ?? [])
                    Upsert(trackFile);
                break;
            case NotifyCollectionChangedAction.Remove:
                foreach (var trackFile in e.OldItems?.OfType<TrackFile>() ?? [])
                    Remove(trackFile.DatabaseId);
                break;
            case NotifyCollectionChangedAction.Reset:
                if (attached is not null)
                    Rebuild(attached.Snapshot());
                break;
        }
    }

    private void Insert(TrackFile trackFile, SqliteTransaction transaction) => connection.Execute("""
        insert into tracks_fts (rowid, artist, title, release, comment, tags, key, path)
        values (@id, @artist, @title, @release, @comment, @tags, @key, @path)
        """,
        new
        {
            id = trackFile.DatabaseId,
            artist = trackFile.Artist,
            title = trackFile.Title,
            release = trackFile.ReleaseTitle,
            comment = trackFile.Comment,
            tags = string.Join(" ", trackFile.Tags.Select(t => $"{t.CategoryName}:{t.Value}")),
            key = trackFile.OpenKeyCode?.Code,
            path = trackFile.Path,
        },
        transaction);

    public void Dispose()
    {
        Detach();
        lock (sync)
            connection.Dispose();
    }
}
