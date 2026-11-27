# Sito delle privacy policy di tutte le app

## Modalità di lavoro
- Non fare domande: scegli la soluzione più ragionevole e scrivi le scelte nel riepilogo finale.
- Non creare file di note. Riepilogo finale solo come messaggio.
- Non modificare nulla nelle cartelle dei progetti delle app: leggile soltanto.

## Obiettivo
Creare un unico sito statico con le privacy policy di tutte le mie app, in **italiano** e in **inglese**, una pagina per app. Per ora le app sono due: **Tap Master** e **Resolver Master**; in futuro ne aggiungerò altre.

## Cartelle
- **Nuovo sito:** `C:\Users\filip\Desktop\Progetti\05- Sito policy\` (attenzione allo spazio dopo `05-`). Crea qui tutti i file.
- **Policy attuali di Tap Master** (da leggere e riusare): `C:\Users\filip\Desktop\Progetti\11-TapMaster\Release\Site\`
- **Progetto Resolver Master** (da leggere per capire quali dati tratta): `C:\Users\filip\Desktop\Progetti\12-ResolverMaster\`

## Parte A — Riusare Tap Master
- Leggi le policy di Tap Master (italiano e inglese): titolare, contatti, dati trattati, annunci, consenso, minori, diritti, aggiornamenti.
- Copiale nel nuovo sito **senza cambiare il contenuto**, adattando solo struttura, stile e link alla nuova organizzazione.

## Parte B — Scrivere le policy di Resolver Master
Usa le policy di Tap Master come base (stesso titolare, stessi contatti, stessa struttura) e adattale a Resolver Master. Prima controlla nel progetto cosa fa davvero l'app (manifest Android, permessi, SDK, `AdConfig`, salvataggi, eventuali servizi Unity) e scrivi solo cose vere. Quello che so:
- nome dell'app: **Resolver Master**; package `com.eebbproduction.resolvermaster`;
- gioco puzzle per Android, pubblico dai 13 anni in su;
- nessun account, nessun acquisto in-app, nessuna funzione online tra utenti;
- progressi, punteggi e impostazioni salvati **solo sul telefono**;
- funziona offline;
- **annunci con premio di Google AdMob**: oggi non ancora integrati, arriveranno in un aggiornamento con il consenso GDPR (UMP), come in Tap Master. Scrivi la policy già con AdMob e il consenso, perché sarà così al momento della pubblicazione;
- dati trattati da Google per gli annunci: posizione approssimativa, interazioni con l'app, log degli arresti anomali e dati diagnostici, ID dispositivo e ID pubblicità;
- contatto: `info@minig.app`.

Se nel progetto trovi qualcosa che contraddice questo elenco (per esempio un SDK o un permesso in più), segui quello che fa davvero l'app e dimmelo nel riepilogo.

## Parte C — Struttura del sito
HTML e CSS statici, senza build, pronti da trascinare su Netlify. Struttura:
```
index.html                       elenco delle app, con link alle policy (IT/EN)
style.css                        stile comune
tapmaster/index.html             scelta lingua + link alle due policy
tapmaster/privacy-it.html
tapmaster/privacy-en.html
resolvermaster/index.html
resolvermaster/privacy-it.html
resolvermaster/privacy-en.html
```
- L'indirizzo da mettere nella Play Console sarà quello della cartella dell'app (per esempio `.../resolvermaster/`). Quella pagina mostra subito un breve titolo e i due link chiari "Informativa sulla privacy (italiano)" e "Privacy policy (English)".
- Ogni policy ha: nome dell'app ben visibile in alto, data "Ultimo aggiornamento / Last updated: 19 novembre 2026 / 19 November 2026", link all'altra lingua e link all'elenco delle app.
- Stile sobrio e leggibile anche sul telefono (responsive), niente JavaScript, niente servizi esterni (nessun font o script remoto), niente cookie.
- Aggiungere una nuova app deve essere semplice: copiare una cartella e aggiungere una riga in `index.html`. Spiegalo nel riepilogo, non in un file.
- Aggiungi un `404.html` semplice con il link all'elenco delle app.

## Parte D — Controlli
- Tutti i link interni funzionano (controllali con uno script).
- HTML valido, `lang="it"` o `lang="en"` corretto su ogni pagina.
- Nessun riferimento sbagliato: le pagine di Resolver Master non devono nominare Tap Master, e viceversa.

## Riepilogo finale (solo messaggio)
- File creati.
- Differenze principali tra la policy di Tap Master e quella di Resolver Master.
- Cose trovate nel progetto Resolver Master che non coincidono con l'elenco.
- Come pubblicare il sito su Netlify (trascinando la cartella) e come collegarlo al dominio `minig.app`, se possibile.
- Quali indirizzi mettere nella Play Console per le due app.
- Come aggiungere una nuova app.