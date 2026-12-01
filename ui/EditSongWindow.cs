using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BaddiePlayer;

/// <summary>Permet de modifier les métadonnées et le visuel de CD d’une chanson.</summary>
public class EditSongWindow : Window
{
    private readonly TextBox _title, _artist, _album;
    private readonly ComboBox _cd;

    public string SongTitle => _title.Text.Trim();
    public string Artist => _artist.Text.Trim();
    public string Album => _album.Text.Trim();
    public int Cd => _cd.SelectedIndex + 1;

    public EditSongWindow(Song song)
    {
        Title = "Modifier les infos";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (Brush)Application.Current.Resources["Maroon"];

        var font = (FontFamily)Application.Current.Resources["Pixel"];
        var white = (Brush)Application.Current.Resources["White"];
        var root = new StackPanel { Margin = new Thickness(24) };

        _title = Field(root, "Titre", song.Title, font, white);
        _artist = Field(root, "Artiste", song.Artist, font, white);
        _album = Field(root, "Album", song.Album, font, white);

        root.Children.Add(Label("CD (1 à 6)", font, white));
        _cd = new ComboBox
        {
            ItemsSource = Enumerable.Range(1, 6).ToList(),
            SelectedIndex = Math.Clamp(song.Cd, 1, 6) - 1,
            FontFamily = font, FontSize = 16, Height = 40, Margin = new Thickness(0, 0, 0, 22)
        };
        root.Children.Add(_cd);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var style = (Style)Application.Current.Resources["MaroonButton"];
        var pink = (Brush)Application.Current.Resources["Pink"];
        var save = new Button { Content = "Enregistrer", Width = 180, Height = 56, FontSize = 14, Style = style, Background = pink, IsDefault = true, Margin = new Thickness(0, 0, 12, 0) };
        var cancel = new Button { Content = "Annuler", Width = 140, Height = 56, FontSize = 14, Style = style, Background = pink, IsCancel = true };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_title.Text)) { MessageBox.Show("Le titre ne peut pas être vide."); return; }
            DialogResult = true;
        };
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        root.Children.Add(buttons);

        Content = root;
    }

    private static TextBlock Label(string text, FontFamily font, Brush white) =>
        new() { Text = text, FontFamily = font, FontSize = 14, Foreground = white, Margin = new Thickness(0, 0, 0, 6) };

    private static TextBox Field(Panel parent, string label, string value, FontFamily font, Brush white)
    {
        parent.Children.Add(Label(label, font, white));
        var box = new TextBox
        {
            Text = value, FontFamily = font, FontSize = 16, Height = 40,
            VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(8, 0, 8, 0),
            Margin = new Thickness(0, 0, 0, 14)
        };
        parent.Children.Add(box);
        return box;
    }
}
