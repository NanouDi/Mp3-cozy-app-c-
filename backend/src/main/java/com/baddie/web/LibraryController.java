package com.baddie.web;

import java.io.IOException;
import java.util.List;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.UUID;

import org.springframework.core.io.FileSystemResource;
import org.springframework.core.io.Resource;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.ExceptionHandler;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.multipart.MultipartFile;

import com.baddie.model.ArtistDto;
import com.baddie.model.Song;
import com.baddie.service.MusicLibrary;

/** Expose les opérations de consultation et de gestion de la bibliothèque musicale. */
@RestController
@RequestMapping("/api")
public class LibraryController {
    private final MusicLibrary library;

    public LibraryController(MusicLibrary library) { this.library = library; }

    public record SongUpdate(String title, String artist, String album, Integer cd) {}

    @GetMapping("/songs") public List<Song> songs() { return library.listSongs(); }
    @GetMapping("/artists") public List<ArtistDto> artists() { return library.listArtists(); }

    @PostMapping(value = "/songs", consumes = MediaType.MULTIPART_FORM_DATA_VALUE)
    public Song upload(@RequestParam("file") MultipartFile file) throws IOException { return library.uploadSong(file); }

    @PutMapping("/songs/{id}")
    public Song update(@PathVariable UUID id, @RequestBody SongUpdate body) throws IOException {
        return library.updateSong(id, body.title(), body.artist(), body.album(), body.cd());
    }

    /** Fournit une piste audio en continu et prend en charge les requêtes HTTP Range de Spring. */
    @GetMapping("/songs/{id}/stream")
    public ResponseEntity<Resource> stream(@PathVariable UUID id) {
        var path = library.fileOf(id);
        if (path == null) return ResponseEntity.notFound().build();
        return ResponseEntity.ok().contentType(MediaType.parseMediaType("audio/mpeg"))
                .body(new FileSystemResource(path));
    }

    @ExceptionHandler({IllegalArgumentException.class, NoSuchElementException.class})
    public ResponseEntity<Map<String, String>> bad(RuntimeException e) {
        return ResponseEntity.badRequest().body(Map.of("error", String.valueOf(e.getMessage())));
    }

    @ExceptionHandler(IOException.class)
    public ResponseEntity<Map<String, String>> failed(IOException e) {
        return ResponseEntity.status(500).body(Map.of("error", String.valueOf(e.getMessage())));
    }
}
