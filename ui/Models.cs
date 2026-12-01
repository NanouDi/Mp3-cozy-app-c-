namespace BaddiePlayer;

/// <summary>Représente une piste audio et ses métadonnées telles que fournies par le backend.</summary>
public record Song(Guid Id, string Title, string Artist, string Album, string SourceUri, int DurationSec, int Cd)
{
    public override string ToString() => $"{Title} — {Artist}";
}

/// <summary>Regroupe les pistes d’un album pour l’affichage de la bibliothèque.</summary>
public record AlbumDto(Guid Id, string Name, string ArtistName, int NumberOfSongs, List<Song> Songs);

/// <summary>Regroupe les albums et les pistes d’un artiste.</summary>
public record ArtistDto(Guid Id, string Name, int NumberOfSongs, int NumberOfAlbums, List<AlbumDto> Albums)
{
    public override string ToString() => $"{Name}  ({NumberOfSongs} titres, {NumberOfAlbums} albums)";
}

/// <summary>Modèle de playlist échangé avec le backend.</summary>
public class PlaylistDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public List<Guid> SongIds { get; set; } = new();
    public override string ToString() => $"{Name}  ({SongIds.Count} titres)";
}
