# Update ErNa-015 — Musiche (Home, Idraulico, Traffic jam, Pino)

Ambito: **Core** (audio). Non lanciare insieme ad altri update che toccano il Core.

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- I piccoli problemi si aggirano; se un problema è grave, riporta la parte interessata all'ultima versione funzionante.
- **Non creare file di note** (`Note-*.md` o simili). Scelte e problemi vanno solo nel riepilogo finale, come messaggio.
- Commit e push su `main` solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor di Unity è aperto, lavora su una copia in `Logs/BatchCopy/`.
- **Non costruire APK né AAB e non cambiare il version code**: lo fa l'utente.
- Il riepilogo finale è solo un messaggio.

## File di partenza
Cartella `ArtSource\Music\` (se non c'è, cerca in `ArtSource\Audio\Music\`). Ci sono 4 brani WAV generati con Suno (piano Pro, uso commerciale consentito):

| File (nome indicativo) | Uso | Nome finale |
|---|---|---|
| `home` | Home e menu | `Music_Home` |
| `plumber` | Idraulico | `Music_Plumber` |
| `tj` | Traffic jam | `Music_TrafficJam` |
| `pino` | Pino | `Music_Penguin` |

I nomi dei file possono avere maiuscole, spazi o suffissi diversi: riconoscili dal nome. **Gli originali WAV non vanno modificati né spostati.**

## Parte 1 — Preparare i loop
Lavora su copie, con uno script Python in `Tools/Audio/` (per esempio `make_music_loops.py`), riutilizzabile se l'utente cambia i brani.
1. Analizza ogni brano: durata, tempo (BPM), eventuali silenzi iniziali e finali, introduzione o finale con dissolvenza.
2. Togli silenzio iniziale e finale, e l'eventuale dissolvenza finale.
3. Trova un punto di loop pulito: inizio e fine su **un numero intero di battute**, con energia e armonia simili ai due capi. Tieni il brano **il più lungo possibile** (obiettivo 2–3 minuti; non accorciare sotto i 90 secondi se non serve), per non renderlo ripetitivo.
4. Nella giunzione applica un breve **incrocio di dissolvenza** (circa 50–200 ms) in modo che la fine si colleghi all'inizio senza clic né salti di volume.
5. **Normalizza il volume percepito** dei 4 brani allo stesso livello (loudness, per esempio −16/−18 LUFS), lasciando margine sui picchi, così nessuno risulta più forte degli altri.
6. Esporta in **OGG Vorbis** di buona qualità (circa 160 kbps o qualità 6), stereo, 44,1 kHz, con i nomi finali della tabella, nella cartella delle musiche del gioco (`Assets/Audio/Music/` o quella già usata dal gestore audio).

## Parte 2 — Repository
- I WAV originali sono grandi (circa 30 MB l'uno): **escludili da git** aggiungendo la loro cartella a `.gitignore`. In git vanno solo gli OGG pronti e lo script.
- Se i WAV risultano già tracciati, toglili dall'indice (`git rm --cached`) senza cancellarli dal disco.

## Parte 3 — Import in Unity
Impostazioni di import per ogni musica:
- **Load Type:** Streaming.
- **Compression Format:** Vorbis, qualità circa 60–70%.
- Preload Audio Data disattivato; Force To Mono disattivato.
- Collega ogni brano alla sua schermata nel gestore audio del Core (Home, Idraulico, Traffic jam, Pino), usando il collegamento già previsto (*Audio > Importa suoni*, se è quello che li registra).
- La musica va in **loop** e passa da una all'altra con la dissolvenza già presente nel gestore.

## Parte 4 — Volumi
1. Regola il volume della musica rispetto agli effetti: la musica deve stare **sotto** gli effetti (indicativamente musica intorno a −10/−12 dB rispetto agli effetti), così tocchi, vittorie ed errori restano ben udibili.
2. Durante gli annunci la musica è già in pausa (ErNa-013): controlla che riparta correttamente.
3. Gli interruttori separati di musica ed effetti restano come sono.

## Parte 5 — Controlli
1. **Validatore:** aggiungi un controllo che le 4 musiche esistano, siano collegate al gestore e abbiano Load Type Streaming e compressione Vorbis.
2. **Test:** aggiungi un test che verifichi che ogni schermata abbia la sua musica assegnata. I test esistenti devono restare verdi. 0 warning.
3. Commit e push (messaggio tipo `ErNa-015: musiche in loop e volumi`).

## Da non toccare
Effetti sonori, regole di gioco, annunci, consenso, grafica, salvataggi, testi.

## Riepilogo finale (solo messaggio)
- Per ogni brano: durata originale, durata del loop, BPM stimato, punto di taglio, peso dell'OGG.
- Livello di volume scelto per musica ed effetti.
- Scelte fatte e problemi incontrati (per esempio brani senza un punto di loop pulito).
- Test, controlli del validatore e hash del commit.
- Cosa deve ascoltare l'utente sul telefono: giunzione del loop (nessun clic o salto), passaggio tra le musiche, equilibrio con gli effetti, ripresa dopo un annuncio.