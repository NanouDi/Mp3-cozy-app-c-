# Baddie Player
 
Lecteur de musique desktop pour Windows, avec un convertisseur de documents et un téléchargeur de médias depuis le web. L'interface est inspirée d'un lecteur iPod rose léopard, avec un CD qui tourne pendant la lecture.
 
Le projet est séparé en deux parties : un **backend Java** (Spring Boot) qui gère les fichiers, les playlists et les conversions, et un **frontend C# WPF** qui affiche l'interface.
 
## Captures d’écran

| Lecteur iPod | Bibliothèque |
|:---:|:---:|
| ![Écran du lecteur iPod](docs/Ipod.png) | ![Bibliothèque musicale](docs/bibliothèque.png) |

| Convertisseur |
|:---:|
| ![Convertisseur de documents](docs/convertisseur.png) |
 
---
 
## Sommaire
 
1. [Pourquoi ce projet](#1-pourquoi-ce-projet)
2. [Fonctionnalités](#2-fonctionnalités)
3. [Architecture générale](#3-architecture-générale)
4. [Backend Java](#4-backend-java)
5. [Frontend C# WPF](#5-frontend-c-wpf)
6. [Diagrammes](#6-diagrammes)
7. [Outils, API et bibliothèques utilisés](#7-outils-api-et-bibliothèques-utilisés)
8. [Installation](#8-installation)
9. [Lancer le projet en développement](#9-lancer-le-projet-en-développement)
10. [Créer l'application Windows (.exe)](#10-créer-lapplication-windows-exe)
11. [Particularités du projet](#11-particularités-du-projet)
12. [État actuel et limites connues](#12-état-actuel-et-limites-connues)
13. [Avertissement légal](#13-avertissement-légal)
---
 
## 1. Pourquoi ce projet
 
Ce projet est né de plusieurs envies en même temps.
 
- **Je m'ennuyais**, et j'avais envie de construire quelque chose de concret, avec une vraie interface et de vrais fichiers.
- **Je voulais apprendre.** Java côté serveur, C# et WPF pour l'interface, la gestion des processus externes, les requêtes HTTP, les animations et les diagrammes UML. Chaque partie était nouvelle pour moi.
- **J'avais besoin des outils eux-mêmes.** Convertir des PDF, des EPUB ou des fichiers Word/PowerPoint, et télécharger de l'audio ou de la vidéo depuis un lien, sont des tâches que je faisais régulièrement avec des sites ou des logiciels séparés. Le projet rassemble ces besoins dans une seule application.
Le premier prototype était un lecteur MP3 très simple, web et honnetement très moche que je n'étais pas fier de montrer. Le projet actuel est une refonte complète : nouvelle architecture, nouvelle interface dessinée dans Penpot, et des fonctions que je n'avais pas au départ.
 
Le développement a pris environ **deux mois** (j'étais en cours), sans compter le temps passé sur les visuels (maquettes Penpot, choix des couleurs, recherche des images et des polices).
 
---
 
## 2. Fonctionnalités
 
### Bibliothèque musicale
- Importer des fichiers MP3 (un ou plusieurs à la fois).
- Lecture des tags ID3 : titre, artiste et album sont lus directement dans les fichiers.
- Modifier le titre, l'artiste, l'album et le CD d'un titre. Les modifications sont écrites dans les tags du fichier MP3.
- Vue **ALL MUSIC** : tous les titres.
- Vue **ARTISTS** : les titres regroupés par artiste et par album.
### Playlists
- Créer et supprimer des playlists.
- Ajouter et retirer des titres, puis modifier leur ordre.
- Lire une playlist en double-cliquant dessus.
- Importer un dossier d'albums : les sous-dossiers contenant des MP3 deviennent des playlists.
- Réorganiser une playlist avec les boutons ou par glisser-déposer.
- Les playlists sont sauvegardées dans un fichier JSON, elles restent après un redémarrage.
### File « À suivre »
- Depuis un titre de la bibliothèque ou de la vue artiste, clic droit pour le lire ensuite ou l'ajouter à la fin de la file.
- Consulter la file, lire immédiatement un titre, changer son ordre, le retirer ou vider la file.
- À la fin d'un titre, la file passe avant la suite de l'album, de l'artiste ou de la playlist en cours (sauf si « répéter le titre » est activé).
### Lecteur iPod
- Écran de lecture avec le titre, l'artiste, la durée écoulée et la durée totale.
- Un **CD qui tourne** pendant la lecture et se met en pause avec la musique.(Et c'est grave cool)
- À chaque changement de titre, le CD **glisse** hors de l'écran et le nouveau entre avec un petit rebond. Avec « suivant », il arrive de la droite ; avec « précédent », de la gauche.
- Une **barre de progression rose**. Un clic dessus saute directement à cet endroit.
- La molette de l'iPod est cliquable : menu (retour à la bibliothèque), précédent, suivant, play/pause.
- Lecture aléatoire et répétition du titre ou du contexte.
### Convertisseur de documents
- Conversion entre **PDF, EPUB, DOCX et PPTX**, dans les deux sens selon les cas.
- Choix du format de départ et du format d'arrivée, puis téléchargement du fichier converti.
- Les conversions qui n'ont pas de chemin direct passent par un PDF intermédiaire.
### Téléchargement depuis le web
- Coller un lien de vidéo ou d'audio, choisir **mp3** ou **mp4**, puis télécharger.
- Ajouter un téléchargement MP3 à la bibliothèque, ou importer une playlist/album YouTube dans une nouvelle playlist.
- Seuls les liens `http` et `https` sont acceptés.
### Interface
- Thème bordeaux et rose, avec un fond léopard et des icônes dessinées pour le projet.
- Curseur personnalisé dans toute l'application.
- Icône d'application personnalisée.
---
 
## 3. Architecture générale
 
```
┌─────────────────────────┐        HTTP (localhost:8080)        ┌──────────────────────────┐
│  FRONTEND  (ui/)        │  ───────────────────────────────►   │  BACKEND  (backend/)     │
│  C# / WPF / .NET 8      │  ◄───────────────────────────────   │  Java / Spring Boot      │
│  Affichage, animations, │   JSON, flux audio, fichiers        │  Bibliothèque, playlists,│
│  lecteur, saisie        │                                     │  imports, conversions    │
└─────────────────────────┘                                     └────────────┬─────────────┘
                                                                             │ lance
                                                    ┌────────────────────────┼──────────────────────────┐
                                                    ▼                        ▼                          ▼
                                             LibreOffice              Calibre (ebook-convert)      yt-dlp + ffmpeg
                                             (docx/pptx ↔ pdf)        (epub)                       (liens web)
```
 
Le frontend ne touche jamais aux fichiers directement pour la bibliothèque : il demande tout au backend, qui lit et écrit dans le dossier `backend/data/`. Le backend est un programme séparé, qui tourne sur le même PC. Dans la version `.exe`, le frontend le lance automatiquement au démarrage et le ferme quand on quitte l'application.
 
### Structure du dépôt
 
```
baddie/
├── backend/                     # API Java (Spring Boot)
│   ├── pom.xml
│   ├── src/main/java/com/baddie/
│   │   ├── BaddieApplication.java
│   │   ├── model/
│   │   ├── service/
│   │   └── web/
│   ├── src/main/resources/application.properties
│   └── data/                    # créé au premier lancement
│       ├── music/               # les MP3 importés
│       ├── playlists.json
│       └── covers.json
├── ui/                          # Interface WPF (.NET 8)
│   ├── BaddiePlayer.csproj
│   ├── App.xaml / App.xaml.cs
│   ├── MainWindow.xaml / MainWindow.xaml.cs
│   ├── ApiClient.cs
│   ├── Models.cs
│   ├── MusicPlayer.cs
│   ├── EditSongWindow.cs
│   ├── CursorHelper.cs          # plus utilisé (voir section 5)
│   ├── make_cursor.py           # génère mouse.cur
│   ├── make_icon.py             # génère app.ico
│   └── Assets/                  # images, curseur, icône, polices
├── diagramme.puml               # diagramme de classes (PlantUML)
└── README.md
```
 
---
 
## 4. Backend Java
 
Le backend est une application **Spring Boot** qui écoute sur le port **8080**. Il expose une API REST (des adresses qui renvoient des données JSON) utilisée par le frontend.
 
### Point d'entrée
 
| Fichier | Rôle |
|---|---|
| `BaddieApplication.java` | Démarre l'application Spring Boot. Ne contient que la méthode `main`. |
 
### Modèles (`model/`)
 
Ce sont des classes qui représentent les données. Elles ne contiennent pas de logique complexe.
 
| Fichier | Rôle |
|---|---|
| `Song.java` | Un titre : identifiant, titre, artiste, album, adresse de streaming, durée et numéro de CD (1 à 6). Déclaré comme `record`, donc immuable. |
| `ArtistDto.java` | Un artiste avec son nombre de titres, son nombre d'albums et la liste de ses albums. |
| `AlbumDto.java` | Un album avec son artiste, son nombre de titres et la liste de ses titres. |
| `Playlist.java` | Une playlist : un nom et une liste d'identifiants de titres. Elle gère l'ajout (sans doublon), la suppression et le réordonnancement. Elle ne copie pas les titres, elle ne fait que pointer vers eux. |
 
### Services (`service/`)
 
La logique métier est ici.
 
| Fichier | Rôle |
|---|---|
| `MusicLibrary.java` | Gère la bibliothèque. Au démarrage, il scanne `data/music/`, lit les tags ID3 de chaque MP3 avec **jaudiotagger** et construit la liste. Il attribue aussi un CD à chaque titre : soit celui choisi à la main, soit le suivant dans la rotation 1 à 6, pour que deux titres voisins n'aient pas le même CD. La modification d'un titre écrit les nouvelles infos dans les tags du fichier. Les CD choisis à la main sont sauvegardés dans `covers.json`. |
| `PlaylistLibrary.java` | Gère les playlists. Elles sont chargées depuis `playlists.json` au démarrage et sauvegardées à chaque changement. |
| `ConversionService.java` | Convertit les documents. Il choisit l'outil selon le couple de formats : LibreOffice pour DOCX/PPTX ↔ PDF, Calibre pour tout ce qui touche l'EPUB, et un PDF intermédiaire quand il n'existe pas de conversion directe (par exemple PPTX vers DOCX). Chaque conversion travaille dans un dossier temporaire et utilise un profil LibreOffice isolé, pour éviter les conflits avec une instance déjà ouverte. |
| `WebDownloadService.java` | Télécharge un média depuis un lien avec **yt-dlp**. Il vérifie que le lien est en `http` ou `https`, puis utilise `--` avant l'URL pour qu'elle ne soit jamais interprétée comme une option. Pour le mp3, il extrait l'audio ; pour le mp4, il prend la meilleure vidéo et le meilleur son. |
| `PlaylistImporter.java` | Télécharge une playlist ou un album YouTube, importe les MP3 dans la bibliothèque et crée une playlist en conservant l'ordre des pistes. |
| `ProcessRunner.java` | Lance les outils externes **sans passer par un shell** (pas de `cmd`), ce qui évite l'injection de commandes. Il impose une limite de temps et renvoie un message clair avec la commande d'installation si l'outil est introuvable. |
| `ToolStatusService.java` | Vérifie que yt-dlp, ffmpeg, LibreOffice et Calibre répondent, et renvoie leur état. Sert au diagnostic. |
 
### Contrôleurs REST (`web/`)
 
Un contrôleur reçoit les requêtes HTTP et appelle les services.
 
| Fichier | Adresses exposées |
|---|---|
| `LibraryController.java` | `GET /api/songs` · `GET /api/artists` · `POST /api/songs` (upload d'un MP3) · `PUT /api/songs/{id}` (modifier les infos) · `GET /api/songs/{id}/stream` (flux audio, avec gestion de l'avance rapide) |
| `PlaylistController.java` | `GET /api/playlists` · `POST /api/playlists` · `DELETE /api/playlists/{id}` · `PUT /api/playlists/{id}/songs/{songId}` · `DELETE /api/playlists/{id}/songs/{songId}` · `POST /api/playlists/{id}/reorder` |
| `ToolsController.java` | `POST /api/convert` (fichier + formats) · `POST /api/download` (lien + format) · `POST /api/download/import` (télécharge un MP3 et l'ajoute à la bibliothèque) |
| `ImportController.java` | `POST /api/import/youtube-playlist` (importe une playlist/album YouTube dans la bibliothèque et crée une playlist) |
| `StatusController.java` | `GET /api/tools/status` (état des outils externes) |
 
Les erreurs métier (format non supporté, lien invalide, outil manquant) sont renvoyées au frontend sous la forme `{"error": "message"}`, pour qu'elles s'affichent dans l'application.
 
### Configuration (`resources/application.properties`)
 
Ce fichier indique le port, la taille maximale des fichiers envoyés (200 Mo), le dossier de données et les chemins des outils externes (`soffice`, `ebook-convert`, `yt-dlp`, `ffmpeg`). Si un outil n'est pas dans le PATH, il suffit de mettre son chemin complet ici.
 
---
 
## 5. Frontend C# WPF
 
L'interface est en **WPF** (Windows Presentation Foundation), avec **.NET 8**. Elle ne fait que de l'affichage, de la lecture audio et des appels au backend.
 
### Fichiers
 
| Fichier | Rôle |
|---|---|
| `App.xaml` | Ressources globales : couleurs (`Maroon`, `Pink`, `White`, `Black`), police (`Pixel`), styles des boutons (`MaroonButton`, `HitButton`, `ImageButton`), des listes, des titres, de la barre de lecture et des listes déroulantes (`WhiteCombo`). |
| `App.xaml.cs` | Démarrage de l'application. Lance `backend\*.jar` s'il ne tourne pas déjà, attend qu'il réponde, le ferme à la sortie, et charge le curseur `mouse.cur`. |
| `MainWindow.xaml` | La disposition de la fenêtre. Tout est dessiné sur un canevas de 1006 × 1006 px, mis à l'échelle automatiquement. Contient ALL MUSIC, ARTISTS, PLAYLIST, À SUIVRE, Convertir, Convertir web et l'écran iPod. |
| `MainWindow.xaml.cs` | Navigation, appels au backend, recherche, imports, playlists, file « À suivre », menus contextuels, animation du CD, barre de progression, convertisseur et téléchargements. |
| `ApiClient.cs` | Toutes les requêtes HTTP vers le backend. Il lit aussi les messages d'erreur JSON pour les afficher proprement. |
| `Models.cs` | Les classes qui reçoivent les données JSON : `Song`, `AlbumDto`, `ArtistDto`, `PlaylistDto`. |
| `MusicPlayer.cs` | Le moteur de lecture. `PlayQueue` gère l'ordre de l'album, de l'artiste ou de la playlist en cours; `UpNextQueue` gère les titres ajoutés « à suivre ». `MusicPlayer` donne la priorité à cette dernière et utilise `MediaPlayer` de WPF pour lire les titres depuis le backend. |
| `EditSongWindow.cs` | La fenêtre « Modifier les infos » : titre, artiste, album et CD. Elle est créée dans le code, pas en XAML. |
| `CursorHelper.cs` | Ancienne tentative de fabriquer un curseur à partir d'un PNG en mémoire. Remplacée par un vrai fichier `.cur`. Le fichier n'est plus appelé, on peut le supprimer. |
| `make_cursor.py` | Script Python qui convertit `Assets/mouse.png` en `Assets/mouse.cur`. |
| `make_icon.py` | Script Python qui fabrique `Assets/app.ico` (icône multi-tailles) à partir d'une image. |
| `BaddiePlayer.csproj` | Fichier de configuration du projet : cible .NET 8 Windows, WPF, icône de l'application, et liste des ressources à embarquer dans l'exe (images, curseur, polices). |
 
### Dossier `Assets/`
 
| Contenu | Utilisation |
|---|---|
| `bg2.png` | Fond léopard de la bibliothèque |
| `lecteur.png` | Image de l'iPod (le lecteur entier) |
| `cd/1.png` à `cd/6.png` | Les six CD qui tournent pendant la lecture |
| `play.png`, `pause.png`, `next.png`, `before.png` | Icônes de la molette (en pratique, les zones cliquables sont des boutons transparents placés sur l'image de l'iPod) |
| `back.png` | Icône de retour, si elle est utilisée |
| `heart.png` | Ancien curseur de barre de lecture en forme de cœur (non utilisé dans la version iPod) |
| `mouse.png` / `mouse.cur` | Image source et curseur réel de l'application |
| `app.ico` | Icône de l'application (fichier `.exe`, raccourci, barre des tâches) |
| `Fonts/` | Dossier prévu pour la police Sixtyfour (voir section 12) |
 
---
 
## 6. Diagrammes
 
Les diagrammes ci-dessous sont écrits en **Mermaid** : GitHub les affiche directement dans le README. Le diagramme de classes complet, en PlantUML, est aussi dans `diagramme.puml`.
 
### 6.1 Diagramme de classes
 
```mermaid
classDiagram
    direction LR
 
    class MusicLibrary {
        +listSongs() List~Song~
        +uploadSong(file) Song
        +updateSong(id, title, artist, album, cd) Song
        +listArtists() List~ArtistDto~
        +fileOf(id) Path
        +importFile(src) Song
    }
    class PlaylistLibrary {
        +list() List~Playlist~
        +createPlaylist(name) Playlist
        +deletePlaylist(id)
        +addSong(pid, sid) Playlist
        +removeSong(pid, sid) Playlist
        +reorder(pid, from, to) Playlist
    }
    class Playlist {
        +UUID id
        +String name
        +List~UUID~ songIds
        +addSong(songId)
        +removeSong(songId)
        +reorder(from, to)
    }
    class Song {
        +UUID id
        +String title
        +String artist
        +String album
        +String sourceUri
        +int durationSec
        +int cd
    }
    class ArtistDto {
        +UUID id
        +String name
        +int numberOfSongs
        +int numberOfAlbums
    }
    class AlbumDto {
        +UUID id
        +String name
        +String artistName
        +int numberOfSongs
    }
    class ConversionService {
        +convert(file, from, to) Result
    }
    class WebDownloadService {
        +download(url, format) Path
        +downloadPlaylist(url) Path
    }
    class PlaylistImporter {
        +importYoutubePlaylist(url) Result
    }
    class ImportController {
        +youtube(body) Result
    }
    class ProcessRunner {
        +run(command, workDir, timeout, hint)$
        +resolve(configured, candidates)$
    }
    class ToolStatusService {
        +status() Map
    }
    class LibraryController
    class PlaylistController
    class ToolsController
    class StatusController
    class MusicPlayer {
        +Play(songs, start)
        +PlayFromUpNext(song)
        +Resume()
        +Pause()
        +Next(auto)
        +Previous()
        +HasSource bool
        +Position TimeSpan
    }
    class PlayQueue {
        +Load(songs, start)
        +SetShuffle(on)
        +Next(auto) Song
        +Previous() Song
        +Current Song
        +Shuffle bool
        +Repeat RepeatMode
    }
    class UpNextQueue {
        +Enqueue(song)
        +PlayNext(song)
        +Dequeue() Song
        +RemoveAt(index)
        +Move(from, to)
        +Clear()
        +Count int
        +Items IReadOnlyList~Song~
    }
    class ApiClient {
        +GetSongsAsync()
        +UploadSongAsync(path)
        +UpdateSongAsync(id, ...)
        +ConvertAsync(path, from, to)
        +DownloadFromWebAsync(url, format)
        +DownloadAndImportAsync(url)
        +ImportYoutubePlaylistAsync(url)
    }
    class MainWindow {
        +ShowPlayer()
        +ShowLibrary()
        +ShowQueue()
        +ChangeCd(song)
    }
 
    PlaylistLibrary "1" o-- "*" Playlist
    MusicLibrary "1" o-- "*" Song
    Playlist "1" o-- "*" Song : référence par id
    AlbumDto "1" o-- "1..*" Song
    ArtistDto "1" o-- "1..*" AlbumDto
    ConversionService ..> ProcessRunner
    WebDownloadService ..> ProcessRunner
    PlaylistImporter ..> WebDownloadService
    PlaylistImporter ..> MusicLibrary
    PlaylistImporter ..> PlaylistLibrary
    ImportController ..> PlaylistImporter
    LibraryController ..> MusicLibrary
    PlaylistController ..> PlaylistLibrary
    ToolsController ..> ConversionService
    ToolsController ..> WebDownloadService
    ToolsController ..> MusicLibrary
    StatusController ..> ToolStatusService
    ToolStatusService ..> ConversionService
    ToolStatusService ..> WebDownloadService
    ToolStatusService ..> ProcessRunner
    MusicPlayer *-- PlayQueue
    MusicPlayer *-- UpNextQueue
    MusicPlayer ..> Song
    MainWindow ..> MusicPlayer
    MainWindow ..> ApiClient
    MainWindow ..> EditSongWindow
    ApiClient ..> LibraryController : REST
    ApiClient ..> PlaylistController : REST
    ApiClient ..> ToolsController : REST
    ApiClient ..> ImportController : REST
```
 
### 6.2 Diagramme de séquence : lecture et file « À suivre »
 
```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant W as MainWindow
    participant P as MusicPlayer
    participant C as PlayQueue
    participant Q as UpNextQueue
    participant B as Backend (REST)
    participant L as MusicLibrary
 
    U->>W: Double-clic sur un titre
    W->>P: Play(songs, index)
    P->>C: Load(songs, index)
    P->>B: GET /api/songs/{id}/stream
    B->>L: fileOf(id)
    L-->>B: chemin du MP3
    B-->>P: flux audio (audio/mpeg)
    P-->>W: SongChanged(song)
    W->>W: ChangeCd : le CD glisse
    W->>W: Affiche titre et artiste
    P-->>W: PlayingChanged(true)
    W->>W: Le CD se met à tourner
    opt Ajouter depuis la bibliothèque ou la vue artiste
        U->>W: Clic droit : « Lire ensuite » ou « Ajouter à la file »
        W->>Q: PlayNext(song) ou Enqueue(song)
        Q-->>W: Changed
        W->>W: Rafraîchir la page « À suivre »
    end
    opt Fin du titre
        P->>P: Next(auto = true)
        alt Répétition du titre activée sur le contexte en cours
            P->>P: Relancer le titre courant
        else File « À suivre » non vide
            P->>Q: Dequeue()
            P->>B: GET /api/songs/{id}/stream
            B->>L: fileOf(id)
            L-->>B: chemin du MP3
            B-->>P: flux audio
        else File vide
            P->>C: Next(auto = true)
            C-->>P: Titre suivant du contexte (ou fin)
        end
    end
    loop Toutes les 250 ms
        W->>P: Position / Duration
        W->>W: Met à jour la barre et le temps
    end
```
 
### 6.3 Diagramme de séquence : convertir un document
 
```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant W as MainWindow
    participant A as ApiClient
    participant C as ToolsController
    participant S as ConversionService
    participant X as LibreOffice / Calibre
 
    U->>W: Choisit un fichier et les formats
    U->>W: Clique sur « Télécharger »
    W->>A: ConvertAsync(path, from, to)
    A->>C: POST /api/convert (multipart)
    C->>S: convert(file, from, to)
    alt Conversion directe
        S->>X: soffice --convert-to / ebook-convert
    else Pas de conversion directe
        S->>X: étape 1 : vers PDF
        S->>X: étape 2 : PDF vers le format demandé
    end
    X-->>S: fichier produit
    S-->>C: fichier et nom
    C-->>A: 200 + fichier en pièce jointe
    A-->>W: octets + nom
    W->>U: Boîte « Enregistrer sous »
```
 
### 6.4 Diagramme d'activité : téléchargement et import depuis un lien
 
```mermaid
flowchart TD
    Start([Début]) --> Paste[Coller le lien]
    Paste --> Empty{Lien vide ?}
    Empty -- oui --> Err1[Message : colle un lien]
    Empty -- non --> Action{Action souhaitée ?}
    Action -- Télécharger un média --> Format[Choisir mp3 ou mp4]
    Format --> Download[POST /api/download]
    Action -- Ajouter un MP3 à l'app --> CheckMp3{Format mp3 ?}
    CheckMp3 -- non --> ErrFormat[Choisir mp3 pour l'ajouter à la bibliothèque]
    CheckMp3 -- oui --> AddSong[POST /api/download/import]
    Action -- Importer une playlist ou un album --> ImportPlaylist[POST /api/import/youtube-playlist]
    Download --> Valid{Lien http/https<br/>avec hôte présent ?}
    AddSong --> Valid
    ImportPlaylist --> Valid
    Valid -- non --> Err2[Erreur 400 : lien invalide]
    Valid -- oui --> Tool{yt-dlp trouvé ?}
    Tool -- non --> Err3[Erreur : installer yt-dlp et ffmpeg]
    Tool -- oui --> Run[yt-dlp télécharge<br/>et convertit]
    Run --> Done{Fichier produit ?}
    Done -- non --> Err4[Erreur : aucun fichier]
    Done -- oui --> Result{Action choisie ?}
    Result -- Télécharger --> Save[Boîte « Enregistrer sous »]
    Result -- Ajouter un MP3 --> Library[Ajouter à la bibliothèque<br/>et éventuellement à une playlist]
    Result -- Playlist / album --> CreatePlaylist[Importer les titres<br/>et créer la playlist]
    Save --> End([Fin])
    Library --> End
    CreatePlaylist --> End
    Err1 --> End
    ErrFormat --> End
    Err2 --> End
    Err3 --> End
    Err4 --> End
```
 
### 6.5 Diagramme d'activité : démarrage de l'application
 
```mermaid
flowchart TD
    Start([Lancement de BaddiePlayer.exe]) --> Port{Port 8080<br/>déjà ouvert ?}
    Port -- oui --> Ui[Afficher l'interface]
    Port -- non --> Find{Un .jar dans<br/>backend\\ ?}
    Find -- non --> Msg1[Message : backend introuvable]
    Find -- oui --> Java[Lancer java -jar]
    Java --> Wait{Répond sur 8080<br/>dans les 30 s ?}
    Wait -- oui --> Ui
    Wait -- non --> Msg2[Message : backend arrêté ou ne répond pas]
    Msg1 --> Ui
    Msg2 --> Ui
    Ui --> Load[Charger la bibliothèque]
    Load --> Exit([Fermeture : arrêt du backend])
```
 
---
 
## 7. Outils, API et bibliothèques utilisés
 
### Langages et frameworks
 
| Technologie | Où | Pourquoi |
|---|---|---|
| **Java** (JDK 25) | Backend | Langage du backend; cette version est requise par la configuration Maven. |
| **Spring Boot** (version indiquée dans `pom.xml`) | Backend | Serveur web, API REST, injection des services. |
| **Maven** | Backend | Compilation et création du `.jar`. |
| **C#** | Frontend | Langage de l'interface. |
| **.NET 8** (SDK et runtime) | Frontend | Plateforme d'exécution et de compilation. |
| **WPF** (Windows Presentation Foundation) | Frontend | Interface graphique : fenêtres, styles, animations, lecteur audio. |
| **Python 3** | Scripts | Fabrication de l'icône et du curseur. |
 
### Bibliothèques
 
| Bibliothèque | Où | Rôle |
|---|---|---|
| **jaudiotagger** (`net.jthink`) | Backend | Lecture et écriture des tags ID3 des MP3 (titre, artiste, album, durée). |
| **Jackson** (inclus avec Spring) | Backend | Lecture et écriture des fichiers JSON (playlists, covers). |
| **System.Net.Http / System.Net.Http.Json** | Frontend | Appels HTTP vers le backend. |
| **System.Windows.Media.MediaPlayer** | Frontend | Lecture audio des titres. |
| **Pillow** (Python) | Scripts | Conversion d'images en icône `.ico` et en curseur `.cur`. |
 
### Outils externes (à installer séparément)
 
| Outil | Utilisé pour | Installation |
|---|---|---|
| **LibreOffice** | Conversion DOCX/PPTX ↔ PDF | `winget install TheDocumentFoundation.LibreOffice` |
| **Calibre** (`ebook-convert`) | Conversion EPUB | `winget install calibre.calibre` |
| **yt-dlp** | Téléchargement de médias depuis un lien | `winget install yt-dlp.yt-dlp` |
| **ffmpeg** | Conversion audio/vidéo (utilisé par yt-dlp) | `winget install Gyan.FFmpeg` |
| **Deno** (optionnel) | Requis par yt-dlp pour certains sites, comme YouTube | `winget install DenoLand.Deno` |
 
### Services et ressources externes
 
- **Sites de médias** : les liens que tu colles sont interrogés via yt-dlp. Le projet n'utilise aucune clé d'API.
- **Google Fonts** : source de la police Sixtyfour (téléchargée manuellement).
- **Penpot** : outil de maquettage utilisé pour dessiner l'interface.
---
 
## 8. Installation
 
### Prérequis
 
- Windows 10 ou 11, 64 bits.
- **JDK 25** (version ciblée par le backend Maven).
- **.NET 8 SDK** (pour compiler le frontend).
- **Maven** (pour compiler le backend).
- Les outils externes du tableau ci-dessus.
### Installer tout avec winget
 
Dans PowerShell :
 
```powershell
winget install EclipseAdoptium.Temurin.25.JDK
winget install Microsoft.DotNet.SDK.8
winget install Apache.Maven
winget install TheDocumentFoundation.LibreOffice
winget install calibre.calibre
winget install yt-dlp.yt-dlp
winget install Gyan.FFmpeg
winget install DenoLand.Deno
```
 
Fermez ensuite **complètement** PowerShell et VS Code, puis rouvre-les. Sans ça, Windows ne voit pas les nouveaux programmes.
 
### Vérifier les outils
 
Lance le backend (voir section 9), puis ouvre :
 
```
http://localhost:8080/api/tools/status
```
 
Chaque outil doit afficher `OK`. Un outil marqué `INTROUVABLE` n'est pas dans le PATH : indique son chemin complet dans `backend/src/main/resources/application.properties`.
 
---
 
## 9. Lancer le projet en développement
 
### Backend
 
```powershell
cd backend
mvn spring-boot:run
```
 
Le serveur démarre sur `http://localhost:8080`. Les fichiers sont créés dans `backend/data/`.
 
### Frontend
 
Dans un second terminal :
 
```powershell
cd ui
dotnet run
```
 
Si le backend tourne déjà, l'application le détecte et ne le relance pas.
 
---
 
## 10. Créer l'application Windows (.exe)
 
Le but est d'avoir une application qu'on lance par double-clic, sans terminal.
 
**1. Construire le backend en `.jar`**
 
```powershell
cd backend
mvn clean package -DskipTests
```
 
Le fichier se trouve dans `backend\target\baddie-player-0.1.0.jar`.
 
**2. Produire l'application**
 
```powershell
cd ui
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
 
Le résultat est dans `ui\bin\Release\net8.0-windows\win-x64\publish\`.
 
**3. Ajouter le backend à côté de l'exe**
 
```
publish\
├── BaddiePlayer.exe
└── backend\
    └── app.jar          ← copie de baddie-player-0.1.0.jar, renommée
```
 
Le nom du `.jar` n'a pas d'importance : l'application prend le premier `.jar` trouvé dans `backend\`. Le dossier `data\` est créé dans `backend\` au premier lancement, et tes musiques et playlists y restent même si tu remplaces l'exe.
 
**4. Lancer**
 
Double-clique sur `BaddiePlayer.exe`. Pour un raccourci sur le bureau : clic droit, **Envoyer vers > Bureau (créer un raccourci)**.
 
Le backend a besoin de **Java 25** sur le PC qui lance l'application, car il s'exécute avec `java -jar`.
 
---
 
## 11. Particularités du projet
 
### Le lecteur iPod
L'écran de lecture n'est pas une fenêtre classique : c'est l'image d'un iPod (`lecteur.png`), avec des zones cliquables invisibles placées sur la molette et l'écran. Le titre, le temps et la barre de progression sont dessinés par-dessus l'image. Les positions sont donc en coordonnées de l'image elle-même (371 × 673 px), et non en pixels de l'écran.
 
### Le CD qui tourne et glisse
Le CD est une image qui tourne avec une animation de rotation WPF, continue pendant la lecture et figée en pause. Au changement de titre, deux animations de translation se suivent : l'ancien CD sort, puis le nouveau entre avec un effet de rebond (`BackEase`). Le CD est coupé à l'intérieur de l'écran grâce à `ClipToBounds`, pour qu'il n'empiète pas sur le reste de l'iPod.
 
### Les MP3 et leurs tags
Les informations d'un titre ne sont pas stockées dans une base de données : elles viennent des tags ID3 du fichier. Modifier un titre dans l'application modifie donc le fichier lui-même. Les artistes et les albums sont calculés à partir de ces tags. Le seul élément stocké à part est le CD choisi (`covers.json`).
 
### Le curseur personnalisé
WPF n'accepte que les fichiers `.cur` ou `.ani` pour les curseurs. J'ai d'abord essayé de fabriquer le curseur à partir d'un PNG en mémoire (`CursorHelper.cs`), mais Windows ne l'acceptait pas. La solution est un vrai fichier `.cur`, créé une fois avec `make_cursor.py` : c'est une image au format icône, avec le point chaud (la pointe de la flèche) indiqué dans l'en-tête du fichier. Le curseur est ensuite chargé par `App.xaml.cs` avec `Mouse.OverrideCursor`, donc il s'applique partout dans l'application.
 
### L'icône de l'application
L'icône est un fichier `.ico` contenant plusieurs tailles (16 à 256 px), créé par `make_icon.py` à partir d'une image carrée. Elle est déclarée dans `BaddiePlayer.csproj` avec `<ApplicationIcon>`, ce qui la donne au `.exe`, au raccourci et à la barre des tâches. Pour changer d'icône, il suffit de modifier le chemin de l'image dans `make_icon.py`, de relancer le script, puis de recompiler.
 
### Les scripts Python
Ces deux scripts ne sont utilisés qu'une fois, pendant le développement. Ils ne font pas partie de l'application :
- `make_icon.py` : image → `app.ico`
- `make_cursor.py` : `mouse.png` → `mouse.cur`
Ils utilisent **Pillow**, installé avec `python -m pip install pillow`.
 
### Lancement automatique du backend
Dans la version `.exe`, l'application lance elle-même `java -jar` avec le backend, et le ferme quand on quitte. L'exe vérifie d'abord que le port 8080 n'est pas déjà occupé, pour ne pas lancer deux backends. Si le backend s'arrête au démarrage, un message indique de le lancer à la main pour voir l'erreur.
 
### Gestion des processus externes
Les outils externes sont lancés avec `ProcessBuilder`, en liste d'arguments et jamais en chaîne de commande. C'est plus sûr : un lien ou un nom de fichier ne peut pas être interprété comme une commande shell. Chaque appel a une limite de temps : 3 minutes pour LibreOffice, 5 minutes pour Calibre, 10 minutes pour yt-dlp.
 
---
 
## 12. État actuel et limites connues
 
- **Pas de suite de tests automatisés pour le moment.** Les commandes de build vérifient la compilation, mais les parcours de l'interface et les intégrations avec les outils externes doivent être testés manuellement.
- **La file « À suivre » n'est pas persistante.** Elle est gardée en mémoire par l'interface et est perdue à la fermeture de l'application.
- **L'import d'une playlist YouTube n'est pas transactionnel.** Si un téléchargement ou une importation échoue en cours de route, une playlist ou une partie des titres peut rester dans la bibliothèque.
- **Les téléchargements et imports web dépendent de yt-dlp, ffmpeg et des changements des sites concernés.** Certaines vidéos ou playlists peuvent être privées, indisponibles ou non prises en charge.
- **La conversion PDF vers DOCX ou PPTX est de qualité moyenne.** LibreOffice ne reconstruit pas toujours fidèlement les mises en page complexes.
- **Modifier un titre pendant qu'il joue** : le nouveau nom n'apparaît qu'à la lecture suivante.
- **Écriture des tags pendant la lecture** : sous Windows, l'écriture peut échouer si le fichier est ouvert par le lecteur. Mets la lecture en pause ou change de titre, puis réessaie.
- **Les numéros de CD sont limités à 6**, car il n'y a que six images.
- **Ce projet est une base pour un autre projet** sur lequel je travaille actuellement et qui sera incroyable pour toutes mes lectrice, il sera énormément inspiré de celui ci
---
 
## 13. Avertissement légal
 
Pour des raisons légales, je suis obligée de preciser que le téléchargement depuis un lien ne doit servir qu'à récupérer des contenus dont vous avez les droits, ou que la plateforme autorise explicitement à télécharger. Respectez les conditions d'utilisation des sites concernés et le droit d'auteur de votre pays. Le projet est fourni à titre d'apprentissage et personnel.
