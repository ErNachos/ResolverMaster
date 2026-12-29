# Cami — regole (CM-001)

Nome tecnico nel codice: `Chameleon` (`Assets/Scripts/Games/Chameleon/`), sigla degli update `CM`. Il nome mostrato, "Cami", sta nei file delle lingue (`game.chameleon.name`).

## Il campo
- Griglia verticale di caselle quadrate, da 5x6 a 8x10; Cami parte in alto a sinistra.
- **Zona di Cami**: le caselle collegate (orizzontale/verticale) alla partenza con lo stesso colore.
- Colori: da 3 a 6 fra verde, giallo, blu, viola, rosa e arancione (mai rosso), ognuno con un motivo leggero disegnato dal codice (pois, righe, onde, quadretti, cerchi, triangolini).
- **Sassi**: caselle grigie che non si colorano, fanno da muro e non contano per la vittoria.

## La mossa
- 1 mossa = 1 tocco su una casella che confina con la zona e ha un colore diverso: la zona prende quel colore e si unisce alle caselle di quel colore che tocca.
- Tocco su una casella non vicina, della zona, dello stesso colore o su un sasso: nessuna mossa, la casella si scuote.
- Il colore si allarga a onda da Cami (sotto 0,4 s); Cami prende il colore della zona.
- **Vittoria**: tutte le caselle senza sasso nella zona. Cami quasi sparisce, l'uccello passa e se ne va.
- Annulla e Ricomincia come negli altri giochi. Stelle del Core.

## L'uccello
Solo da vedere: vola piano sopra la griglia. Nella Challenge scende e si avvicina con le mosse fatte rispetto al massimo (Cami si preoccupa dal 70%). Finite le mosse e persa la run, piomba su Cami e lo porta via (nessuna violenza).

## Lampadina (solo Storia)
Dopo l'annuncio fa la prossima mossa giusta (conta 1 mossa, al massimo 2 stelle): quella della soluzione salvata se si è ancora sulla stessa strada, altrimenti quella di una nuova ricerca.

## Challenge e sfida del giorno
Regole del Core (gradini, mosse massime, 3 annulla, Continua, Cambia livello). Primo livello 8 mosse minime, poi ogni gradino ha un minimo esatto che sale fino a 21. La sfida del giorno usa i gradini 2, 4, 6, 8, 10 della stessa tabella.

## Risolutore e generatore
- La griglia è vista come grafo di gruppi di colore (`ChameleonGraph`, al massimo 128 caselle). Risolutore esatto A* (`ChameleonSolver`): stima = massimo fra colori rimasti e distanza del gruppo più lontano; una mossa che elimina del tutto un colore è l'unica provata.
- Generatore deterministico (`SeededRandom`), limite in tentativi: griglia casuale con la quota di "copia il vicino" che si regola da sola → niente gruppi grandi (al massimo un decimo delle caselle, almeno 7; Cami parte con al più 3) → minimo esatto nel gradino → scartato se toccando i colori a turno si finisce quasi nel minimo.
- Livelli: `docs/chameleon-livelli.md`; Challenge: `docs/chameleon-challenge.md`.

## Disegni
`Assets/Art/Chameleon` (libreria `ChameleonArt`): Cami in 4 pose su due strati (`_Body` in grigio, ricolorato dal gioco; `_Details`), uccello in 3 pose; scheda `card_chameleon`, icona `game_chameleon`. Cami, uccello e scheda vengono da `ArtSource/CM/CM_Cami.png` (corpo verde), `CM_Bird.png` (la terza posa è disegnata verso sinistra: lo script la specchia) e `CM.png` (la scheda, anche in `ArtSource/Cards/`): menu *Resolver Master > Cami > Importa disegni*. La tela è grande quanto la posa più grande. L'icona `game_chameleon` è ancora disegnata dal codice (`ChameleonPlaceholderArt`, scrive solo i file mancanti).
