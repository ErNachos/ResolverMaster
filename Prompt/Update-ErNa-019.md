# Update ErNa-019: Tutorial (le 3 modalità e le regole dei giochi)

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- Aggira i piccoli problemi. In caso di problemi gravi, riporta quella parte all'ultima versione funzionante e prosegui con le altre.
- Niente file di note (`Note-*.md`).
- Commit e push solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor è aperto, lavora su una copia in `Logs/BatchCopy/`.
- Non costruire APK/AAB e non cambiare il version code.
- Lascia fuori dai commit le modifiche locali a `ProjectSettings/*`, `Prompt/*`, `.claudesettings.json` e le `.meta` modificate da Unity.
- Riepilogo finale solo come messaggio, in italiano.
- Il monorepo è condiviso con altre sessioni (per esempio Phoenix Run): **non fare checkout sul working tree condiviso**. Lavora in un worktree separato oppure scrivi i commit sul tuo branch senza cambiare l'HEAD di altri.
- Punto di partenza: l'ultimo stato che contiene ErNa-018 (branch `resolvermaster-update-erna-018-2026-12-01` o suo successore). Crea un branch nuovo `resolvermaster-update-erna-019-2026-12-01`. Non lanciare questo update insieme ad ErNa-018: tocca gli stessi file del Core.

## Prima di iniziare
Leggi le linee guida in `C:\Users\filip\Desktop\Progetti\x-Comuni\` e il catalogo `x-Core`, e rispettale. Non modificare i file in `x-Comuni`. Se non sono accessibili, prosegui e segnalalo. Controlla se esiste già un modulo di tutorial o di schermate introduttive, e riusalo.

---

## Problema
Nessuna schermata spiega le tre modalità (Storia, Challenge, Sfida del giorno) né le regole dei tre giochi. Chi apre l'app non capisce cosa distingue una modalità dall'altra.

## Regole generali
- Tutto nel **Core**, uguale per i tre giochi (regola del Core). I contenuti dei singoli giochi sono dati, non codice duplicato.
- **Nessun testo nel codice né nelle immagini**: tutti i testi nel sistema delle lingue, in italiano e inglese. Usa i testi qui sotto per l'italiano e scrivi tu l'inglese, con lo stesso tono e la stessa lunghezza.
- **Nessuna immagine nuova da Gemini**: le illustrazioni si disegnano dal codice (`SdfArt`, UI kit, sprite già presenti in stile cartoon con contorno nero) o si animano con elementi già esistenti. Niente simboli per i colori dell'acqua.
- Mai bloccare il giocatore: ogni tutorial si salta in qualsiasi momento.
- Schermo verticale, pulsanti grandi, riquadri che stanno senza scorrere su schermi stretti e alti.

---

## Parte 1: Tutorial delle 3 modalità
**Cos'è:** una breve presentazione a pagine (da 4 a 5, scorrimento a destra e sinistra come tra i capitoli, con i pallini o le frecce già usate nell'app).

**Quando compare**
- Una volta sola, al primo avvio, prima della Home, con un pulsante "Salta" sempre visibile.
- In qualsiasi momento da un pulsante **"Come si gioca"** nella Home (visibile ma discreto, vicino alle Impostazioni) e da una voce **"Rivedi tutorial"** nelle Impostazioni.
- Lo stato "visto" si salva con il resto dei dati e non si perde.

**Pagine e testi in italiano**
1. **Benvenuto:** "Tre giochi, tre modi di giocare. Scegli un gioco e scopri le sue modalità." Illustrazione: le tre schede dei giochi.
2. **Storia:** "Livelli a capitoli, sempre più difficili. Risolvi ogni livello con meno mosse che puoi: 3 stelle se arrivi alle mosse minime. Sei bloccato? La lampadina ti aiuta di un passo, ma vale come una mossa." Illustrazione: una fila di tre stelle e la lampadina.
3. **Challenge:** "Una corsa senza fine. Ogni livello è più difficile del precedente. Se sbagli, la corsa finisce. Hai 3 annullamenti. Con "Continua" e un annuncio puoi salvarti una volta. Il punteggio è la somma delle stelle: batti il tuo record." Illustrazione: il trofeo e il contatore dei record.
4. **Sfida del giorno:** "Ogni giorno 5 livelli, uguali per tutti. Un solo tentativo al giorno. Punteggio su 15 e serie di giorni di fila. Torna domani per continuare la serie." Illustrazione: il calendario con la serie.
5. **Pronto?:** "Puoi rivedere queste istruzioni quando vuoi da 'Come si gioca'." Pulsante "Inizia".

**Contenuti da verificare sul codice, non da dare per certi**
- Che gli annullamenti, il salvavita e la serie funzionino come scritto: se un testo non corrisponde al comportamento reale, segui il codice e correggi il testo.
- Se la Sfida del giorno ha un salvavita con annuncio oppure no: scrivilo solo se esiste.

---

## Parte 2: Regole di ogni gioco
**Cos'è:** una mini-guida di 2–3 pagine per gioco, con pulsante **"Come si gioca"** nella schermata di scelta della modalità di ciascun gioco.

**Primo ingresso:** la prima volta che si entra in un gioco, la guida compare da sola, saltabile. Lo stato "visto" è per gioco, nel salvataggio.

**Contenuti (italiano)**
- **Idraulico:** "Tocca un pezzo per ruotarlo. Ogni tocco è una mossa. Collega ogni fonte alla sua fontana dello stesso colore, poi premi 'Apri l'acqua'. Se sbagli, il livello ricomincia." Seconda pagina: i pezzi (dritto, curva, T, croce, ponte, bloccato), con piccole illustrazioni disegnate dal codice.
- **Traffic jam:** "Trascina auto e camion nel loro verso. Ogni spostamento è una mossa. Libera la strada e fai uscire l'auto rossa dall'uscita." Seconda pagina: l'auto blu, quando compare, e l'uscita colorata.
- **Pino:** "Scorri con il dito: Pino scivola finché qualcosa lo ferma. Ogni scivolata è una mossa. Raccogli tutti i pesci, poi raggiungi l'igloo. Attenzione all'acqua!" Seconda pagina: ghiaccio, roccia, neve, blocchi di ghiaccio, il secondo pinguino.
- Le animazioni sono brevi e in ciclo, fatte con elementi già esistenti. Se una animazione risulta troppo complessa, usa un'illustrazione statica.
- Per ogni testo controlla che la regola corrisponda al codice (per esempio la Lampadina in Pino, i blocchi di ghiaccio) e correggi il testo, non il gioco.

---

## Parte 3: Dettagli
- **Home:** il pulsante "Come si gioca" non deve togliere risalto alla Challenge (vedi ErNa-017): piccolo e di colore neutro.
- **Impostazioni:** "Rivedi tutorial" ripete la Parte 1; non azzera i dati dei giochi.
- **Aggiornamento dell'app:** chi ha già progressi salvati vede comunque il tutorial una volta, con "Salta" in evidenza. I dati dei giochi non cambiano.
- **Audio e vibrazione:** nessun suono nuovo; usa gli effetti dei pulsanti già presenti. La musica continua normalmente.
- **Accessibilità:** testi leggibili su tutti i temi, anche con i filtri per il daltonismo.
- **Annunci:** nessun annuncio nei tutorial.
- **Challenge, sfida del giorno, Storia e salvataggi non cambiano.**

---

## Verifiche finali
- Aggiungi test: lo stato "visto" si salva e si carica; il tutorial iniziale compare una sola volta; "Rivedi tutorial" non azzera i dati; tutti i testi del tutorial esistono in italiano e inglese (nessuna chiave mancante).
- Tutti i test verdi, validatore OK, 0 warning. Aggiorna il validatore per controllare le chiavi dei testi.
- Genera le anteprime e **controllale a vista**: tutte le pagine di Parte 1 e Parte 2, in italiano e inglese, su schermo stretto e alto. Nessun testo tagliato o sovrapposto.
- Commit separati per parte (Core, contenuti, test e validatore) e push.

## Riepilogo finale (solo messaggio, breve, in italiano)
1. Pagine create, dove si aprono e quando compaiono da sole.
2. Testi che hai dovuto correggere perché non corrispondevano al codice.
3. Modifiche al Core e a Home e Impostazioni.
4. Problemi rimasti e cosa provare sul telefono.