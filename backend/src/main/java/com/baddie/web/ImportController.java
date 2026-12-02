package com.baddie.web;

import java.io.IOException;
import java.util.Map;

import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.ExceptionHandler;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import com.baddie.service.PlaylistImporter;

@RestController
@RequestMapping("/api/import")
public class ImportController {
    private final PlaylistImporter importer;

    public ImportController(PlaylistImporter importer) { this.importer = importer; }

    @PostMapping("/youtube-playlist")
    public PlaylistImporter.Result youtube(@RequestBody Map<String, String> body)
            throws IOException, InterruptedException {
        return importer.importYoutubePlaylist(body.get("url"));
    }

    @ExceptionHandler(IllegalArgumentException.class)
    public ResponseEntity<Map<String, String>> bad(IllegalArgumentException e) {
        return ResponseEntity.badRequest().body(Map.of("error", String.valueOf(e.getMessage())));
    }

    @ExceptionHandler({IOException.class, InterruptedException.class})
    public ResponseEntity<Map<String, String>> failed(Exception e) {
        return ResponseEntity.status(500).body(Map.of("error", e.getMessage() == null ? "Erreur" : e.getMessage()));
    }
}