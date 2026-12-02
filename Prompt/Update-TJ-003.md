# Update TJ-003: Traffic jam, più colori e griglia più leggibile

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- Aggira i piccoli problemi. In caso di problemi gravi, riporta quella parte all'ultima versione funzionante e prosegui con le altre.
- Niente file di note (`Note-*.md`).
- Commit e push solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor è aperto, lavora su una copia in `Logs/BatchCopy/`.
- Non costruire APK/AAB e non cambiare il version code.
- Lascia fuori dai commit le modifiche locali a `ProjectSettings/*`, `Prompt/*` e `.claudesettings.json`.
- Riepilogo finale solo come messaggio.
- Se questo update viene lanciato dopo ErNa-017, parti dal suo ultimo commit.

## Prima di iniziare
Leggi le linee guida in `C:\Users\filip\Desktop\Progetti\x-Comuni\` (cartella con prefisso `12-`) e il catalogo `x-Core`, e rispettale. Non modificare i file in `x-Comuni`. Se non sono accessibili, prosegui e segnalalo.

---

## Problema
La griglia risulta confusionaria:
- le auto normali hanno solo pochi colori (rosa, grigio, giallo, beige), spesso ripetuti su veicoli vicini;
- il beige si confonde con le caselle e lo sfondo color sabbia;
- con auto e camion dello stesso colore affiancati, si fatica a distinguere dove finisce un veicolo.

---

## Parte 1: Più colori
- Porta i veicoli normali ad **almeno 7 colori** ben distinguibili. Punto di partenza, da aggiustare guardando le anteprime:

  | Colore | Tinta indicativa |
  |---|---|
  | Giallo | `#F6C52E` |
  | Verde | `#4FAE52` |
  | Viola | `#7B52AB` |
  | Rosa | `#EFA9D2` |
  | Arancione | `#F5922F` |
  | Bianco | `#F4F4F0` |
  | Grigio scuro | `#59626B` |

- Togli il **beige**.
- **Rosso e blu restano riservati** alle auto obiettivo. Nessun colore normale deve poterli ricordare: controlla in particolare l'arancione accanto al rosso e il viola accanto al blu. Se si confondono, sostituisci il colore (per esempio con un marrone).
- Vale per **auto e camion**.
- Crea le varianti partendo dagli sprite esistenti in `ArtSource/TJ/`, con uno script in `Tools/Art/`, senza chiedere nuove immagini. Ricolora solo la carrozzeria: contorni neri, finestrini, fari, ruote, occhi ed espressioni restano uguali. Niente aloni, bordi sporchi o perdita di ombre. Non modificare gli originali.
- Se anche il rimorchio dei camion è piatto e poco leggibile, aggiungi con lo script ombre o dettagli leggeri, nello stile cartoon, che lo facciano riconoscere come un solo veicolo.

## Parte 2: Assegnazione dei colori
- Due veicoli **che si toccano** non devono avere lo stesso colore, quando è possibile.
- In ogni livello usa i colori in modo equilibrato, senza uno che domina.
- Evita di affiancare colori simili tra loro.
- L'assegnazione è **deterministica** (varianti per tema e seed del Core): lo stesso livello ha sempre gli stessi colori.
- Un veicolo non cambia colore durante il livello, dopo "Annulla", "Ricomincia" o la ripresa di una partita salvata.
- Vale per Storia, Challenge e sfida del giorno.
- Se la logica di assegnazione può servire ad altri giochi, va nel Core.

## Parte 3: Contrasto della griglia
- Le auto devono staccare nettamente dalle caselle: rendi caselle vuote e fondo della griglia più calmi e uniformi, con meno texture e bordi meno evidenti.
- Controlla il contrasto in **tutti i temi** dei capitoli: nessun colore di auto deve confondersi con il fondo.
- Non cambiare layout della schermata, pulsanti o dimensioni delle griglie.

## Cosa non deve cambiare
- Schemi dei livelli, mosse minime, stelle, progressi salvati, regole.
- Le auto obiettivo e le uscite colorate.
- L'orientamento delle auto.

---

## Verifiche finali
- Aggiungi test: colori deterministici, rosso e blu mai assegnati ai veicoli normali, veicoli adiacenti di colore diverso.
- Tutti i test verdi, validatore OK, 0 warning.
- Genera le anteprime e **controllale a vista**: Storia livello 16, un livello 7x9 pieno, un livello con auto rossa e blu, e un livello per ogni tema. Correggi le tinte finché ogni veicolo si distingue subito.
- Controlla le anteprime anche in versione per daltonismo (deuteranopia e protanopia): le auto obiettivo devono restare riconoscibili.
- Commit e push.

## Riepilogo finale (solo messaggio, breve, in italiano)
1. Colori finali con le tinte, ed eventuali sostituzioni con il motivo.
2. Modifiche a griglia e temi.
3. Dove trovare le anteprime.
4. Problemi rimasti e prove da fare sul telefono.