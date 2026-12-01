package com.baddie.web;

import com.baddie.service.ToolStatusService;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

/** Fournit l’état des outils externes requis par le backend. */
@RestController
public class StatusController {
    private final ToolStatusService status;

    public StatusController(ToolStatusService status) { this.status = status; }

    @GetMapping("/api/tools/status")
    public Map<String, String> tools() { return status.status(); }
}
