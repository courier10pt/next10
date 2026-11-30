using Dapper;

namespace Next.Store.Database;

/// <summary>
/// The schema is identical to the one used by the original (WinForms) next application,
/// so databases can be shared between both.
/// </summary>
internal static class Schema
{
    public static void Ensure(Db db) => db.Run((conn, tx) => conn.Execute("""
        create table if not exists trackfiles (
            id integer not null primary key autoincrement,
            filepath text not null,
            artist text not null,
            title text not null,
            release_name text,
            release_track text,
            comment text,
            comment_datemodified text,
            bpm double,
            rootnote integer,
            dm_tonality text,
            importdate text,
            n100_rootnote real,
            openkeycode text,
            ranking integer,
            unique (filepath)
        );

        create table if not exists tag_category (
            id integer not null primary key autoincrement,
            name text not null,
            exclusive integer not null check (exclusive in (0, 1)),
            unique (name)
        );

        create table if not exists tag_value (
            id integer not null primary key autoincrement,
            category_id integer not null,
            value text not null,
            foreign key (category_id) references tag_category (id) on delete cascade,
            unique (category_id, value)
        );

        create table if not exists trackfile_tags (
            trackfile_id integer not null,
            tag_value_id integer not null,
            foreign key (trackfile_id) references trackfiles (id) on delete cascade,
            foreign key (tag_value_id) references tag_value (id) on delete cascade,
            primary key (trackfile_id, tag_value_id)
        );
        create index if not exists ix_tag_by_trackfile_id on trackfile_tags (trackfile_id);

        create table if not exists trackfile_followups (
            from_id integer not null,
            to_id integer not null,
            rating integer,
            remark text,
            foreign key (from_id) references trackfiles (id) on delete cascade,
            foreign key (to_id) references trackfiles (id) on delete cascade,
            primary key (from_id, to_id)
        );
        create index if not exists ix_trackfile_followups_by_from_id on trackfile_followups (from_id);
        """, transaction: tx));
}
