using System.Data;
using Microsoft.Data.Sqlite;

namespace Next.Store.Database;

/// <summary>
/// Owns the SQLite connection to the next database. All access is serialized; an ambient
/// transaction started with <see cref="InTransaction"/> is picked up by nested calls.
/// </summary>
public sealed class Db : IDisposable
{
    public const string DefaultFileName = "nextdb.sqlite";

    private readonly SqliteConnection connection;
    private readonly Lock sync = new();
    private SqliteTransaction? transaction;

    private Db(SqliteConnection connection, string filePath)
    {
        this.connection = connection;
        FilePath = filePath;
    }

    public string FilePath { get; }

    /// <summary>Opens (and creates if needed) the database at <paramref name="filePath"/> and ensures the schema exists.</summary>
    public static Db Open(string filePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        connection.Open();
        var db = new Db(connection, filePath);
        Schema.Ensure(db);
        return db;
    }

    public T Run<T>(Func<IDbConnection, IDbTransaction?, T> action)
    {
        lock (sync)
            return action(connection, transaction);
    }

    public void Run(Action<IDbConnection, IDbTransaction?> action)
    {
        lock (sync)
            action(connection, transaction);
    }

    /// <summary>Runs <paramref name="action"/> in a transaction; nested calls join the outer transaction.</summary>
    public void InTransaction(Action action)
    {
        lock (sync)
        {
            if (transaction is not null)
            {
                action();
                return;
            }

            transaction = connection.BeginTransaction();
            try
            {
                action();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
            finally
            {
                transaction.Dispose();
                transaction = null;
            }
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            transaction?.Dispose();
            connection.Dispose();
        }
    }
}
