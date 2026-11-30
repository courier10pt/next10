# next10

Cross-platform rewrite of [next](../next) — a DJ companion for Native Instruments Traktor collections —
on .NET 10 and Avalonia.

## Run

```sh
dotnet run --project src/Next.App            # optionally: -- --settings /path/to/settings.json
dotnet test
```

On first start the settings screen opens with detected locations filled in:

| Setting | Purpose |
| --- | --- |
| Data folder | Holds `nextdb.sqlite` (default `~/.local/share/next10`). |
| Database of the original next application | Copied into the data folder when that has no database yet. The original is never modified. |
| Traktor collection | `collection.nml`, used by *Import Traktor collection* and for playlists. |
| Traktor history folder | Defaults to `History` next to `collection.nml`. |
| Music file locations | Maps the Windows paths stored by Traktor (`M:\music\…`) to local folders, e.g. `M:` → `/mnt/music`. |

Settings are stored in `~/.config/next10/settings.json`.

## Search syntax

Words match prefixes in artist, title, release, comment, tags and key (diacritics and case are ignored).
`"exact phrase"`, and `artist:`, `title:`, `release:`, `comment:`, `tag:`, `key:` and `path:` restrict a term
to a field. An empty search lists the latest imports.

## Projects

| Project | Contents |
| --- | --- |
| `Next.Core` | Tonality (keys, Open Key Notation, N100 keys), tracks, tags, follow-ups, path mappings. No dependencies. |
| `Next.Store` | SQLite database (same schema as the original application), in-memory collection, FTS5 search index, playlists. |
| `Next.Traktor` | Reading `collection.nml` (entries, playlists), importing it, reading history files. |
| `Next.Session` | Cruise sessions: finding compatible next tracks by key, N100 key and tags. |
| `Next.App` | Avalonia UI: search, track details, settings. |

## Differences from the original application

- Track identity remains the original Traktor (Windows) path, so the database stays compatible; files are
  resolved through the path mappings.
- The Lucene index is replaced by an in-memory SQLite FTS5 index, rebuilt at startup.
- Re-importing the collection updates existing tracks in place (keeping their tags and follow-ups). A comment
  that has a modification date (e.g. imported from file tags) is kept; otherwise Traktor's comment is taken.
- Track tags are loaded from the database (the original left this unimplemented) and tag queries work in
  cruise sessions.
