package com.baddie.model;

import java.util.List;
import java.util.UUID;

/** Représente un album et ses pistes pour les réponses de l’API. */
public record AlbumDto(UUID id, String name, String artistName, int numberOfSongs,
                       List<Song> songs) {}
