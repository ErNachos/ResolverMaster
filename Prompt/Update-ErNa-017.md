# Update ErNa-017: premi degli annunci, Challenge in risalto, nuovi livelli Idraulico

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- Aggira i piccoli problemi. In caso di problemi gravi, riporta quella parte all'ultima versione funzionante e prosegui con le altre.
- Niente file di note (`Note-*.md`).
- Commit e push solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor è aperto, lavora su una copia in `Logs/BatchCopy/`.
- Non costruire APK/AAB e non cambiare il version code.
- Lascia fuori dai commit le modifiche locali a `ProjectSettings/*`, `Prompt/*` e `.claudesettings.json`.
- Riepilogo finale solo come messaggio.
- Fai un commit separato per ogni parte, così ognuna si può annullare da sola.

Punto di partenza: commit `a29abbe` (ErNa-016), 75/75 test, validatore OK (20 controlli).

---

## Parte 0: Linee guida in x-Comuni (prima di tutto)
1. Cerca in `C:\Users\filip\Desktop\Progetti\x-Comuni\` la cartella di Resolver Master (prefisso `12-`, per esempio `12-ResolverMaster`). Leggi **tutti** i documenti di linee guida che contiene.
2. Leggi anche il catalogo dei moduli comuni (`x-Core` dentro `x-Comuni`). Prima di creare qualcosa, controlla se esiste già, per esempio la gestione degli annunci con premio. Se esiste, **copialo** nel progetto e adattalo: ogni app ha la sua copia del Core.
3. Controlla che il progetto rispetti le linee guida:
   - correggi le differenze piccole e sicure;
   - per quelle grandi o rischiose non intervenire: elencale nel riepilogo.
4. Non modificare i file in `x-Comuni`. Se vanno aggiornati, scrivilo nel riepilogo.
5. Se le linee guida sono in contrasto con questo update, vale l'update: segnala il contrasto nel riepilogo.
6. Se la cartella non esiste o non è accessibile, prosegui e segnalalo all'inizio del riepilogo.

---

## Parte 1: L'annuncio si vede ma il premio non arriva (priorità massima)
**Problema:** la pubblicità viene mostrata, ma alla fine l'aiuto non viene dato. Prima funzionava.

### Indagine
Trova la causa reale prima di correggere. Confronta con la cronologia git da ErNa-013 (integrazione AdMob) a oggi, compresi ErNa-014, 015 e 016.

Ipotesi da verificare (non sono certezze):
- l'evento di chiusura dell'annuncio arriva **prima** di quello del premio, e la richiesta viene chiusa come "senza premio";
- le callback di AdMob arrivano fuori dal thread principale di Unity, e il premio si perde o genera un'eccezione;
- le modifiche di ErNa-016 (audio, pausa, ripresa dall'app in background) interferiscono con il ritorno dall'annuncio;
- al ritorno dall'annuncio la schermata o il pannello che attende il premio viene ricreato, chiuso o resta in pausa (`timeScale`, coroutine ferme);
- il caricamento dell'annuncio successivo azzera lo stato di quello in corso;
- la build release rimuove codice necessario alle callback (stripping o minificazione).

### Correzione
- Il premio si dà **una sola volta** e **solo** se è stato guadagnato, in qualunque ordine arrivino gli eventi di premio e chiusura.
- Il premio si applica sul thread principale, quando il gioco è di nuovo attivo.
- Se l'annuncio viene chiuso prima del premio, o non si apre: nessun premio, un messaggio chiaro e pulsanti di nuovo utilizzabili.
- Nessun blocco: il gioco non deve mai restare in attesa all'infinito.

### Tutti gli usi, in tutti e tre i giochi
- **Continua** (Challenge).
- **Cambia livello** (Challenge).
- **Lampadina** (Storia).
- Il salvavita della **sfida del giorno**, se usa un annuncio.

### Verifiche
- Aggiungi test con un finto annuncio per questi casi: premio prima della chiusura, chiusura prima del premio, nessun premio, errore di apertura, doppio evento di premio, callback da un altro thread.
- Aggiungi log con un prefisso unico (`[RMAds]`): richiesta, apertura, premio, chiusura, consegna del premio, errori.
- Non cambiare gli ID. Resta la scelta automatica: APK di test con ID di test, AAB con ID veri.
- Nel riepilogo indica: causa trovata (o ipotesi più probabile, se non è dimostrabile senza telefono), correzione, e come provarla sul telefono con l'APK di test.

---

## Parte 2: Dare più risalto alla Challenge
**Problema:** ai tester la Challenge si nota poco.

- Guarda prima com'è presentata oggi in ogni gioco, anche con le anteprime (*Make Previews*).
- La modifica va nel **Core**, uguale per tutti e tre i giochi.
- La Challenge deve avere un riquadro o pulsante **grande**, riconoscibile a colpo d'occhio e visibile **senza scorrere**, su tutte le proporzioni di schermo.
- Il riquadro contiene:
  - un titolo grande;
  - un'icona (per esempio un trofeo), disegnata dal codice o riusata, in stile cartoon con contorno nero;
  - una breve frase che spiega cos'è (per esempio "Quanto lontano arrivi?");
  - il record personale di quel gioco, oppure un invito a provare se non c'è ancora;
  - l'indicazione di una partita da riprendere, se esiste.
- Deve avere un colore acceso e diverso da quello degli altri elementi, con una leggera animazione di pulsazione, discreta e non fastidiosa.
- La Storia resta chiara e facile da raggiungere. La sfida del giorno deve restare distinta dalla Challenge, senza confusione tra le due.
- Se dalla Home dell'app non si capisce che esiste la Challenge, aggiungi un richiamo piccolo e chiaro anche lì.
- Tutti i testi in italiano e inglese. Nessun testo nel codice o nelle immagini.
- Le regole e i salvataggi della Challenge non cambiano.

---

## Parte 3: Idraulico, 5 capitoli nuovi
Oggi: 13 capitoli, 117 livelli. Obiettivo: **18 capitoli, 162 livelli** (45 nuovi).

- I **117 livelli esistenti non devono cambiare**: stessi schemi, stesso ordine, stesse mosse minime. Progressi e stelle salvati restano validi. Aggiungi un test che lo controlli.
- Capitoli da 9 livelli, numerati di seguito (118–162), sbloccati come gli altri.
- **Una novità per capitolo** e difficoltà a dente di sega: ogni capitolo parte più facile della fine del precedente e cresce.
- Le novità vanno scelte tra **combinazioni e varianti delle meccaniche esistenti** (dritto, curva, T, croce, ponte, tubi bloccati, 4 colori), per esempio più ponti con più colori, o molti tubi bloccati che obbligano il percorso. Niente pezzi che richiedono nuova grafica e niente nuovi colori. Ogni novità deve notarsi giocando.
- Griglia massima **7x9**. La difficoltà finale può superare di poco le 35 mosse, senza forzature: conta di più la varietà del puzzle che il numero di rotazioni.
- Generazione deterministica, limite in numero di tentativi, **mosse minime esatte**. Se per una novità il risolutore non garantisce il minimo esatto o la generazione non riesce, semplifica la novità: mai abbassare questa garanzia.
- Evita livelli quasi uguali tra loro o a quelli esistenti.
- Nomi dei capitoli nuovi in italiano e inglese, coerenti con la progressione attuale (Giardino → Reggia). Temi con gli strumenti del Core; icone segnaposto come le altre.
- Lampadina, stelle e scorrimento tra i capitoli devono funzionare con 18 capitoli.
- Chi ha già completato il livello 117 deve trovare sbloccato il 118.
- Challenge e sfida del giorno non devono cambiare.

---

## Verifiche finali
- Tutti i test verdi (vecchi e nuovi), validatore OK, 0 warning. Aggiorna il validatore per i 162 livelli.
- Genera le anteprime e **controllale a vista**: schermate con la Challenge (italiano e inglese, schermo stretto e alto) e almeno un livello per ogni capitolo nuovo.
- Commit e push.

## Riepilogo finale (solo messaggio, breve, in italiano)
1. Linee guida: cosa hai letto, cosa hai corretto, cosa resta diverso.
2. Annunci: causa, correzione, come provarla.
3. Challenge: cosa è cambiato.
4. Idraulico: per ogni capitolo nuovo nome, novità, griglie e mosse.
5. Problemi rimasti e prove da fare sul telefono.