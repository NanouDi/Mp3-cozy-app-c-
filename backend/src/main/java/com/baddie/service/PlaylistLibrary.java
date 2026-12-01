package com.baddie.service;

import com.baddie.model.Playlist;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;
import tools.jackson.core.JacksonException;
import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;

import java.io.IOException;
import java.nio.file.*;
import java.util.*;

/** Gère les playlists en mémoire et leur persistance dans {@code data/playlists.json}. */
@Service
public class PlaylistLibrary {
    private final Path file;
    private final ObjectMapper mapper = new ObjectMapper();
    private final Map<UUID, Playlist> playlists = new LinkedHashMap<>();

    public PlaylistLibrary(@Value("${baddie.data-dir}") String dataDir) throws IOException {
        Path dir = Paths.get(dataDir);
        Files.createDirectories(dir);
        this.file = dir.resolve("playlists.json");
        if (Files.exists(file)) {
            List<Playlist> loaded = mapper.readValue(file.toFile(), new TypeReference<>() {});
            loaded.forEach(p -> playlists.put(p.getId(), p));
        }
    }

    public synchronized List<Playlist> list() { return new ArrayList<>(playlists.values()); }

    public synchronized Playlist get(UUID id) {
        Playlist p = playlists.get(id);
        if (p == null) throw new NoSuchElementException("Playlist introuvable");
        return p;
    }

    public synchronized Playlist createPlaylist(String name) {
        if (name == null || name.isBlank()) throw new IllegalArgumentException("Nom requis");
        Playlist p = new Playlist(name.trim());
        playlists.put(p.getId(), p);
        save();
        return p;
    }

    public synchronized void deletePlaylist(UUID id) { playlists.remove(id); save(); }

    public synchronized Playlist addSong(UUID pid, UUID sid) { Playlist p = get(pid); p.addSong(sid); save(); return p; }
    public synchronized Playlist removeSong(UUID pid, UUID sid) { Playlist p = get(pid); p.removeSong(sid); save(); return p; }
    public synchronized Playlist reorder(UUID pid, int from, int to) { Playlist p = get(pid); p.reorder(from, to); save(); return p; }

    private void save() {
        try { mapper.writerWithDefaultPrettyPrinter().writeValue(file.toFile(), new ArrayList<>(playlists.values())); }
        catch (JacksonException e) { throw new IllegalStateException("Sauvegarde impossible", e); }
    }
}
