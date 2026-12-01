using System.Windows.Media;

namespace BaddiePlayer;

/// <summary>Maintient la liste des pistes en lecture et la position courante.</summary>
public class PlayQueue
{
    private readonly List<Song> _songs = new();
    public int Index { get; private set; } = -1;
    public Song? Current => Index >= 0 && Index < _songs.Count ? _songs[Index] : null;

    public void AddToEnd(Song s) => _songs.Add(s);
    public void Clear() { _songs.Clear(); Index = -1; }
    public void Load(IEnumerable<Song> songs, int start = 0) { _songs.Clear(); _songs.AddRange(songs); Index = _songs.Count == 0 ? -1 : start; }

    public Song? Next()
    {
        if (_songs.Count == 0) return null;
        Index = (Index + 1) % _songs.Count;
        return Current;
    }

    public Song? Previous()
    {
        if (_songs.Count == 0) return null;
        Index = (Index - 1 + _songs.Count) % _songs.Count;
        return Current;
    }

    public bool IsLast => Index == _songs.Count - 1;
}

/// <summary>Lit les pistes de la file en les diffusant depuis le backend.</summary>
public class MusicPlayer
{
    private readonly MediaPlayer _player = new();
    public PlayQueue Queue { get; } = new();

    public event Action<Song?>? SongChanged;
    public event Action<bool>? PlayingChanged;

    public bool IsPlaying { get; private set; }
    public TimeSpan Position { get => _player.Position; set => _player.Position = value; }
    public TimeSpan? Duration => _player.NaturalDuration.HasTimeSpan ? _player.NaturalDuration.TimeSpan : null;

    public MusicPlayer()
    {
        _player.MediaEnded += (_, _) =>
        {
            if (Queue.IsLast) Stop(); else Open(Queue.Next());
        };
        _player.MediaFailed += (_, e) => { SetPlaying(false); System.Windows.MessageBox.Show("Lecture impossible : " + e.ErrorException?.Message); };
    }

    /// <summary>Remplace la file de lecture et démarre à la position indiquée.</summary>
    public void Play(IEnumerable<Song> playlist, int start = 0)
    {
        Queue.Load(playlist, start);
        Open(Queue.Current);
    }

    public void PlaySong(Song song) => Play(new[] { song });

    public void Resume() { if (Queue.Current == null) return; _player.Play(); SetPlaying(true); }
    public void Pause() { _player.Pause(); SetPlaying(false); }
    public void Stop() { _player.Stop(); SetPlaying(false); }
    public void Next() => Open(Queue.Next());
    public void Previous() => Open(Queue.Previous());

    private void Open(Song? song)
    {
        if (song == null) return;
        _player.Open(new Uri(ApiClient.BaseUri, song.SourceUri));
        _player.Play();
        SetPlaying(true);
        SongChanged?.Invoke(song);
    }

    private void SetPlaying(bool v) { IsPlaying = v; PlayingChanged?.Invoke(v); }
}
