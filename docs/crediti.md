# Crediti e licenze

| Risorsa | Tipo | Dove | Fonte | Licenza |
|---|---|---|---|---|
| Fredoka (Regular 400, SemiBold 600) | Font | `Assets/Art/Fonts/Fredoka-*.ttf` (+ font asset SDF di TextMesh Pro generati dal progetto) | Google Fonts — https://fonts.google.com/specimen/Fredoka (Copyright 2016 The Fredoka Project Authors) | SIL Open Font License 1.1 (`Assets/Art/Fonts/Fredoka-OFL.txt`), uso commerciale consentito |
| TMP Essential Resources | Shader, impostazioni, font di riserva | `Assets/TextMesh Pro/` | Unity (pacchetto `com.unity.ugui`) | Unity Companion License |
| Liberation Sans (dentro TMP Essential Resources) | Font di riserva di TextMesh Pro | `Assets/TextMesh Pro/Fonts/` | Red Hat / Google | SIL Open Font License 1.1 (`LiberationSans - OFL.txt`) |
| EmojiOne (dentro TMP Essential Resources) | Sprite di esempio di TextMesh Pro (non usati dal gioco) | `Assets/TextMesh Pro/Sprites/` | EmojiOne | CC BY 4.0 (`EmojiOne Attribution.txt`) |
| Google Mobile Ads Unity Plugin 11.7.0 (ErNa-013) | Plugin annunci con premio e consenso UMP | pacchetto `com.google.ads.mobile` (registro OpenUPM, `Packages/manifest.json`), impostazioni in `Assets/GoogleMobileAds/` | Google — https://github.com/googleads/googleads-mobile-unity | Apache License 2.0 |
| External Dependency Manager 2.1.1 | Risolve le librerie Android del plugin (Gradle) | pacchetto `com.unity.external-dependency-manager` (dipendenza del plugin) | Unity / Google | Apache License 2.0 |
| Material Symbols Rounded | Icone segnaposto | `Assets/Art/Icons/*.png` (generate da `Tools/Art/make_icons.py`) | Google — https://github.com/google/material-design-icons | Apache License 2.0, uso commerciale consentito |

Icone Material ancora usate (nome asset ← simbolo), finché arrivano i disegni: story ← menu_book, game_plumber ← plumbing, game_trafficjam ← directions_car, water_drop ← water_drop, fork ← call_split, palette ← palette.
Dall'ErNa-005 le icone dell'interfaccia (indietro, impostazioni, annulla, ricomincia, aiuto, lucchetto, suono, vibrazione, lingua, rubinetto, fulmine…) sono disegni di Gemini: le icone Material corrispondenti sono state rimosse.

**Grafica disegnata con Google Gemini** su richiesta del team (uso secondo i termini di Google per i contenuti generati con Gemini, da verificare per l'uso commerciale prima della pubblicazione). Gli originali sono in `ArtSource/` e non vengono mai modificati:
- interfaccia: `ArtSource/UI/ui_1..8_*.png` (pulsanti, pannelli, caselle, stelle, icone) → `Assets/Art/UI/` con `Tools/Art/make_ui_art.py`;
- schede della Home: `ArtSource/Cards/Idraulico.png`, `Trafic.png` → `Assets/Art/Cards/card_plumber.png`, `card_trafficjam.png` con lo stesso script;
- fonti e arrivi dell'Idraulico: `ArtSource/Plumber/Fonte_1..4.png`, `Arrivo_1..4.png` → `Assets/Art/Plumber/` con `Tools/Art/make_plumber_art.py`;
- veicoli e ostacoli di Traffic jam (TJ-002): `ArtSource/TJ/1..4.png` → `Assets/Art/TrafficJam/` con `Tools/Art/make_trafficjam_art.py`;
- Pino (PG-002, disegni forniti dall'utente): `ArtSource/PG/1..6.png` → `Assets/Art/Penguin/` con `Tools/Art/make_penguin_art.py`; scheda `ArtSource/Cards/PG.png` → `card_penguin.png`.
- Cami (CM-001): disegni forniti dall'utente (Gemini): `ArtSource/CM/CM_Cami.png`, `CM_Bird.png`, `CM.png` → `Assets/Art/Chameleon/` e `Assets/Art/Cards/card_chameleon.png` con `Tools/Art/make_chameleon_art.py`; l'icona è disegnata dal codice.
Riferimento di stile previsto in `ArtSource/Reference/` (non ancora presente).

Generati dal progetto, nessuna licenza esterna: cornice delle schede della Home e pillole (`UiKitGenerator`, `Assets/Art/UI/Generated/`), tubi, acqua, ombre e gocce dell'Idraulico (`PipeSprites`, `WaterGraphic`), terreni e sfondi dei temi (`ThemeArt`), shader dei pulsanti disattivati (`Assets/Art/Shaders/UiDesaturate.shader`).

Audio: effetti sonori generati dal nostro codice (`Tools/Audio/make_sfx.py`, ErNa-012), nessun asset di terze parti. Musiche (ErNa-015): 4 brani generati con **Suno** dall'utente (piano Pro, uso commerciale consentito); originali WAV in `ArtSource/Music/` (Home, plumber, TJ, Pino; fuori da git, mai modificati) → loop `Assets/Resources/Audio/Music/Music_*.ogg` con `Tools/Audio/make_music_loops.py`.
