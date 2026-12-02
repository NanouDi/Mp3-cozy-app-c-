using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BaddiePlayer;

/// <summary>Tous les appels vers le backend Java.</summary>
public class ApiClient
{
    public static readonly Uri BaseUri = new("http://localhost:8080/");
    private readonly HttpClient _http = new() { BaseAddress = BaseUri, Timeout = TimeSpan.FromMinutes(15) };

    public Task<List<Song>?> GetSongsAsync() => _http.GetFromJsonAsync<List<Song>>("api/songs");
    public Task<List<ArtistDto>?> GetArtistsAsync() => _http.GetFromJsonAsync<List<ArtistDto>>("api/artists");
    public Task<List<PlaylistDto>?> GetPlaylistsAsync() => _http.GetFromJsonAsync<List<PlaylistDto>>("api/playlists");

     public async Task<Song> UploadSongAsync(string path)
    {
        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(path);
        form.Add(new StreamContent(fs), "file", Path.GetFileName(path));
        var r = await _http.PostAsync("api/songs", form);
        await Check(r);
        return (await r.Content.ReadFromJsonAsync<Song>())!;
    }

    public async Task UpdateSongAsync(Guid id, string title, string artist, string album, int cd)
        => await Check(await _http.PutAsJsonAsync($"api/songs/{id}", new { title, artist, album, cd }));

    public async Task<PlaylistDto?> CreatePlaylistAsync(string name)
    {
        var r = await _http.PostAsJsonAsync("api/playlists", new { name });
        await Check(r);
        return await r.Content.ReadFromJsonAsync<PlaylistDto>();
    }

    public async Task AddToPlaylistAsync(Guid playlistId, Guid songId)
        => await Check(await _http.PutAsync($"api/playlists/{playlistId}/songs/{songId}", null));

    public async Task RemoveFromPlaylistAsync(Guid playlistId, Guid songId)
        => await Check(await _http.DeleteAsync($"api/playlists/{playlistId}/songs/{songId}"));

    public async Task ReorderPlaylistAsync(Guid playlistId, int from, int to)
        => await Check(await _http.PostAsJsonAsync($"api/playlists/{playlistId}/reorder", new { from, to }));

    public async Task DeletePlaylistAsync(Guid id)
        => await Check(await _http.DeleteAsync($"api/playlists/{id}"));

    /// <summary>Envoie le fichier, renvoie le fichier converti (octets + nom).</summary>
    public async Task<(byte[] Data, string Name)> ConvertAsync(string path, string from, string to)
    {
        using var form = new MultipartFormDataContent();
        await using var fs = File.OpenRead(path);
        var content = new StreamContent(fs);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(content, "file", Path.GetFileName(path));
        form.Add(new StringContent(from), "from");
        form.Add(new StringContent(to), "to");
        return await ReadAttachmentAsync(await _http.PostAsync("api/convert", form));
    }

    public async Task<(byte[] Data, string Name)> DownloadFromWebAsync(string url, string format)
        => await ReadAttachmentAsync(await _http.PostAsJsonAsync("api/download", new { url, format }));

    /// <summary>Télécharge un lien en mp3, l'ajoute à la bibliothèque et renvoie le titre créé.</summary>
    public async Task<Song> DownloadAndImportAsync(string url)
    {
        var r = await _http.PostAsJsonAsync("api/download/import", new { url, format = "mp3" });
        await Check(r);
        return (await r.Content.ReadFromJsonAsync<Song>())!;
    }

    private static async Task Check(HttpResponseMessage r)
    {
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtractError(await r.Content.ReadAsStringAsync()));
    }

    private static string ExtractError(string body)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var e)) return e.GetString() ?? body;
        }
        catch { /* pas du JSON */ }
        return body;
    }

    private static async Task<(byte[], string)> ReadAttachmentAsync(HttpResponseMessage r)
    {
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtractError(await r.Content.ReadAsStringAsync()));
        var name = r.Content.Headers.ContentDisposition?.FileNameStar
                   ?? r.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                   ?? "fichier";
        return (await r.Content.ReadAsByteArrayAsync(), name);
    }
        public async Task<ImportResult> ImportYoutubePlaylistAsync(string url)
    {
        var r = await _http.PostAsJsonAsync("api/import/youtube-playlist", new { url });
        await Check(r);
        return (await r.Content.ReadFromJsonAsync<ImportResult>())!;
    }
    public record ImportResult(Guid PlaylistId, string Name, int Count);
}
