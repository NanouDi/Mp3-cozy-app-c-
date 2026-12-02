using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;

namespace BaddiePlayer;

public enum RepeatMode { Off, One, All }

/// <summary>Contexte de lecture (playlist, album, artiste) : ordre, aléatoire, répétition.</summary>
public class PlayQueue
{
    private List<Song> _original = new();
    private List<Song> _order = new();
    private int _index = -1;

    public bool Shuffle { get; private set; }
    public RepeatMode Repeat { get; set; } = RepeatMode.Off;
    public Song? Current => _index >= 0 && _index < _order.Count ? _order[_index] : null;

    public void Load(IEnumerable<Song> songs, int start = 0)
    {
        _original = songs.ToList();
        if (_original.Count == 0) { _order = new(); _index = -1; return; }
        start = Math.Clamp(start, 0, _original.Count - 1);
        _order = Shuffle ? Shuffled(_original, start) : _original.ToList();
        _index = Shuffle ? 0 : start;
    }

    public void SetShuffle(bool on)
    {
        Shuffle = on;
        var cur = Current;
        if (_original.Count == 0 || cur == null) return;
        _order = on ? Shuffled(_original, _original.IndexOf(cur)) : _original.ToList();
        _index = _order.IndexOf(cur);
    }

    /// <summary>auto = true quand le titre est fini tout seul ; false pour le bouton suivant.</summary>
    public Song? Next(bool auto = false)
    {
        if (_order.Count == 0) return null;
        if (auto && Repeat == RepeatMode.One) return Current;
        if (_index + 1 < _order.Count) _index++;
        else if (Repeat == RepeatMode.All || !auto) _index = 0;
        else return null;
        return Current;
    }

    public Song? Previous()
    {
        if (_order.Count == 0) return null;
        _index = (_index - 1 + _order.Count) % _order.Count;
        return Current;
    }

    private static List<Song> Shuffled(List<Song> songs, int start)
    {
        var first = songs[start];
        var rest = songs.Where((_, i) => i != start).ToList();
        for (int i = rest.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (rest[i], rest[j]) = (rest[j], rest[i]);
        }
        rest.Insert(0, first);
        return rest;
    }
}

/// <summary>File « À suivre » : FIFO. Ajouter = fin de file, « Lire ensuite » = tête de file.</summary>
public class UpNextQueue
{
    private readonly List<Song> _items = new();

    /// <summary>Déclenché à chaque changement, pour rafraîchir l'interface.</summary>
    public event Action? Changed;

    public int Count => _items.Count;
    public IReadOnlyList<Song> Items => _items;

    public void Enqueue(Song s) { _items.Add(s); Changed?.Invoke(); }
    public void PlayNext(Song s) { _items.Insert(0, s); Changed?.Invoke(); }

    public Song? Dequeue()
    {
        if (_items.Count == 0) return null;
        var s = _items[0];
        _items.RemoveAt(0);
        Changed?.Invoke();
        return s;
    }

    public void RemoveAt(int i)
    {
        if (i < 0 || i >= _items.Count) return;
        _items.RemoveAt(i);
        Changed?.Invoke();
    }

    public void Move(int from, int to)
    {
        if (from < 0 || to < 0 || from >= _items.Count || to >= _items.Count || from == to) return;
        var s = _items[from];
        _items.RemoveAt(from);
        _items.Insert(to, s);
        Changed?.Invoke();
    }

    public void Clear() { _items.Clear(); Changed?.Invoke(); }
}

/// <summary>Lecteur : streame les mp3 depuis le backend et choisit le titre suivant.</summary>
public class MusicPlayer
{
    private readonly MediaPlayer _player = new();
    private bool _loaded;
    private bool _fromUpNext;

    public PlayQueue Queue { get; } = new();       // contexte : playlist, album, artiste
    public UpNextQueue UpNext { get; } = new();    // file « À suivre »

    public event Action<Song?>? SongChanged;
    public event Action<bool>? PlayingChanged;

    public bool IsPlaying { get; private set; }
    public bool HasSource => _loaded;
    public TimeSpan Position { get => _player.Position; set => _player.Position = value; }
    public TimeSpan? Duration => _player.NaturalDuration.HasTimeSpan ? _player.NaturalDuration.TimeSpan : null;

    public MusicPlayer()
    {
        _player.MediaEnded += (_, _) => Next(auto: true);
        _player.MediaFailed += (_, e) =>
        {
            SetPlaying(false);
            MessageBox.Show("Lecture impossible : " + e.ErrorException?.Message);
        };
    }

    /// <summary>Lance un contexte (playlist, album, artiste). La file « À suivre » reste en place.</summary>
    public void Play(IEnumerable<Song> songs, int start = 0)
    {
        Queue.Load(songs, start);
        Open(Queue.Current, fromUpNext: false);
    }

    /// <summary>Joue un titre de la file tout de suite.</summary>
    public void PlayFromUpNext(Song s) => Open(s, fromUpNext: true);

    public void ToggleShuffle() => Queue.SetShuffle(!Queue.Shuffle);

    public void CycleRepeat() => Queue.Repeat = (RepeatMode)(((int)Queue.Repeat + 1) % 3);

    public void Resume() { if (!_loaded) return; _player.Play(); SetPlaying(true); }
    public void Pause() { _player.Pause(); SetPlaying(false); }
    public void Stop() { _player.Stop(); SetPlaying(false); }

    /// <summary>auto = true quand le titre est fini ; false pour le bouton suivant.</summary>
    public void Next(bool auto = false)
    {
        // répéter un titre : seulement si on joue le contexte, pas un titre de la file
        if (auto && !_fromUpNext && Queue.Repeat == RepeatMode.One && Queue.Current is { } same)
        {
            Open(same, fromUpNext: false);
            return;
        }

        // 1. la file « À suivre » est prioritaire
        if (UpNext.Count > 0)
        {
            Open(UpNext.Dequeue(), fromUpNext: true);
            return;
        }

        // 2. sinon, la suite du contexte (le contexte reprend là où il s'était arrêté)
        var n = Queue.Next(auto);
        if (n == null) { Stop(); return; }
        Open(n, fromUpNext: false);
    }

    public void Previous() => Open(Queue.Previous(), fromUpNext: false);

    private void Open(Song? song, bool fromUpNext)
    {
        if (song == null) return;
        _fromUpNext = fromUpNext;
        _loaded = true;
        _player.Open(new Uri(ApiClient.BaseUri, song.SourceUri));
        _player.Play();
        SetPlaying(true);
        SongChanged?.Invoke(song);
    }

    private void SetPlaying(bool v) { IsPlaying = v; PlayingChanged?.Invoke(v); }
}