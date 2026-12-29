# Resolver Master — WIP

Stato aggiornato al 29/12/2026 (CM-002). Leggere prima [WIP_Comuni](../x-Comuni/WIP_Comuni.md). Gli esiti citati sono precedenti; questa ricognizione è documentale.

## Stato e architettura implementati

- Raccolta puzzle Android verticale con quattro moduli giocabili: **Idraulico**, **Traffic jam**, **Pino**, **Cami** (CM-001). Storia, Challenge progressiva e Sfida del giorno; IT/EN, tutorial, annulla, suggerimenti, audio e impostazioni persistenti.
- Una scena `Assets/Scenes/Main.unity`; `AppBootstrap`/`AppServices`, schermate a pila e UI uGUI/TMP. Assembly `Core` indipendente da `Games`, più `Editor` e `Tests.EditMode`; moduli scoperti da `GameRegistry` tramite reflection.
- Regole/generatori/solver C# separati dalle viste: rotazione e flusso dell'acqua, trascinamento dei veicoli, scivolamento dei pinguini, colore che si allarga (A* esatto). Livelli Storia precalcolati in JSON; Challenge deterministiche con coda di generazione.
- Implementati temi e grafica dei giochi, musica/SFX, correzioni di avvio audio, premi e ripresa delle sfide. Consolidamenti 04–06: policy nelle Impostazioni, consenso e revoca, salvataggi recuperabili, backup selettivo, ricevuta autonoma per ogni rewarded e callback tardive idempotenti.

## Parametri effettivi e vincoli

| Ambito | Valori / fonte |
|---|---|
| Android | Unity 6000.0.85f1, IL2CPP ARM64, API 26–36; `com.eebbproduction.resolvermaster`, 1.0.0, code **3**; `ProjectSettings` |
| Storia | **117** livelli Idraulico (13 capitoli), **90** Traffic jam, **90** Pino e **90** Cami (10 capitoli ciascuno), 9 livelli/capitolo; `Assets/Resources/Games/*/*_story.json` |
| Stelle | 3 al minimo di mosse; 2 fino a minimo + max(30%, 2); altrimenti 1; con hint massimo 2; `StarRating.cs` e `PuzzleConfig.asset` |
| Challenge | 3 annulla per run, un Continua rewarded; cambio livello solo prima di muovere, escluso dalla giornaliera; `ChallengeRun.cs`. ErNa-021: curva `challengeDifficulty` alzata (primo livello 8–10 mosse nei tre giochi, minimo dei gradini mai in discesa; Traffic jam 10–13 dal gradino 7 per i tempi di generazione); tabelle in `*Difficulty.Challenge()` e `*Config.asset` |
| Giornaliera | 5 livelli, massimo 15 stelle, un tentativo/giorno per gioco, seed dalla data locale; nessun server/orologio affidabile; `DailyChallenge.cs`. ErNa-021: gradini dalla tabella separata `dailyDifficulty` (= vecchia tabella Challenge, invariata; `IChallengeSource.DailyTable`) |
| ADV | Rewarded volontari per hint/continua/cambio livello/salvavita giornaliero, sempre dopo il popup di conferma (ErNa-020: `RewardedAdGate` + `AdConfirmPanel` nel Core; nessun popup se l'annuncio non è pronto); watchdog 8 s dopo lifecycle osservato, retry caricamento 30 s; `AdConfig.asset` |
| Promemoria | Notifica locale facoltativa della sfida del giorno alle 18:00 (GUIDELINES 7c) |
| Aggiornamento | Play In-App Updates immediato, obbligatorio (GUIDELINES 7c) |
| Persistenza | Schema **1**, `save.json` più `.bak`/`.tmp`; backup limitato ai tre file, esclusi SDK e consenso |

Core non dipende dai singoli giochi; riusare i contratti esistenti. Preservare chiavi/ID dei livelli, GUID, versioni e firma. Pubblico dichiarato 13+, limite annunci T impostato prima dell'inizializzazione. APK/Development usano unità pubblicitarie di test; AAB usa ID reali: non dedurre il comportamento nativo dal mock Editor.

## Ultime verifiche e problemi aperti

- CM-002 (29/12/2026): 7 sfondi e sasso disegnato di Cami, musica `Music_Chameleon`, capitoli 8–10 di Traffic jam/Pino/Cami (livello 90: 32, 22, 35 mosse), Storia senza «min», promemoria della sfida, aggiornamento forzato, validatore contro pubblicità non richieste (nessuna ce n'era). **Da provare sul telefono:** permesso e arrivo della notifica; aggiornamento forzato con due version code su test interno o condivisione interna di Play (vale solo da chi ha già installato una versione con il controllo); lampadina e difficoltà dei livelli 64–90 (A* di Cami fino a 600.000 stati, poi via breve approssimata); sfondi e musica; tocco sulle caselle 8x10. La Play Console e l'informativa privacy vanno controllate per il permesso `POST_NOTIFICATIONS`. **140 EditMode pass, 0 fail; validatore 26/26, 0 errori/warning**; anteprime rigenerate, sfondi, livelli nuovi e schermate nuove controllati a vista.
- CM-001 (29/12/2026, Cami): quarto gioco completo (regole `docs/chameleon-regole.md`), Challenge con primo livello a 8 mosse.
- ErNa-021 (07/12/2026): Home con le sole schede (record Challenge e serie record, «—» se mancano; la scheda e GIOCA aprono solo la scelta della modalità); schermata modalità con Storia, Challenge (colore della scheda del gioco, pulsazione leggera) e nuova scheda Sfida del giorno; Challenge più difficile dall'inizio. **130 EditMode pass, 0 fail; validatore 22/22, 0 errori/warning**; anteprime `home_*`, `modes_*`, `challenge_first_*`, `tutorial_modes_*` controllate a vista. Prove Challenge in `docs/*-challenge.md` (Traffic jam: media ≤ 1,9 s, massimo 3,3 s per livello sul PC). Da provare sul telefono: tempi di generazione Traffic jam 7x9 e difficoltà percepita dei primi livelli.
- ErNa-020 (03/12/2026, popup di conferma prima dei rewarded): 125 EditMode pass, validatore 22/22; popup ancora da provare sul telefono.
- [Report comune 06](../x-Comuni/Audit/06_Report_Rewarded.md), dopo il fix `1f2f4e3`: 102 EditMode pass e validatore 20/20; APK debug Android riuscito (ultima build documentata).
- Riprodotte quattro failure rewarded prima del fix; testano anche earned tardivi/duplicati, worker thread, consenso, overlay e audio già in pausa. Non attestano AdMob nativo né risoluzione del difetto nella versione Play.
- Ancora necessari: audio sul telefono, consenso/revoca e tutti e tre i punti rewarded con annunci lunghi/background/store; restore/trasferimento e aggiornamento sopra la build Play. Correlare artefatto distribuito e logcat prima di attribuirgli il fix locale.
- Warning SDK/toolchain storici e policy pubbliche sul backup restano aperti; nessun aggiornamento delle dipendenze autorizzato da questa sintesi.

## Lavoro futuro e incongruenze

- **Approvato e completato:** moduli e aggiornamenti storici, fix audio e consolidamenti 04–06. Nessun ulteriore sviluppo applicativo risulta assegnato e incompleto; restano le verifiche indicate.
- **Proposte da valutare:** nuovi puzzle/contenuti, modifiche a difficoltà o architettura e pubblicazione dei testi privacy sul backup; nessuna approvazione implicita dai vecchi prompt.
- [Architettura](docs/architettura.md) conserva la descrizione Idraulico a 81 livelli: i JSON effettivi e le [regole aggiornate](docs/idraulico-regole.md) ne contengono 117. Le descrizioni iniziali di Traffic jam come «Prossimamente» sono superate dai moduli e dai livelli presenti.
- `PROGRESS` si apre con il consolidamento 02 e non riassume i fix 04–06: usare il Report 06 per lo stato rewarded attuale. Il watchdog non è un timeout assoluto della durata dell'annuncio; una semplice chiusura non dà diritto al premio.
- Dal 02/12/2026 il lavoro è sul `main` del repository proprio `ErNachos/ResolverMaster` (fast-forward dal vecchio `main` `a29abbe`), con ErNa-017/018/019, TJ-003 e version code 5; il monorepo Applicazioni è solo archivio.

## Approfondimenti

[Architettura](docs/architettura.md), [linee tecniche](GUIDELINES.md), regole [Idraulico](docs/idraulico-regole.md), [Traffic jam](docs/trafficjam-regole.md), [Pino](docs/penguin-regole.md), [Cami](docs/chameleon-regole.md) e relative tabelle livelli/Challenge in `docs/`. [Mandati](Prompt/), [registro storico](PROGRESS.md), [checklist rewarded](../x-Comuni/Guide/06_Rewarded_Android.md). I report trasversali restano in x-Comuni; eventuali nuovi report specifici vanno in `Prompt/Report/`.
