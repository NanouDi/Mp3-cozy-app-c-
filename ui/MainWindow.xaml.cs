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

/// <summary>Une ligne de liste : garde la chanson et affiche un libellé personnalisé.</summary>
public record TrackRow(Song Song, string Label)
{
    public override string ToString() => Label;
}

public partial class MainWindow : Window
{
    private readonly ApiClient _api = new();
    private readonly MusicPlayer _player = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly Dictionary<int, BitmapImage> _cds = new();
    private readonly AnimationClock _spin;
    private List<Song> _songs = new();
    private List<PlaylistDto> _playlists = new();
    private List<ArtistDto> _artists = new();
    private List<TrackRow> _playlistRows = new();
    private string? _pickedFile;
    private int _slideDir = 1;
    private int _cdVersion;
    private int _dragFrom = -1;
    private Point _dragStart;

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

        _player.PlayingChanged += p => { if (p) _spin.Controller?.Resume(); else _spin.Controller?.Pause(); };
        _player.UpNext.Changed += ShowQueue;
        ShowQueue();
        ProgressTrack.MouseLeftButtonDown += Progress_Click;
        _timer.Tick += (_, _) => UpdateProgress();
        _timer.Start();
        UpdateModeLabels();

        Loaded += async (_, _) =>
        {
            await RefreshAllAsync();
            await ImportStartupFilesAsync();
        };
    }

    // ---------- écran iPod ----------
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

    private void Progress_Click(object s, MouseButtonEventArgs e)
    {
        if (_player.Duration is not { } d || ProgressTrack.ActualWidth <= 0) return;
        double frac = Math.Clamp(e.GetPosition(ProgressTrack).X / ProgressTrack.ActualWidth, 0, 1);
        _player.Position = TimeSpan.FromSeconds(frac * d.TotalSeconds);
    }

    private void Shuffle_Click(object s, MouseButtonEventArgs e) { _player.ToggleShuffle(); UpdateModeLabels(); }
    private void Repeat_Click(object s, MouseButtonEventArgs e) { _player.CycleRepeat(); UpdateModeLabels(); }

    private void UpdateModeLabels()
    {
        var pink = (Brush)Application.Current.Resources["Pink"];
        bool shuffle = _player.Queue.Shuffle;
        ShuffleText.Text = shuffle ? "SHUFFLE ON" : "SHUFFLE OFF";
        ShuffleText.Foreground = shuffle ? pink : Brushes.Gray;

        var r = _player.Queue.Repeat;
        RepeatText.Text = "REPEAT " + (r == RepeatMode.One ? "ONE" : r == RepeatMode.All ? "ALL" : "OFF");
        RepeatText.Foreground = r == RepeatMode.Off ? Brushes.Gray : pink;
    }

    // ---------- CD : image et glissement ----------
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

    // ---------- navigation ----------
    private void ShowPlayer() { Shell.Visibility = Visibility.Collapsed; PagePlayer.Visibility = Visibility.Visible; }
    private void ShowLibrary() { PagePlayer.Visibility = Visibility.Collapsed; Shell.Visibility = Visibility.Visible; }

    private void ShowPage(Canvas page)
    {
        foreach (var p in new[] { PageMusic, PageArtists, PagePlaylists, PageQueue, PageConvert, PageWeb })
            p.Visibility = p == page ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((Button)sender).Tag;
        ShowLibrary();
        ShowPage(tag switch
        {
            "music" => PageMusic,
            "artists" => PageArtists,
            "playlists" => PagePlaylists,
            "convert" => PageConvert,
            "queue" => PageQueue,
            _ => PageWeb
        });
        _ = RefreshAllAsync();
    }

    private void OpenPlayer_Click(object s, RoutedEventArgs e) => ShowPlayer();
    private void Menu_Click(object s, RoutedEventArgs e) => ShowLibrary();

    // ---------- chargement ----------
    private async Task RefreshAllAsync()
    {
        try
        {
            _songs = await _api.GetSongsAsync() ?? new();
            _playlists = await _api.GetPlaylistsAsync() ?? new();
            _artists = await _api.GetArtistsAsync() ?? new();

            FilterSongs();

            var selPlaylist = (PlaylistList.SelectedItem as PlaylistDto)?.Id;
            PlaylistList.ItemsSource = _playlists;
            if (selPlaylist != null) PlaylistList.SelectedItem = _playlists.FirstOrDefault(p => p.Id == selPlaylist);

            var selArtist = (ArtistList.SelectedItem as ArtistDto)?.Id;
            ArtistList.ItemsSource = _artists;
            if (selArtist != null) ArtistList.SelectedItem = _artists.FirstOrDefault(a => a.Id == selArtist);

            var names = new List<string> { "— aucune playlist —" };
            names.AddRange(_playlists.Select(p => p.Name));
            int keep = WebPlaylist.SelectedIndex;
            WebPlaylist.ItemsSource = names;
            WebPlaylist.SelectedIndex = keep >= 0 && keep < names.Count ? keep : 0;

            ShowPlaylist();
            ShowArtist();
        }
        catch (Exception ex) { Error("Backend injoignable (http://localhost:8080) :\n" + ex.Message); }
    }

    private static void Error(string msg) => MessageBox.Show(msg, "Baddie Player", MessageBoxButton.OK, MessageBoxImage.Warning);

    private static bool IsMp3(string path) => path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);

    private async Task ImportFilesAsync(IEnumerable<string> files)
    {
        try
        {
            foreach (var f in files) await _api.UploadSongAsync(f);
            await RefreshAllAsync();
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    /// <summary>Fichiers mp3 ouverts avec BaddiePlayer (clic droit > Ouvrir avec).</summary>
    private async Task ImportStartupFilesAsync()
    {
        if (App.StartupFiles.Count == 0) return;
        var files = App.StartupFiles.ToArray();
        App.StartupFiles.Clear();
        ShowLibrary();
        ShowPage(PageMusic);
        await ImportFilesAsync(files);
    }

    // ---------- glisser-déposer de fichiers mp3 dans la fenêtre ----------
    private async void Window_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var files = ((string[])e.Data.GetData(DataFormats.FileDrop)!).Where(IsMp3).ToArray();
        if (files.Length == 0) { Error("Dépose des fichiers .mp3."); return; }
        ShowLibrary();
        ShowPage(PageMusic);
        await ImportFilesAsync(files);
    }

    // ---------- ALL MUSIC ----------
    private void SearchBox_TextChanged(object s, TextChangedEventArgs e) => FilterSongs();

    private void FilterSongs()
    {
        var q = SearchBox?.Text.Trim() ?? "";
        IEnumerable<Song> list = _songs;
        if (q.Length > 0)
            list = list.Where(x => Has(x.Title, q) || Has(x.Artist, q) || Has(x.Album, q));
        SongList.ItemsSource = list.ToList();
    }

    private static bool Has(string text, string q) => text.Contains(q, StringComparison.OrdinalIgnoreCase);

    private void SongList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (SongList.SelectedItem is not Song song || SongList.ItemsSource is not List<Song> list) return;
        _player.Play(list, list.IndexOf(song));
        ShowPlayer();
    }

    private async void Import_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "MP3|*.mp3", Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        await ImportFilesAsync(dlg.FileNames);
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

    private async void AddToPlaylist_Click(object s, RoutedEventArgs e)
    {
        if (SongList.SelectedItem is not Song song) { Error("Sélectionne d'abord un titre."); return; }
        await AddSongToPlaylistAsync(song);
    }

    private async Task AddSongToPlaylistAsync(Song song)
    {
        if (_playlists.Count == 0) { Error("Crée d'abord une playlist."); return; }
        var names = string.Join("\n", _playlists.Select((p, i) => $"{i + 1}. {p.Name}"));
        var answer = Microsoft.VisualBasic.Interaction.InputBox($"Numéro de la playlist :\n{names}", "Ajouter à une playlist", "1");
        if (!int.TryParse(answer, out var n) || n < 1 || n > _playlists.Count) return;
        try { await _api.AddToPlaylistAsync(_playlists[n - 1].Id, song.Id); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    // ---------- ARTISTS : chanson et albums de l'artiste ----------
    private void ArtistList_SelectionChanged(object s, SelectionChangedEventArgs e) => ShowArtist();

    private List<Song> SelectedArtistSongs() =>
        ArtistList.SelectedItem is ArtistDto a ? a.Albums.SelectMany(al => al.Songs).ToList() : new();

    private void ShowArtist()
    {
        if (ArtistList.SelectedItem is not ArtistDto a) { ArtistSongs.ItemsSource = null; return; }
        ArtistSongs.ItemsSource = a.Albums
            .SelectMany(al => al.Songs.Select(song => new TrackRow(song, $"{al.Name}  ·  {song.Title}")))
            .ToList();
    }
        // ---------- album / playlist YouTube ----------
    private async void ImportPlaylist_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UrlBox.Text)) { Error("Colle le lien de la playlist ou de l'album."); return; }
        ImportPlaylistButton.IsEnabled = false;
        ImportPlaylistButton.Content = "Téléchargement en cours…";
        try
        {
            var r = await _api.ImportYoutubePlaylistAsync(UrlBox.Text);
            UrlBox.Clear();
            await RefreshAllAsync();
            MessageBox.Show($"Playlist « {r.Name} » : {r.Count} titre(s) importé(s) ✔", "Baddie Player");
        }
        catch (Exception ex) { Error(ex.Message); }
        finally
        {
            ImportPlaylistButton.Content = "Importer toute la playlist / album";
            ImportPlaylistButton.IsEnabled = true;
        }
    }

    // ---------- dossier d'albums : chaque sous-dossier devient une playlist ----------
    private async void ImportFolder_Click(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Choisis le dossier contenant tes albums" };
        if (dlg.ShowDialog() != true) return;
        await ImportFolderAsync(dlg.FolderName);
    }

    private async Task ImportFolderAsync(string root)
    {
        try
        {
            var groups = new List<(string Name, string[] Files)>();

            // des mp3 directement dans le dossier choisi : une playlist à son nom
            var rootFiles = Directory.GetFiles(root, "*.mp3").OrderBy(f => f).ToArray();
            if (rootFiles.Length > 0) groups.Add((Path.GetFileName(root), rootFiles));

            // chaque sous-dossier (album) devient une playlist
            foreach (var dir in Directory.GetDirectories(root).OrderBy(d => d))
            {
                var files = Directory.GetFiles(dir, "*.mp3", SearchOption.AllDirectories).OrderBy(f => f).ToArray();
                if (files.Length > 0) groups.Add((Path.GetFileName(dir), files));
            }

            if (groups.Count == 0) { Error("Aucun mp3 trouvé dans ce dossier."); return; }

            int total = 0;
            foreach (var (name, files) in groups)
            {
                var pl = await _api.CreatePlaylistAsync(name);
                foreach (var f in files)
                {
                    var song = await _api.UploadSongAsync(f);
                    await _api.AddToPlaylistAsync(pl!.Id, song.Id);
                    total++;
                }
            }

            await RefreshAllAsync();
            MessageBox.Show($"{groups.Count} playlist(s), {total} titre(s) importé(s) ✔", "Baddie Player");
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void ArtistList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        var list = SelectedArtistSongs();
        if (list.Count == 0) return;
        _player.Play(list);
        ShowPlayer();
    }

    private void ArtistSongs_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (ArtistSongs.SelectedItem is not TrackRow row) return;
        var list = SelectedArtistSongs();
        _player.Play(list, list.IndexOf(row.Song));
        ShowPlayer();
    }

    private void ArtistPlay_Click(object s, RoutedEventArgs e)
    {
        var list = SelectedArtistSongs();
        if (list.Count == 0) return;
        _player.Play(list);
        ShowPlayer();
    }

    private async void ArtistAddToPlaylist_Click(object s, RoutedEventArgs e)
    {
        if (ArtistSongs.SelectedItem is not TrackRow row) { Error("Sélectionne d'abord un titre."); return; }
        await AddSongToPlaylistAsync(row.Song);
    }

    // ---------- PLAYLIST : voir, retirer, réordonner ----------
    private PlaylistDto? SelectedPlaylist => PlaylistList.SelectedItem as PlaylistDto;

    private void PlaylistList_SelectionChanged(object s, SelectionChangedEventArgs e) => ShowPlaylist();

    private void ShowPlaylist()
    {
        _playlistRows = new();
        if (SelectedPlaylist is { } p)
        {
            int n = 0;
            foreach (var id in p.SongIds)
            {
                var song = _songs.FirstOrDefault(x => x.Id == id);
                if (song == null) continue;
                n++;
                _playlistRows.Add(new TrackRow(song, $"{n}. {song}"));
            }
        }
        PlaylistSongs.ItemsSource = null;
        PlaylistSongs.ItemsSource = _playlistRows;
    }

    private void PlayPlaylistFrom(int index)
    {
        var songs = _playlistRows.Select(r => r.Song).ToList();
        if (songs.Count == 0) return;
        _player.Play(songs, index);
        ShowPlayer();
    }

    private void PlaylistList_DoubleClick(object s, MouseButtonEventArgs e) => PlayPlaylistFrom(0);

    private void PlaylistSongs_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (PlaylistSongs.SelectedIndex >= 0) PlayPlaylistFrom(PlaylistSongs.SelectedIndex);
    }

    private async Task ReorderAsync(int from, int to)
    {
        var p = SelectedPlaylist;
        if (p == null || from == to || from < 0 || to < 0 || from >= p.SongIds.Count || to >= p.SongIds.Count) return;
        try { await _api.ReorderPlaylistAsync(p.Id, from, to); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private async void MoveUp_Click(object s, RoutedEventArgs e)
    {
        int i = PlaylistSongs.SelectedIndex;
        if (i > 0) await ReorderAsync(i, i - 1);
    }

    private async void MoveDown_Click(object s, RoutedEventArgs e)
    {
        int i = PlaylistSongs.SelectedIndex;
        if (i >= 0) await ReorderAsync(i, i + 1);
    }

    private async void RemoveFromPlaylist_Click(object s, RoutedEventArgs e)
    {
        var p = SelectedPlaylist;
        if (p == null || PlaylistSongs.SelectedItem is not TrackRow row) { Error("Sélectionne d'abord un titre."); return; }
        try { await _api.RemoveFromPlaylistAsync(p.Id, row.Song.Id); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    // glisser-déposer pour réordonner la playlist à la souris
    private void PlaylistSongs_PreviewMouseDown(object s, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        var item = ItemsControl.ContainerFromElement(PlaylistSongs, e.OriginalSource as DependencyObject) as ListBoxItem;
        _dragFrom = item == null ? -1 : PlaylistSongs.ItemContainerGenerator.IndexFromContainer(item);
    }

    private void PlaylistSongs_PreviewMouseMove(object s, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragFrom < 0) return;
        var pos = e.GetPosition(null);
        if (Math.Abs(pos.X - _dragStart.X) < 6 && Math.Abs(pos.Y - _dragStart.Y) < 6) return;
        int from = _dragFrom;
        _dragFrom = -1;
        DragDrop.DoDragDrop(PlaylistSongs, new DataObject("reorder", from), DragDropEffects.Move);
    }

    private async void PlaylistSongs_Drop(object s, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("reorder")) return;
        e.Handled = true;
        int from = (int)e.Data.GetData("reorder")!;
        var item = ItemsControl.ContainerFromElement(PlaylistSongs, e.OriginalSource as DependencyObject) as ListBoxItem;
        int to = item == null ? _playlistRows.Count - 1 : PlaylistSongs.ItemContainerGenerator.IndexFromContainer(item);
        await ReorderAsync(from, to);
    }

    private async void CreatePlaylist_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NewPlaylistName.Text)) return;
        try { await _api.CreatePlaylistAsync(NewPlaylistName.Text); NewPlaylistName.Clear(); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private async void DeletePlaylist_Click(object s, RoutedEventArgs e)
    {
        if (SelectedPlaylist is not { } p) return;
        try { await _api.DeletePlaylistAsync(p.Id); await RefreshAllAsync(); }
        catch (Exception ex) { Error(ex.Message); }
    }

    // ---------- lecteur iPod : molette ----------
    private void PlayPause_Click(object s, RoutedEventArgs e)
    {
        if (_player.IsPlaying) _player.Pause();
        else if (_player.HasSource) _player.Resume();
        else if (_player.UpNext.Count > 0) _player.Next();
        else if (_songs.Count > 0) _player.Play(_songs);
    }

    // ---------- file « À suivre » ----------
    private void ShowQueue()
    {
        var rows = _player.UpNext.Items.Select((song, i) => new TrackRow(song, $"{i + 1}. {song}")).ToList();
        QueueList.ItemsSource = null;
        QueueList.ItemsSource = rows;
        QueueCount.Text = rows.Count == 0 ? "La file est vide" : $"{rows.Count} titre(s) en file";
    }

    private void QueueList_DoubleClick(object s, MouseButtonEventArgs e)
    {
        int i = QueueList.SelectedIndex;
        if (i < 0 || i >= _player.UpNext.Count) return;
        var song = _player.UpNext.Items[i];
        _player.UpNext.RemoveAt(i);
        _player.PlayFromUpNext(song);
        ShowPlayer();
    }

    private void QueueUp_Click(object s, RoutedEventArgs e) => MoveQueue(-1);
    private void QueueDown_Click(object s, RoutedEventArgs e) => MoveQueue(1);

    private void MoveQueue(int delta)
    {
        int i = QueueList.SelectedIndex;
        if (i < 0 || i + delta < 0 || i + delta >= _player.UpNext.Count) return;
        _player.UpNext.Move(i, i + delta);
        QueueList.SelectedIndex = i + delta;
    }

    private void QueueRemove_Click(object s, RoutedEventArgs e) => _player.UpNext.RemoveAt(QueueList.SelectedIndex);
    private void QueueClear_Click(object s, RoutedEventArgs e) => _player.UpNext.Clear();

    // ---------- clic droit : sélectionner l'élément visé ----------
    private void SelectOnRightClick(object s, MouseButtonEventArgs e)
    {
        var list = (ListBox)s;
        if (ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListBoxItem item)
            item.IsSelected = true;
    }

    private static Song? SongFromMenu(object sender)
    {
        var list = ((sender as MenuItem)?.Parent as ContextMenu)?.PlacementTarget as ListBox;
        return list?.SelectedItem switch
        {
            Song song => song,
            TrackRow row => row.Song,
            _ => null
        };
    }

    private void PlayNext_Click(object s, RoutedEventArgs e)
    {
        if (SongFromMenu(s) is { } song) _player.UpNext.PlayNext(song);
    }

    private void AddQueue_Click(object s, RoutedEventArgs e)
    {
        if (SongFromMenu(s) is { } song) _player.UpNext.Enqueue(song);
    }

    private void Next_Click(object s, RoutedEventArgs e) { _slideDir = 1; _player.Next(); }
    private void Prev_Click(object s, RoutedEventArgs e) { _slideDir = -1; _player.Previous(); }

    // ---------- convertisseur ----------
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

    // ---------- téléchargement web ----------
    private async void Web_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UrlBox.Text)) { Error("Colle un lien."); return; }
        var format = ((ComboBoxItem)WebFormat.SelectedItem).Content.ToString()!;
        await RunAndSaveAsync(WebButton, () => _api.DownloadFromWebAsync(UrlBox.Text, format), format);
    }

    /// <summary>Télécharge en mp3, ajoute à la bibliothèque, puis à la playlist choisie si besoin.</summary>
    private async void WebImport_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UrlBox.Text)) { Error("Colle un lien."); return; }
        var format = ((ComboBoxItem)WebFormat.SelectedItem).Content.ToString()!;
        if (format != "mp3") { Error("Pour ajouter à l'app, choisis mp3."); return; }

        int playlistIndex = WebPlaylist.SelectedIndex;
        WebImportButton.IsEnabled = false;
        WebImportButton.Content = "Patiente…";
        try
        {
            var song = await _api.DownloadAndImportAsync(UrlBox.Text);
            if (playlistIndex > 0 && playlistIndex - 1 < _playlists.Count)
                await _api.AddToPlaylistAsync(_playlists[playlistIndex - 1].Id, song.Id);
            UrlBox.Clear();
            await RefreshAllAsync();
            MessageBox.Show($"« {song.Title} » ajouté ✔", "Baddie Player");
        }
        catch (Exception ex) { Error(ex.Message); }
        finally
        {
            WebImportButton.Content = "Ajouter à l'app";
            WebImportButton.IsEnabled = true;
        }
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
