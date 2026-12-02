package com.baddie.service;

import com.baddie.model.*;
import tools.jackson.core.JacksonException;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;
import org.jaudiotagger.audio.AudioFile;
import org.jaudiotagger.audio.AudioFileIO;
import org.jaudiotagger.tag.FieldKey;
import org.jaudiotagger.tag.Tag;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;
import org.springframework.web.multipart.MultipartFile;

import jakarta.annotation.PostConstruct;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;
import java.util.logging.Level;
import java.util.logging.Logger;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/** Bibliothèque : les fichiers sont dans data/music, l'index est reconstruit au démarrage. */
@Service
public class MusicLibrary {
    public static final int CD_COUNT = 6;

    private final Path musicDir;
    private final Path coversFile;
    private final ObjectMapper mapper = new ObjectMapper();
    private final Map<UUID, Song> songs = new LinkedHashMap<>();
    private final Map<UUID, Path> files = new HashMap<>();
    private final Map<UUID, Integer> covers = new HashMap<>();   // CD choisi à la main

    public MusicLibrary(@Value("${baddie.data-dir}") String dataDir) throws IOException {
        Path data = Paths.get(dataDir).toAbsolutePath().normalize();
        this.musicDir = data.resolve("music");
        this.coversFile = data.resolve("covers.json");
        Files.createDirectories(musicDir);
        Logger.getLogger("org.jaudiotagger").setLevel(Level.OFF);
        if (Files.exists(coversFile)) {
            try { covers.putAll(mapper.readValue(coversFile.toFile(), new TypeReference<Map<UUID, Integer>>() {})); }
            catch (JacksonException ignored) { /* fichier abîmé : on repart de zéro */ }
        }
    }

    @PostConstruct
    void scan() throws IOException {
        try (Stream<Path> s = Files.list(musicDir)) {
            s.filter(p -> p.toString().toLowerCase().endsWith(".mp3")).sorted().forEach(this::index);
        }
    }

    private synchronized Song index(Path file) {
        UUID id = uuidOf(file.getFileName().toString());
        String base = file.getFileName().toString().replaceFirst("\\.[^.]+$", "");
        String title = base, artist = "Unknown artist", album = "Unknown album";
        int duration = 0;
        try {
            AudioFile af = AudioFileIO.read(file.toFile());
            duration = af.getAudioHeader().getTrackLength();
            Tag tag = af.getTag();
            if (tag != null) {
                title = nonBlank(tag.getFirst(FieldKey.TITLE), title);
                artist = nonBlank(tag.getFirst(FieldKey.ARTIST), artist);
                album = nonBlank(tag.getFirst(FieldKey.ALBUM), album);
            }
        } catch (Exception ignored) { /* pas de tags : on garde le nom du fichier */ }

        // CD : choix manuel > CD déjà attribué > suivant dans la rotation (deux titres voisins ont des CD différents)
        Song previous = songs.get(id);
        int cd = covers.containsKey(id) ? covers.get(id)
                : previous != null ? previous.cd()
                : (songs.size() % CD_COUNT) + 1;

        Song song = new Song(id, title, artist, album, "/api/songs/" + id + "/stream", duration, cd);
        songs.put(id, song);
        files.put(id, file);
        return song;
    }

    private static String nonBlank(String v, String fallback) {
        return v == null || v.isBlank() ? fallback : v.trim();
    }

    public synchronized List<Song> listSongs() { return new ArrayList<>(songs.values()); }

    public synchronized Path fileOf(UUID id) { return files.get(id); }

    public Song uploadSong(MultipartFile upload) throws IOException {
        String name = Paths.get(Optional.ofNullable(upload.getOriginalFilename()).orElse("song.mp3"))
                .getFileName().toString();                       // enlève tout chemin
        if (!name.toLowerCase().endsWith(".mp3")) throw new IllegalArgumentException("Seuls les .mp3 sont acceptés");
        Path target = musicDir.resolve(name).normalize();
        if (!target.startsWith(musicDir)) throw new IllegalArgumentException("Nom de fichier invalide");
        upload.transferTo(target);
        return index(target);
    }

    /** Modifie titre / artiste / album (écrits dans les tags ID3 du fichier) et le CD affiché. */
    public synchronized Song updateSong(UUID id, String title, String artist, String album, Integer cd) throws IOException {
        Path file = files.get(id);
        if (file == null) throw new NoSuchElementException("Chanson introuvable");
        try {
            AudioFile af = AudioFileIO.read(file.toFile());
            Tag tag = af.getTagOrCreateAndSetDefault();
            if (title != null && !title.isBlank()) tag.setField(FieldKey.TITLE, title.trim());
            if (artist != null && !artist.isBlank()) tag.setField(FieldKey.ARTIST, artist.trim());
            if (album != null && !album.isBlank()) tag.setField(FieldKey.ALBUM, album.trim());
            af.commit();
        } catch (Exception e) {
            throw new IOException("Impossible d'écrire les informations dans le fichier : " + e.getMessage());
        }
        if (cd != null) {
            covers.put(id, Math.max(1, Math.min(CD_COUNT, cd)));
            mapper.writeValue(coversFile.toFile(), covers);
        }
        return index(file);
    }

    /** Déplace un fichier téléchargé dans data/music et l'indexe. */
    public synchronized Song importFile(Path src) throws IOException {
        String name = src.getFileName().toString();
        Path target = musicDir.resolve(name).normalize();
        if (Files.exists(target)) {
            String base = name.replaceFirst("\\.mp3$", "");
            target = musicDir.resolve(base + "-" + System.currentTimeMillis() + ".mp3");
        }
        Files.move(src, target);
        return index(target);
    }

    public List<ArtistDto> listArtists() {
        Map<String, List<Song>> byArtist = listSongs().stream()
                .collect(Collectors.groupingBy(Song::artist, TreeMap::new, Collectors.toList()));
        List<ArtistDto> out = new ArrayList<>();
        byArtist.forEach((artist, list) -> {
            List<AlbumDto> albums = albumsOf(artist, list);
            out.add(new ArtistDto(uuidOf(artist), artist, list.size(), albums.size(), albums));
        });
        return out;
    }

    private List<AlbumDto> albumsOf(String artist, List<Song> list) {
        return list.stream().collect(Collectors.groupingBy(Song::album, TreeMap::new, Collectors.toList()))
                .entrySet().stream()
                .map(e -> new AlbumDto(uuidOf(artist + "/" + e.getKey()), e.getKey(), artist,
                        e.getValue().size(), e.getValue()))
                .toList();
    }

    private static UUID uuidOf(String s) { return UUID.nameUUIDFromBytes(s.getBytes(StandardCharsets.UTF_8)); }
}
