package com.baddie.model;

import java.util.UUID;

/**
 * Représente une piste audio et ses métadonnées exposées par l’API.
 *
 * @param cd numéro de 1 à 6 de l’image de CD utilisée dans le lecteur
 */
public record Song(UUID id, String title, String artist, String album,
                   String sourceUri, int durationSec, int cd) {}
