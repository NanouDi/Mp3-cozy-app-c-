package com.baddie.model;

import java.util.List;
import java.util.UUID;

/** Regroupe les albums et les pistes d’un artiste pour les réponses de l’API. */
public record ArtistDto(UUID id, String name, int numberOfSongs, int numberOfAlbums,
                        List<AlbumDto> albums) {}
