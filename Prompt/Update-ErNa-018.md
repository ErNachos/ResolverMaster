# Update ErNa-018: Idraulico, capitoli 14–18 più lunghi (fino a 70–80 mosse)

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
- Punto di partenza: il branch `resolvermaster-update-tj-003-2026-12-01` (contiene ErNa-017 e TJ-003). Se nel frattempo è stato unito a un altro ramo, parti dall'ultimo stato che contiene entrambi. Crea un branch nuovo `resolvermaster-update-erna-018-2026-12-01`.

## Prima di iniziare
Leggi le linee guida in `C:\Users\filip\Desktop\Progetti\x-Comuni\` e il catalogo `x-Core`, e rispettale. Non modificare i file in `x-Comuni`. Se non sono accessibili, prosegui e segnalalo.

---

## Problema
I capitoli nuovi 14–18 (livelli 118–162) hanno troppe poche mosse: ripartono da 14–18 e arrivano a 37, mentre il capitolo 13 arriva già a 35. Il giocatore li risolve a colpo d'occhio e in pochi tocchi.

## Obiettivo
Rigenera i **livelli 118–162** (capitoli 14–18, 45 livelli) con molte più mosse. Il capitolo 18 arriva a **70–80 mosse**.

### Regole
- I **livelli 1–117 non cambiano** (stessi schemi, ordine, mosse minime). Mantieni il test con l'impronta SHA-256.
- I livelli 118–162 vengono **sostituiti**: non sono ancora in produzione. Aggiorna di conseguenza validatore, impronte e test dei capitoli nuovi. Se per un livello esiste un progresso salvato, resta valido (stelle e sblocco per numero di livello), senza errori.
- Restano **18 capitoli**, da 9 livelli, una novità per capitolo (le stesse di ErNa-017: tubi bloccati, ponti e colori, molte fontane, pezzi esca, tutto insieme). Puoi ritoccarle se servono per più mosse.
- Niente nuova grafica, niente nuovi colori né nuovi pezzi.

### Curva delle mosse (mosse minime)
**Non più a dente di sega tra un capitolo e l'altro**: ogni capitolo parte almeno dove finisce il precedente. Dentro il capitolo la difficoltà può oscillare di poco.

| Cap. | Mosse minime indicative |
|---|---|
| 13 (esistente) | fino a 35 |
| 14 | 36 → 45 |
| 15 | 45 → 54 |
| 16 | 53 → 62 |
| 17 | 61 → 70 |
| 18 | 70 → 80 |

I numeri sono indicativi: contano la tendenza crescente e il fatto che **gli ultimi livelli arrivino a 70–80 mosse**. Il livello 162 deve stare tra 76 e 80.

### Griglie più grandi
- Per arrivare a quelle mosse puoi usare **griglie più grandi del 7x9**, sempre a quadrati.
- Limite: le caselle devono restare facili da toccare. Usa come minimo circa 44 dp per lato su uno schermo largo 360 dp, e controlla anche schermi stretti, alti e con barra di navigazione. Se serve, fai scorrere o ridimensiona la griglia con gli strumenti già nel Core, senza tagliare caselle.
- Indicazione: griglie fino a circa 9 colonne x 12 righe nei capitoli finali; per i primi capitoli nuovi bastano 7x9 e 8x10. Scegli tu le misure in base a leggibilità e generazione.
- Se la griglia più grande va in **Core** (misure massime, layout, scorrimento), mettila nel Core in modo che non cambi Traffic jam e Pino.

### Che i livelli siano davvero più difficili
Le mosse minime non bastano: un livello con molte rotazioni ma banale resta noioso. Per i livelli nuovi:
- all'inizio la **grande maggioranza dei pezzi del percorso deve essere sbagliata** (pochi pezzi già a posto);
- servono molti pezzi che richiedono **2 o 3 rotazioni**, non solo 1;
- i percorsi devono avere **ramificazioni, scelte e incroci** che richiedono di ragionare, non una strada obbligata;
- i pezzi esca devono essere **credibili**: tentare di usarli porta fuori strada, e non sono semplici pezzi da ignorare;
- evita livelli molto simili tra loro e a quelli esistenti;
- se un livello ha mosse alte ma si risolve in modo ovvio, scartalo e rigenera.

Se la generazione con mosse minime esatte diventa troppo lenta sulle griglie grandi, semplifica la novità o abbassa leggermente la griglia: **mai abbassare la garanzia delle mosse minime esatte**. Il limite resta in numero di tentativi, non in tempo.

### Collegamenti con il resto del gioco
- **Stelle:** 3 = mosse minime; 2 = fino al minimo + 30% (almeno +2); 1 = risolto. Controlla che funzionino con 80 mosse.
- **Lampadina:** conta come mossa (da 1 a 3 rotazioni), il totale non scende sotto il minimo, livello con lampadina ⇒ massimo 2 stelle. Verifica sui livelli lunghi.
- **Annulla, Ricomincia, salvataggio e ripresa** devono funzionare con tante mosse (contatore e visualizzazione a 2 cifre, "min" incluso).
- **Challenge e sfida del giorno non cambiano.** Se la griglia massima o il generatore del Core cambiano, controlla che la loro difficoltà resti identica (stessi livelli a parità di seed).
- Nomi e icone dei capitoli 14–18 restano come sono.
- Chi ha completato il 117 trova sbloccato il 118; scorrimento tra 18 capitoli invariato.

---

## Verifiche finali
- Tutti i test verdi (vecchi e nuovi), validatore OK, 0 warning. Aggiungi controlli: livelli 1–117 identici, mosse minime dei livelli 118–162 nella fascia prevista e crescenti per capitolo, livello 162 tra 76 e 80, ogni livello risolvibile con le mosse minime dichiarate.
- Genera le anteprime e **controllale a vista**: almeno un livello per capitolo nuovo e il livello 162, su schermo stretto e su schermo alto, in italiano e inglese (contatore delle mosse a 2 cifre incluso).
- Commit separati per parte (Core/griglia, livelli, test e validatore) e push.

## Riepilogo finale (solo messaggio, breve, in italiano)
1. Per ogni capitolo 14–18: griglie, intervallo di mosse minime, novità.
2. Cosa hai fatto perché i livelli non siano risolvibili a colpo d'occhio (con qualche numero: pezzi sbagliati all'inizio, rotazioni da 2 o 3).
3. Eventuali modifiche al Core e alle misure massime della griglia.
4. Problemi rimasti e cosa provare sul telefono.