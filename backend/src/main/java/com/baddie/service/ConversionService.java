package com.baddie.service;

import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;
import org.springframework.web.multipart.MultipartFile;

import java.io.IOException;
import java.nio.file.*;
import java.util.*;

/**
 * Convertit les documents pris en charge à l’aide de LibreOffice et de Calibre.
 *
 * <p>Les conversions sans chemin direct passent par un fichier PDF intermédiaire.</p>
 */
@Service
public class ConversionService {
    public static final Set<String> FORMATS = Set.of("pdf", "epub", "docx", "pptx");

    private final String soffice;
    private final String calibre;

    public ConversionService(@Value("${baddie.tool.soffice}") String soffice,
                             @Value("${baddie.tool.ebook-convert}") String calibre) {
        this.soffice = ProcessRunner.resolve(soffice,
                "C:/Program Files/LibreOffice/program/soffice.exe",
                "C:/Program Files (x86)/LibreOffice/program/soffice.exe");
        this.calibre = ProcessRunner.resolve(calibre,
                "C:/Program Files/Calibre2/ebook-convert.exe",
                "C:/Program Files (x86)/Calibre2/ebook-convert.exe");
    }

    public String sofficePath() { return soffice; }
    public String calibrePath() { return calibre; }

    public record Result(Path file, String downloadName) {}

    public Result convert(MultipartFile upload, String from, String to) throws IOException, InterruptedException {
        from = from.toLowerCase(Locale.ROOT);
        to = to.toLowerCase(Locale.ROOT);
        if (!FORMATS.contains(from) || !FORMATS.contains(to)) throw new IllegalArgumentException("Format non supporté");
        if (from.equals(to)) throw new IllegalArgumentException("Formats identiques");

        Path dir = Files.createTempDirectory("convert-");
        Path in = dir.resolve("input." + from);
        upload.transferTo(in);

        Path out = convertFile(in, from, to, dir);
        String base = Optional.ofNullable(upload.getOriginalFilename())
                .map(n -> Paths.get(n).getFileName().toString()).orElse("document")
                .replaceFirst("\\.[^.]+$", "");
        return new Result(out, base + "." + to);
    }

    private Path convertFile(Path in, String from, String to, Path dir) throws IOException, InterruptedException {
        if (usesCalibre(from, to)) return calibre(in, to, dir);
        if (isLibreOfficePair(from, to)) return libreOffice(in, from, to, dir);
        // Les formats sans conversion directe transitent par le PDF.
        Path pdf = convertFile(in, from, "pdf", dir);
        Path step = dir.resolve("step.pdf");
        Files.move(pdf, step, StandardCopyOption.REPLACE_EXISTING);
        return convertFile(step, "pdf", to, dir);
    }

    private boolean usesCalibre(String from, String to) {
        return from.equals("epub") || (from.equals("pdf") && to.equals("epub"));
    }

    private boolean isLibreOfficePair(String from, String to) {
        return (Set.of("docx", "pptx").contains(from) && to.equals("pdf"))
                || (from.equals("pdf") && Set.of("docx", "pptx").contains(to));
    }

    private Path libreOffice(Path in, String from, String to, Path dir) throws IOException, InterruptedException {
        Path outDir = Files.createTempDirectory(dir, "lo-");
        // profil LibreOffice isolé : évite l'échec si LibreOffice est déjà ouvert ou si le profil est verrouillé
        Path profile = dir.resolve("lo-profile");
        List<String> cmd = new ArrayList<>(List.of(soffice, "-env:UserInstallation=" + profile.toUri(), "--headless"));
        if (from.equals("pdf")) {
            cmd.add("--infilter=" + (to.equals("docx") ? "writer_pdf_import" : "impress_pdf_import"));
        }
        cmd.addAll(List.of("--convert-to", to, "--outdir", outDir.toString(), in.toString()));
        ProcessRunner.run(cmd, dir, 180, "Installe LibreOffice (winget install TheDocumentFoundation.LibreOffice) puis relance le backend.");
        try (var s = Files.list(outDir)) {
            return s.filter(p -> p.toString().endsWith("." + to)).findFirst()
                    .orElseThrow(() -> new IOException("Aucun fichier produit"));
        }
    }

    private Path calibre(Path in, String to, Path dir) throws IOException, InterruptedException {
        if (to.equals("pptx")) {                       // Calibre ne sait pas écrire du pptx
            Path pdf = calibreRaw(in, "pdf", dir);
            return libreOffice(pdf, "pdf", "pptx", dir);
        }
        return calibreRaw(in, to, dir);
    }

    private Path calibreRaw(Path in, String to, Path dir) throws IOException, InterruptedException {
        Path out = Files.createTempDirectory(dir, "cal-").resolve("output." + to);
        ProcessRunner.run(List.of(calibre, in.toString(), out.toString()), dir, 300, "Installe Calibre (winget install calibre.calibre) puis relance le backend.");
        if (!Files.exists(out)) throw new IOException("Conversion échouée");
        return out;
    }
}
