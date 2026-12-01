package com.baddie.web;

import com.baddie.service.ConversionService;
import com.baddie.service.WebDownloadService;
import org.springframework.core.io.FileSystemResource;
import org.springframework.core.io.Resource;
import org.springframework.http.*;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.multipart.MultipartFile;

import java.io.IOException;
import java.nio.file.Path;
import java.util.Map;

/** Expose les points d’accès de conversion de documents et de téléchargement de médias. */
@RestController
@RequestMapping("/api")
public class ToolsController {
    private final ConversionService conversion;
    private final WebDownloadService webDownload;

    public ToolsController(ConversionService conversion, WebDownloadService webDownload) {
        this.conversion = conversion;
        this.webDownload = webDownload;
    }

    @PostMapping(value = "/convert", consumes = MediaType.MULTIPART_FORM_DATA_VALUE)
    public ResponseEntity<Resource> convert(@RequestParam MultipartFile file, @RequestParam String from,
                                            @RequestParam String to) throws IOException, InterruptedException {
        var r = conversion.convert(file, from, to);
        return attachment(r.file(), r.downloadName());
    }

    @PostMapping("/download")
    public ResponseEntity<Resource> download(@RequestBody Map<String, String> body) throws IOException, InterruptedException {
        Path file = webDownload.download(body.get("url"), body.get("format"));
        return attachment(file, file.getFileName().toString());
    }

    private ResponseEntity<Resource> attachment(Path file, String name) {
        return ResponseEntity.ok()
                .contentType(MediaType.APPLICATION_OCTET_STREAM)
                .header(HttpHeaders.CONTENT_DISPOSITION, ContentDisposition.attachment().filename(name).build().toString())
                .body(new FileSystemResource(file));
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
