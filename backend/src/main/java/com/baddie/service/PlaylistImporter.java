package com.baddie.service;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.UUID;
import java.util.stream.Stream;

import org.springframework.stereotype.Service;

import com.baddie.model.Playlist;
import com.baddie.model.Song;

/** Importe un album ou une playlist YouTube : télécharge, range dans la bibliothèque, crée la playlist. */
@Service
public class PlaylistImporter {
    public record Result(UUID playlistId, String name, int count) {}

    private final WebDownloadService web;
    private final MusicLibrary library;
    private final PlaylistLibrary playlists;

    public PlaylistImporter(WebDownloadService web, MusicLibrary library, PlaylistLibrary playlists) {
        this.web = web;
        this.library = library;
        this.playlists = playlists;
    }

    public Result importYoutubePlaylist(String url) throws IOException, InterruptedException {
        Path dir = web.downloadPlaylist(url);
        Optional<Path> sub = firstSubdir(dir);
        Path albumDir = sub.orElse(dir);

        List<Path> files;
        try (Stream<Path> s = Files.list(albumDir)) {
            files = s.filter(p -> p.toString().toLowerCase().endsWith(".mp3")).sorted().toList();
        }
        if (files.isEmpty())
            throw new IOException("Aucun mp3 téléchargé : lien invalide, playlist privée ou vidéos indisponibles.");

        String name = sub.isPresent()
                ? sub.get().getFileName().toString().replace('_', ' ')
                : "Import YouTube";

        Playlist pl = playlists.createPlaylist(name);
        for (Path f : files) {
            Song song = library.importFile(f);          // déplace le fichier dans data/music
            playlists.addSong(pl.getId(), song.id());   // garde l'ordre de l'album
        }
        return new Result(pl.getId(), name, files.size());
    }

    private static Optional<Path> firstSubdir(Path dir) throws IOException {
        try (Stream<Path> s = Files.list(dir)) {
            return s.filter(Files::isDirectory).findFirst();
        }
    }
}