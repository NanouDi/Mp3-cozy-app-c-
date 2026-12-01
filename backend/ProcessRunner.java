package com.baddie.service;

import java.io.File;
import java.io.IOException;
import java.nio.file.Path;
import java.util.List;
import java.util.concurrent.TimeUnit;

/** Exécute des outils externes sans passer par un shell et gère leurs délais d’exécution. */
final class ProcessRunner {
    private ProcessRunner() {}

    static String run(List<String> command, Path workDir, long timeoutSec, String installHint)
            throws IOException, InterruptedException {
        Process p;
        try {
            p = new ProcessBuilder(command).directory(workDir.toFile()).redirectErrorStream(true).start();
        } catch (IOException e) {
            throw new IOException("Outil introuvable : « " + command.get(0) + " ». " + installHint);
        }
        String output = new String(p.getInputStream().readAllBytes());
        if (!p.waitFor(timeoutSec, TimeUnit.SECONDS)) {
            p.destroyForcibly();
            throw new IOException("Délai dépassé (" + timeoutSec + " s)");
        }
        if (p.exitValue() != 0) throw new IOException("Échec de " + command.get(0) + " :\n" + output);
        return output;
    }

    /** Résout le chemin configuré ou recherche l’outil dans les emplacements Windows habituels. */
    static String resolve(String configured, String... windowsCandidates) {
        if (!configured.equals(simpleName(configured))) return configured;
        for (String c : windowsCandidates) if (new File(c).isFile()) return c;
        return configured;
    }

    private static String simpleName(String s) { return s.replace('\\', '/').contains("/") ? "" : s; }
}
