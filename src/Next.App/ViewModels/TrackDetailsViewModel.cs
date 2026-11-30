using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Next.App.Services;
using Next.Store.Database;
using Next.Tracks;

namespace Next.App.ViewModels;

public sealed record DetailField(string Label, string Value);

public sealed record FollowUpRow(TrackFile To, string Rating, string Remark)
{
    public string Description => To.ArtistTitle;
}

public sealed record PlayRow(string PlayedAt, string Session, string Deck);

public partial class TrackDetailsViewModel : ViewModelBase
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly Action back;
    private readonly Action<TrackFile> openTrack;

    public TrackDetailsViewModel(TrackFile track, LibrarySession library, Action back, Action<TrackFile> openTrack)
    {
        this.back = back;
        this.openTrack = openTrack;
        Track = track;

        var resolvedPath = library.PathResolver.Resolve(track.Path);
        FileExists = File.Exists(resolvedPath);

        Fields =
        [
            new("Artist", track.Artist),
            new("Title", track.Title),
            new("Release", string.IsNullOrEmpty(track.ReleaseTrackId) ? track.ReleaseTitle ?? "" : $"{track.ReleaseTitle} (#{track.ReleaseTrackId})"),
            new("Tempo", Format.Bpm(track.BPM)),
            new("Traktor key", Format.Key(track.Key)),
            new("N100 key", Format.N100Key(track.N100Key)),
            new("Ranking", Format.Stars(track.Ranking)),
            new("Imported", Format.Date(track.ImportDate)),
            new("Comment", track.Comment ?? ""),
            new("Comment modified", Format.DateTime(track.CommentDateModified)),
            new("File type", track.FileType.ToString()),
            new("Original path", track.Path),
            new("Local path", resolvedPath),
            new("File", FileExists ? "✔ found" : "⚠ not found (check the path mappings in the settings)"),
            new("Database id", track.DatabaseId.ToString()),
        ];

        Tags = track.Tags.Select(t => t.ToString()).ToList();
        FollowUps = track.FollowUps.Select(f => new FollowUpRow(f.To, f.Rating.ToString(), f.Remark)).ToList();
        Playlists = library.PlaylistsContaining(track).Select(p => p.Path).ToList();
        Plays = library.HistoryOf(track)
            .Select(p => new PlayRow(Format.DateTime(p.PlayedAt), p.SessionName, p.Deck is int deck ? $"Deck {(char)('A' + deck)}" : ""))
            .ToList();
        Json = JsonSerializer.Serialize(TrackFileDto.From(track), JsonOptions);
    }

    public TrackFile Track { get; }
    public string Heading => Track.ArtistTitle;
    public string SubHeading => string.Join(" · ", new[] { Track.ReleaseTitle, Track.OpenKeyCode?.Code, Format.Bpm(Track.BPM) }.Where(s => !string.IsNullOrEmpty(s)));
    public bool FileExists { get; }
    public IReadOnlyList<DetailField> Fields { get; }
    public IReadOnlyList<string> Tags { get; }
    public bool HasTags => Tags.Count > 0;
    public IReadOnlyList<FollowUpRow> FollowUps { get; }
    public bool HasFollowUps => FollowUps.Count > 0;
    public IReadOnlyList<string> Playlists { get; }
    public bool HasPlaylists => Playlists.Count > 0;
    public IReadOnlyList<PlayRow> Plays { get; }
    public bool HasPlays => Plays.Count > 0;
    public string PlaysHeading => $"Played in Traktor history ({Plays.Count})";
    public string PlaylistsHeading => $"In playlists ({Playlists.Count})";
    public string Json { get; }

    [ObservableProperty]
    public partial bool ShowJson { get; set; }

    [RelayCommand]
    private void Back() => back();

    [RelayCommand]
    private void OpenFollowUp(FollowUpRow row) => openTrack(row.To);
}
