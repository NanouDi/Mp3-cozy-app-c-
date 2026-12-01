package com.baddie.model;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

/** Modèle de playlist avec ses pistes ordonnées. */
public class Playlist {
    private UUID id = UUID.randomUUID();
    private String name;
    private List<UUID> songIds = new ArrayList<>();

    public Playlist() {}
    public Playlist(String name) { this.name = name; }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }
    public String getName() { return name; }
    public void setName(String name) { this.name = name; }
    public List<UUID> getSongIds() { return songIds; }
    public void setSongIds(List<UUID> songIds) { this.songIds = songIds; }

    public void addSong(UUID songId) { if (!songIds.contains(songId)) songIds.add(songId); }
    public void removeSong(UUID songId) { songIds.remove(songId); }

    public void reorder(int from, int to) {
        if (from < 0 || from >= songIds.size() || to < 0 || to >= songIds.size())
            throw new IllegalArgumentException("Index hors limites");
        songIds.add(to, songIds.remove(from));
    }
}
