using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Next.Tracks;

namespace Next.Session;

public enum YayNay { Yay = 1, Nay = -1, Dunno = 0 }

/// <summary>A track played during a cruise session.</summary>
public sealed class SessionTrack(TrackFile track)
{
    public TrackFile Track { get; } = track;
    public YayNay YayNay { get; set; }
}

/// <summary>A DJ session: the tracks played so far and the preferences for finding the next one.</summary>
public sealed class CruiseSession : INotifyPropertyChanged
{
    private readonly ObservableCollection<SessionTrack> playlist = [];

    public CruiseSession(TrackFile? startTrack = null)
    {
        Playlist = new ReadOnlyObservableCollection<SessionTrack>(playlist);
        if (startTrack is not null)
        {
            BPM = startTrack.BPM;
            PushMasterTrack(startTrack);
        }
    }

    public ReadOnlyObservableCollection<SessionTrack> Playlist { get; }

    public IReadOnlyList<TrackFile> PlayedTracks => playlist.Select(st => st.Track).ToList();

    public TrackFile? MasterTrack
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>The tempo currently played at.</summary>
    public double BPM
    {
        get;
        set
        {
            if (value > 0)
                SetField(ref field, value);
        }
    } = 100;

    public bool FavorNewTracks { get; set => SetField(ref field, value); }

    /// <summary>Match on keys normalized to 100 BPM (accounting for pitch changes) instead of the original keys.</summary>
    public bool N100 { get; set => SetField(ref field, value); }

    /// <summary>Include the tonal relatives of the neighbouring keys on the circle of fifths.</summary>
    public bool TTNeighbors { get; set => SetField(ref field, value); }

    public bool FavorLikes { get; set => SetField(ref field, value); }

    /// <summary>Only match tracks within 10% of the current tempo.</summary>
    public bool LimitBPMRange { get; set => SetField(ref field, value); }

    /// <summary>Match world music (tracks in a <c>releases-world-music</c> folder) instead of other music.</summary>
    public bool WorldMusic { get; set => SetField(ref field, value); }

    public void PushMasterTrack(TrackFile trackFile)
    {
        if (MasterTrack == trackFile)
            return;

        playlist.Add(new SessionTrack(trackFile));
        MasterTrack = trackFile;
    }

    public bool PlaylistContains(TrackFile trackFile) => playlist.Any(st => st.Track == trackFile);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
