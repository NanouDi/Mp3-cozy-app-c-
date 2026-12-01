package com.baddie.service;

import org.springframework.stereotype.Service;

import java.nio.file.Path;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/** Vérifie la disponibilité des outils externes utilisés par le backend. */
@Service
public class ToolStatusService {
    private final ConversionService conversion;
    private final WebDownloadService web;

    public ToolStatusService(ConversionService conversion, WebDownloadService web) {
        this.conversion = conversion;
        this.web = web;
    }

    public Map<String, String> status() {
        Map<String, String> m = new LinkedHashMap<>();
        m.put("yt-dlp", check(web.ytDlpPath(), "--version"));
        m.put("ffmpeg", check(web.ffmpegPath(), "-version"));
        m.put("LibreOffice (soffice)", check(conversion.sofficePath(), "--version"));
        m.put("Calibre (ebook-convert)", check(conversion.calibrePath(), "--version"));
        return m;
    }

    private String check(String tool, String arg) {
        try {
            String out = ProcessRunner.run(List.of(tool, arg), Path.of("."), 60, "");
            String first = out.lines().findFirst().orElse("").trim();
            return "OK " + (first.isEmpty() ? "" : "— " + first + " ") + "[" + tool + "]";
        } catch (Exception e) {
            return "INTROUVABLE — " + e.getMessage();
        }
    }
}
