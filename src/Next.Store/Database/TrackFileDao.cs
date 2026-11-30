using Dapper;

namespace Next.Store.Database;

public sealed class TrackFileDao(Db db)
{
    private const string Columns = """
        filepath, artist, title, release_name, release_track, comment, comment_datemodified,
        bpm, rootnote, dm_tonality, importdate, n100_rootnote, openkeycode, ranking
        """;

    public List<TrackFileDto> GetAll() =>
        db.Run((c, t) => c.Query<TrackFileDto>("select * from trackfiles", transaction: t).ToList());

    public TrackFileDto? Get(int id) =>
        db.Run((c, t) => c.QueryFirstOrDefault<TrackFileDto>("select * from trackfiles where id = @id", new { id }, t));

    public TrackFileDto? Get(string filepath) =>
        db.Run((c, t) => c.QueryFirstOrDefault<TrackFileDto>("select * from trackfiles where filepath = @filepath", new { filepath }, t));

    public int Insert(TrackFileDto dto) => db.Run((c, t) => c.ExecuteScalar<int>($"""
        insert into trackfiles ({Columns})
        values (@filepath, @artist, @title, @release_name, @release_track, @comment, @comment_datemodified,
                @bpm, @rootnote, @dm_tonality, @importdate, @n100_rootnote, @openkeycode, @ranking)
        returning id
        """, dto, t));

    public void Update(TrackFileDto dto) => db.Run((c, t) => c.Execute("""
        update trackfiles set
            filepath = @filepath,
            artist = @artist,
            title = @title,
            release_name = @release_name,
            release_track = @release_track,
            comment = @comment,
            comment_datemodified = @comment_datemodified,
            bpm = @bpm,
            rootnote = @rootnote,
            dm_tonality = @dm_tonality,
            importdate = @importdate,
            n100_rootnote = @n100_rootnote,
            openkeycode = @openkeycode,
            ranking = @ranking
        where id = @id
        """, dto, t));

    public void UpdateComment(int id, string? comment, DateTime? dateModified) => db.Run((c, t) => c.Execute("""
        update trackfiles set comment = @comment, comment_datemodified = @dateModified where id = @id
        """, new { id, comment, dateModified = DbDates.ToDb(dateModified) }, t));

    public void Delete(int id) =>
        db.Run((c, t) => c.Execute("delete from trackfiles where id = @id", new { id }, t));

    public void Truncate() => db.Run((c, t) => c.Execute("delete from trackfiles", transaction: t));
}
