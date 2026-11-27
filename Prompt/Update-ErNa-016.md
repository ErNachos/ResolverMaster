# Update ErNa-016 — Nessun audio sul telefono (check e correzione)

Ambito: **Core** (audio). Non lanciare insieme ad altri update che toccano il Core.

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- I piccoli problemi si aggirano; se un problema è grave, riporta la parte interessata all'ultima versione funzionante (ErNa-014 `9d2fc8b` aveva l'audio funzionante sul telefono).
- **Non creare file di note.** Scelte e problemi solo nel riepilogo finale, come messaggio.
- Commit e push su `main` solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor di Unity è aperto, lavora su una copia in `Logs/BatchCopy/`.
- **Non costruire APK né AAB e non cambiare il version code**: lo fa l'utente.

## Problema
Dopo ErNa-015, sull'APK costruito dall'utente **non si sente nessun audio** (né musica, né effetti). Il volume del telefono è a posto.

## Parte 1 — Trovare la causa
Controlla nell'ordine e fermati appena trovi la causa (ma verifica comunque tutti i punti):
1. **Project Settings → Audio:** `Disable Unity Audio` deve essere spento; volume globale > 0; nessun valore anomalo (sample rate, DSP buffer). Confronta `ProjectSettings/AudioManager.asset` e gli altri `ProjectSettings/*` con quelli del commit `9d2fc8b`: le modifiche locali non committate possono averli cambiati.
2. **Setup > Apply Project Settings:** controlla che imposti correttamente l'audio e che non lo disattivi.
3. **Gestore audio del Core:** cambiamenti di ErNa-015 che possono bloccare tutto (per esempio un'eccezione all'avvio nel caricamento delle musiche da `Resources`, un `AudioListener` mancante o duplicato, il volume master o `AudioListener.volume`/`pause` lasciati a 0 o true, la pausa per gli annunci che non si toglie).
4. **Salvataggio delle impostazioni:** un valore di volume o un interruttore salvato a 0/spento, o una chiave rinominata che fa partire da un default sbagliato.
5. **Pausa annunci e consenso (ErNa-013):** controlla che all'avvio, dopo il modulo di consenso o se l'inizializzazione degli annunci fallisce, l'audio non resti in pausa.
6. **Import:** le musiche e gli effetti nel build (Streaming/Vorbis per la musica; gli effetti invariati). Verifica che il build li includa davvero.

## Parte 2 — Correzione
- Correggi la causa trovata con la modifica più piccola possibile.
- Rendi il gestore audio robusto: se una musica non si carica, l'errore va nel log e **gli effetti e le altre musiche continuano a funzionare**; all'avvio l'audio non deve mai restare in pausa.
- Se la causa sono i `ProjectSettings`, ripristina i valori audio corretti e fai in modo che *Apply Project Settings* li imposti sempre.

## Parte 3 — Controlli
1. **Validatore:** aggiungi un controllo che `Disable Unity Audio` sia spento e che il volume globale sia > 0.
2. **Test:** aggiungi un test che, all'avvio del gestore audio, l'audio non sia in pausa e i volumi di default siano > 0. Test verdi, 0 warning.
3. Commit e push (messaggio tipo `ErNa-016: ripristino audio`).

## Riepilogo finale (solo messaggio)
- Causa trovata e come l'hai corretta.
- Eventuali `ProjectSettings` ripristinati.
- Test, controlli del validatore e hash del commit.
- Cosa deve fare l'utente prima di ricostruire (per esempio chiudere l'Editor senza salvare o lanciare *Apply Project Settings*).