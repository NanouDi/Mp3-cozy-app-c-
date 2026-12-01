package com.baddie.service;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.TimeUnit;

/** Exécute des outils externes sans passer par un shell et gère leurs délais d’exécution. */
final class ProcessRunner {
    private ProcessRunner() {}

    static String run(List<String> command, Path workDir, long timeoutSec) throws IOException, InterruptedException {
        return run(command, workDir, timeoutSec, "");
    }

    static String run(List<String> command, Path workDir, long timeoutSec, String help) throws IOException, InterruptedException {
        Path outputFile = Files.createTempFile("baddie-process-", ".log");
        try {
            Process process = new ProcessBuilder(command)
                    .directory(workDir.toFile())
                    .redirectErrorStream(true)
                    .redirectOutput(outputFile.toFile())
                    .start();
            boolean completed;
            try {
                completed = process.waitFor(timeoutSec, TimeUnit.SECONDS);
            } catch (InterruptedException e) {
                process.destroyForcibly();
                Thread.currentThread().interrupt();
                throw e;
            }

            String output = Files.readString(outputFile, StandardCharsets.UTF_8);
            if (!completed) {
                process.destroyForcibly();
                process.waitFor();
                output = Files.readString(outputFile, StandardCharsets.UTF_8);
                throw failure("Délai dépassé (" + timeoutSec + " s)", output, help);
            }
            if (process.exitValue() != 0) {
                throw failure("Échec de " + command.get(0), output, help);
            }
            return output;
        } finally {
            Files.deleteIfExists(outputFile);
        }
    }

    /** Résout un exécutable configuré ou recherche un candidat dans les emplacements disponibles. */
    static String resolve(String configured, String... candidates) {
        List<String> options = new ArrayList<>();
        options.add(configured);
        options.addAll(Arrays.asList(candidates));
        for (String option : options) {
            String executable = findExecutable(option);
            if (executable != null) return executable;
        }
        return configured;
    }

    private static String findExecutable(String option) {
        Path path = Path.of(option);
        if (path.isAbsolute() || option.contains("/") || option.contains("\\")) {
            return Files.isRegularFile(path) ? path.toAbsolutePath().normalize().toString() : null;
        }

        boolean windows = System.getProperty("os.name").toLowerCase(Locale.ROOT).contains("win");
        String extensions = windows ? System.getenv("PATHEXT") : null;
        List<String> suffixes = new ArrayList<>(List.of(""));
        if (windows) {
            suffixes.addAll(Arrays.asList((extensions == null ? ".COM;.EXE;.BAT;.CMD" : extensions).split(";")));
        }
        String searchPath = System.getenv("PATH");
        if (searchPath == null) return null;
        for (String directory : searchPath.split(java.io.File.pathSeparator)) {
            if (directory.isBlank()) continue;
            for (String suffix : suffixes) {
                Path candidate = Path.of(directory).resolve(option + suffix);
                if (Files.isRegularFile(candidate)) return candidate.toAbsolutePath().normalize().toString();
            }
        }
        return null;
    }

    private static IOException failure(String message, String output, String help) {
        String details = output.isBlank() ? "" : " :\n" + output.stripTrailing();
        String guidance = help == null || help.isBlank() ? "" : "\n" + help;
        return new IOException(message + details + guidance);
    }
}
