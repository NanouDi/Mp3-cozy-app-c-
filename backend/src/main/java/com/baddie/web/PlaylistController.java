package com.baddie.web;

import com.baddie.model.Playlist;
import com.baddie.service.PlaylistLibrary;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import java.util.Map;
import java.util.UUID;

/** Expose les opérations de création et de gestion des playlists. */
@RestController
@RequestMapping("/api/playlists")
public class PlaylistController {
    private final PlaylistLibrary library;

    public PlaylistController(PlaylistLibrary library) { this.library = library; }

    @GetMapping public List<Playlist> list() { return library.list(); }
    @PostMapping public Playlist create(@RequestBody Map<String, String> body) { return library.createPlaylist(body.get("name")); }
    @DeleteMapping("/{id}") public void delete(@PathVariable UUID id) { library.deletePlaylist(id); }

    @PutMapping("/{id}/songs/{songId}") public Playlist add(@PathVariable UUID id, @PathVariable UUID songId) { return library.addSong(id, songId); }
    @DeleteMapping("/{id}/songs/{songId}") public Playlist remove(@PathVariable UUID id, @PathVariable UUID songId) { return library.removeSong(id, songId); }
    @PostMapping("/{id}/reorder") public Playlist reorder(@PathVariable UUID id, @RequestBody Map<String, Integer> body) {
        return library.reorder(id, body.get("from"), body.get("to"));
    }
}
