package com.baddie.service;

import java.io.IOException;
import java.net.URI;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;

/**
 * Télécharge un média au moyen de yt-dlp et, si nécessaire, de FFmpeg.
 *
 * <p>Le service accepte les formats MP3 et MP4. Utilisez-le uniquement pour du contenu
 * que vous êtes autorisé à télécharger.</p>
 */
@Service
public class WebDownloadService {
    private final String ytDlp;
    private final String ffmpeg;

    public WebDownloadService(@Value("${baddie.tool.yt-dlp}") String ytDlp) {
        String local = System.getenv("LOCALAPPDATA");
        String links = local == null ? null : local + "/Microsoft/WinGet/Links/";
        this.ytDlp = links == null ? ytDlp : ProcessRunner.resolve(ytDlp, links + "yt-dlp.exe");
        this.ffmpeg = links == null ? "ffmpeg" : ProcessRunner.resolve("ffmpeg", links + "ffmpeg.exe");
    }

    public String ytDlpPath() { return ytDlp; }
    public String ffmpegPath() { return ffmpeg; }

    public Path download(String url, String format) throws IOException, InterruptedException {
        if (url == null || format == null) throw new IllegalArgumentException("Lien et format requis");
        URI uri = URI.create(url.trim());
        String scheme = uri.getScheme();
        if (scheme == null || !(scheme.equals("http") || scheme.equals("https")) || uri.getHost() == null)
            throw new IllegalArgumentException("Lien invalide (http/https requis)");

        format = format.toLowerCase(Locale.ROOT);
        Path dir = Files.createTempDirectory("web-");
        List<String> cmd = new ArrayList<>(List.of(ytDlp, "--no-playlist", "--restrict-filenames",
                "-o", dir.resolve("%(title).80s.%(ext)s").toString()));
        if (!ffmpeg.equals("ffmpeg")) cmd.addAll(List.of("--ffmpeg-location", ffmpeg));
        switch (format) {
            case "mp3" -> cmd.addAll(List.of("-x", "--audio-format", "mp3"));
            case "mp4" -> cmd.addAll(List.of("-f", "bv*[ext=mp4]+ba[ext=m4a]/b[ext=mp4]/b", "--merge-output-format", "mp4"));
            default -> throw new IllegalArgumentException("Format attendu : mp3 ou mp4");
        }
        cmd.add("--");              // tout ce qui suit est une URL, jamais une option
        cmd.add(uri.toString());
        ProcessRunner.run(cmd, dir, 600, "Installe yt-dlp et ffmpeg (winget install yt-dlp.yt-dlp  /  winget install Gyan.FFmpeg), puis FERME COMPLÈTEMENT et rouvre VS Code.");

        String ext = "." + format;
        try (var s = Files.list(dir)) {
            return s.filter(p -> p.toString().endsWith(ext)).findFirst()
                    .orElseThrow(() -> new IOException("Aucun fichier produit"));
        }
    }
        /** Télécharge toute une playlist ou un album YouTube en mp3. Renvoie le dossier temporaire. */
    public Path downloadPlaylist(String url) throws IOException, InterruptedException {
        if (url == null) throw new IllegalArgumentException("Lien requis");
        URI uri = URI.create(url.trim());
        String scheme = uri.getScheme();
        if (scheme == null || !(scheme.equals("http") || scheme.equals("https")) || uri.getHost() == null)
            throw new IllegalArgumentException("Lien invalide (http/https requis)");

        Path dir = Files.createTempDirectory("playlist-");
        // dossier = nom de la playlist, fichiers = numéro + titre (l'ordre de l'album est conservé)
        List<String> cmd = new ArrayList<>(List.of(ytDlp, "--yes-playlist", "--restrict-filenames",
                "-o", dir.resolve("%(playlist_title|Import)s/%(autonumber)03d - %(title).80s.%(ext)s").toString(),
                "-x", "--audio-format", "mp3"));
        if (!ffmpeg.equals("ffmpeg")) cmd.addAll(List.of("--ffmpeg-location", ffmpeg));
        cmd.add("--");
        cmd.add(uri.toString());

        try {
            ProcessRunner.run(cmd, dir, 3600, "Installe yt-dlp et ffmpeg (winget install yt-dlp.yt-dlp  /  winget install Gyan.FFmpeg), puis FERME COMPLÈTEMENT et rouvre VS Code.");
        } catch (IOException e) {
            // yt-dlp renvoie une erreur si quelques titres échouent : on garde ce qui a été téléchargé
            try (var s = Files.walk(dir)) {
                if (s.noneMatch(p -> p.toString().endsWith(".mp3"))) throw e;
            }
        }
        return dir;
    }
}
