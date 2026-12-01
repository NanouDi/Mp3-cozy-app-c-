using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BaddiePlayer;

/// <summary>Coordonne l’interface de la bibliothèque, du lecteur et des outils multimédias.</summary>
public partial class MainWindow : Window
{
    private readonly ApiClient _api = new();
    private readonly MusicPlayer _player = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly Dictionary<int, BitmapImage> _cds = new();
    private readonly AnimationClock _spin;
    private List<Song> _songs = new();
    private List<PlaylistDto> _playlists = new();
    private string? _pickedFile;
    private int _slideDir = 1;
    private int _cdVersion;

    private static readonly string[] Formats = { "pdf", "epub", "docx", "pptx" };

    public MainWindow()
    {
        InitializeComponent();
        FromFormat.ItemsSource = Formats;
        ToFormat.ItemsSource = Formats;
        FromFormat.SelectedIndex = 0;
        ToFormat.SelectedIndex = 1;

        var spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(9)) { RepeatBehavior = RepeatBehavior.Forever };
        _spin = spin.CreateClock();
        CdRotate.ApplyAnimationClock(RotateTransform.AngleProperty, _spin);
        _spin.Controller?.Pause();

        _player.SongChanged += s =>
        {
            ScreenTitle.Text = s?.Title ?? "";
            ScreenArtist.Text = s?.Artist ?? "";
            MiniBar.Content = s == null ? "♪  Ouvrir le lecteur" : "♪  " + s;
            ChangeCd(s);
        };
        _player.PlayingChanged += p =>
        {
            if (p) _spin.Controller?.Resume(); else _spin.Controller?.Pause();
        };

        ProgressTrack.MouseLeftButtonDown += Progress_Click;
        _timer.Tick += (_, _) => UpdateProgress();
        _timer.Start();

        Loaded += async (_, _) => await RefreshAllAsync();
        Closed += (_, _) => _timer.Stop();
    }

    /// <summary>Actualise la durée et la progression visibles dans l’écran du lecteur.</summary>
    private void UpdateProgress()
    {
        if (_player.Duration is not { } d || d.TotalSeconds <= 0)
        {
            ProgressFill.Width = 0;
            ScreenTime.Text = "0:00 / 0:00";
            return;
        }
        double frac = Math.Clamp(_player.Position.TotalSeconds / d.TotalSeconds, 0, 1);
        ProgressFill.Width = ProgressTrack.ActualWidth * frac;
        ScreenTime.Text = $"{Fmt(_player.Position)} / {Fmt(d)}";
    }

    private static string Fmt(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    /// <summary>Clic sur la barre : saute à l'endroit cliqué.</summary>
    private void Progress_Click(object s, MouseButtonEventArgs e)
    {
        if (_player.Duration is not { } d || ProgressTrack.ActualWidth <= 0) return;
        double frac = Math.Clamp(e.GetPosition(ProgressTrack).X / ProgressTrack.ActualWidth, 0, 1);
        _player.Position = TimeSpan.FromSeconds(frac * d.TotalSeconds);
    }

    private BitmapImage CdSource(int n)
    {
        n = ((n - 1) % 6 + 6) % 6 + 1;
        if (!_cds.TryGetValue(n, out var img))
        {
            img = new BitmapImage(new Uri($"pack://application:,,,/Assets/cd/{n}.png"));
            _cds[n] = img;
        }
        return img;
    }

    /// <summary>Anime la transition entre le CD affiché et celui de la nouvelle chanson.</summary>
    private void ChangeCd(Song? song)
    {
        if (song == null) return;
        var newSrc = CdSource(song.Cd);
        int dir = _slideDir;
        _slideDir = 1;
        int version = ++_cdVersion;

        void SlideIn()
        {
            CdImage.Source = newSrc;
            CdShift.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(dir * 220, 0, TimeSpan.FromMilliseconds(420))
                {
                    EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 }
                });
        }

        if (CdImage.Source == null) { SlideIn(); return; }

        var outAnim = new DoubleAnimation(0, -dir * 220, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        outAnim.Completed += (_, _) => { if (version == _cdVersion) SlideIn(); };
        CdShift.BeginAnimation(TranslateTransform.XProperty, outAnim);
    }

    /// <summary>Affiche la page correspondant à l’élément sélectionné dans la navigation.</summary>
    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((Button)sender).Tag;
        ShowLibrary();
        PageMusic.Visibility = tag == "music" ? Visibility.Visible : Visibility.Collapsed;
        PageArtists.Visibility = tag == "artists" ? Visibility.Visible : Visibility.Collapsed;
        PagePlaylists.Visibility = tag == "playlists" ? Visibility.Visible : Visibility.Collapsed;
        PageConvert.Visibility = tag == "convert" ? Visibility.Visible : Visibility.Collapsed;
        PageWeb.Visibility = tag == "web" ? Visibility.Visible : Visibility.Collapsed;
        _ = RefreshAllAsync();
    }

    private async Task RefreshAllAsync()
    {
        try
        {
            _songs = await _api.GetSongsAsync() ?? new();
            _playlists = await _api.GetPlaylistsAsync() ?? new();
            SongList.ItemsSource = _songs;
            PlaylistList.ItemsSource = _playlists;
            ArtistList.ItemsSource = await _api.GetArtistsAsync();
        }
        catch (Exception ex) { Error("Backend injoignable (http://localhost:8080) :\n" + ex.Message); }
    }

    private static void Error(string msg) => MessageBox.Show(msg, "Baddie Player", MessageBoxButton.OK, MessageBoxImage.Warning);

    /// <summary>Démarre la lecture de la chanson sélectionnée dans la bibliothèque.</summary>
    private void SongList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (SongList.SelectedIndex < 0) return;
        _player.Play(_songs, SongList.SelectedIndex);
        ShowPlayer();
    }

    private void ArtistList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (ArtistList.SelectedItem is not ArtistDto a) return;
        _player.Play(a.Albums.SelectMany(al => al.Songs).ToList());
        ShowPlayer();
    }

    private async void Import_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "MP3|*.mp3", Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        try { foreach (var f in dlg.FileNames) await _api.UploadSongAsync(f); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private async void EditSong_Click(object s, RoutedEventArgs e)
    {
        if (SongList.SelectedItem is not Song song) { Error("Sélectionne d'abord un titre."); return; }
        var dlg = new EditSongWindow(song) { Owner = this };
        if (dlg.ShowDialog() != true) return;
        try
        {
            await _api.UpdateSongAsync(song.Id, dlg.SongTitle, dlg.Artist, dlg.Album, dlg.Cd);
            await RefreshAllAsync();
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    /// <summary>Crée une playlist à partir du nom saisi et actualise les données affichées.</summary>
    private async void CreatePlaylist_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NewPlaylistName.Text)) return;
        try { await _api.CreatePlaylistAsync(NewPlaylistName.Text); NewPlaylistName.Clear(); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private async void DeletePlaylist_Click(object s, RoutedEventArgs e)
    {
        if (PlaylistList.SelectedItem is not PlaylistDto p) return;
        try { await _api.DeletePlaylistAsync(p.Id); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void PlaylistList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (PlaylistList.SelectedItem is not PlaylistDto p) return;
        var songs = p.SongIds.Select(id => _songs.FirstOrDefault(x => x.Id == id)).OfType<Song>().ToList();
        if (songs.Count == 0) return;
        _player.Play(songs);
        ShowPlayer();
    }

    private async void AddToPlaylist_Click(object s, RoutedEventArgs e)
    {
        if (SongList.SelectedItem is not Song song) { Error("Sélectionne d'abord un titre."); return; }
        if (_playlists.Count == 0) { Error("Crée d'abord une playlist."); return; }
        var names = string.Join("\n", _playlists.Select((p, i) => $"{i + 1}. {p.Name}"));
        var answer = Microsoft.VisualBasic.Interaction.InputBox($"Numéro de la playlist :\n{names}", "Ajouter à une playlist", "1");
        if (!int.TryParse(answer, out var n) || n < 1 || n > _playlists.Count) return;
        try { await _api.AddToPlaylistAsync(_playlists[n - 1].Id, song.Id); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void ShowPlayer() { Shell.Visibility = Visibility.Collapsed; PagePlayer.Visibility = Visibility.Visible; }
    private void ShowLibrary() { PagePlayer.Visibility = Visibility.Collapsed; Shell.Visibility = Visibility.Visible; }
    private void OpenPlayer_Click(object s, RoutedEventArgs e) => ShowPlayer();
    private void Menu_Click(object s, RoutedEventArgs e) => ShowLibrary();

    private void PlayPause_Click(object s, RoutedEventArgs e)
    {
        if (_player.IsPlaying) _player.Pause();
        else if (_player.Queue.Current == null && _songs.Count > 0) _player.Play(_songs);
        else _player.Resume();
    }
    private void Next_Click(object s, RoutedEventArgs e) { _slideDir = 1; _player.Next(); }
    private void Prev_Click(object s, RoutedEventArgs e) { _slideDir = -1; _player.Previous(); }

    /// <summary>Ouvre un document et adapte le format source à son extension.</summary>
    private void PickFile_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Documents|*.pdf;*.epub;*.docx;*.pptx" };
        if (dlg.ShowDialog() != true) return;
        _pickedFile = dlg.FileName;
        PickButton.Content = Path.GetFileName(_pickedFile);
        var ext = Path.GetExtension(_pickedFile).TrimStart('.').ToLowerInvariant();
        if (Formats.Contains(ext)) FromFormat.SelectedItem = ext;
    }

    private async void Convert_Click(object s, RoutedEventArgs e)
    {
        if (_pickedFile == null) { Error("Choisis un fichier."); return; }
        var from = (string)FromFormat.SelectedItem; var to = (string)ToFormat.SelectedItem;
        await RunAndSaveAsync(ConvertButton, () => _api.ConvertAsync(_pickedFile, from, to), to);
    }

    /// <summary>Lance le téléchargement du média dans le format sélectionné.</summary>
    private async void Web_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UrlBox.Text)) { Error("Colle un lien."); return; }
        var format = ((ComboBoxItem)WebFormat.SelectedItem).Content.ToString()!;
        await RunAndSaveAsync(WebButton, () => _api.DownloadFromWebAsync(UrlBox.Text, format), format);
    }

    private async Task RunAndSaveAsync(Button button, Func<Task<(byte[] Data, string Name)>> work, string ext)
    {
        var label = button.Content; button.IsEnabled = false; button.Content = "Patiente…";
        try
        {
            var (data, name) = await work();
            var dlg = new SaveFileDialog { FileName = name, Filter = $"{ext}|*.{ext}" };
            if (dlg.ShowDialog() == true) { await File.WriteAllBytesAsync(dlg.FileName, data); MessageBox.Show("Fichier enregistré ✔"); }
        }
        catch (Exception ex) { Error(ex.Message); }
        finally { button.Content = label; button.IsEnabled = true; }
    }
}