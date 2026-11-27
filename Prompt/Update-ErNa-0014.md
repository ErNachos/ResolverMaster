# Update ErNa-014 — Manifest: funzionalità hardware non essenziali come facoltative

Ambito: generale (impostazioni Android del progetto). Lancialo **dopo** ErNa-013, mai insieme ad altri update che toccano il Core.

## Modalità di lavoro (l'utente non è al PC)
- Non fare domande: scegli la soluzione più ragionevole.
- I piccoli problemi si aggirano; se un problema è grave, riporta la parte interessata all'ultima versione funzionante.
- **Non creare file di note** (`Note-*.md` o simili). Scelte e problemi vanno solo nel riepilogo finale, come messaggio.
- Commit e push su `main` solo con test verdi, validatore OK e 0 warning. Mai `push --force`, `reset --hard`, `clean`.
- Se l'Editor di Unity è aperto, lavora su una copia in `Logs/BatchCopy/`.
- Il riepilogo finale è solo un messaggio.

## Problema
Play Console blocca l'invio per revisione perché l'app dichiara come **richiesta** la funzionalità `android.hardware.screen.portrait` (Unity la aggiunge perché l'orientamento è solo verticale). Questo esclude telefoni, tablet, computer, Google Play Games su PC e Android XR che non la dichiarano.

## Parte 1 — Rendere facoltativa la funzionalità
1. Nel manifest finale dell'app aggiungi:
   `<uses-feature android:name="android.hardware.screen.portrait" android:required="false" />`
2. Fallo in modo che resti anche dopo ogni build e in ogni ricostruzione dell'AAB (per esempio con un manifest di plugin in `Assets/Plugins/Android/` o con un passo di post-elaborazione del build). Scegli la soluzione più semplice e stabile.
3. L'app **resta solo verticale**: non cambiare l'orientamento in gioco.

## Parte 2 — Altre funzionalità hardware
1. Esamina il manifest finale (AAB e APK di test) e cerca altre `uses-feature` con `required="true"` (per esempio `android.hardware.touchscreen` o altre aggiunte dalle librerie).
2. Rendi facoltative quelle non essenziali. Il touchscreen resta richiesto solo se non c'è alternativa sensata: in caso, tienilo richiesto e scrivilo nel riepilogo.
3. Se un'`uses-feature` arriva da una libreria e non si può modificare alla fonte, sovrascrivila nel manifest dell'app con `tools:node="replace"` (o equivalente).

## Parte 3 — Validatore e build
1. **Validatore:** aggiungi il controllo che nel manifest finale `android.hardware.screen.portrait` sia `required="false"` e che non restino `uses-feature` obbligatorie non necessarie.
2. Test verdi, 0 warning.
3. Costruisci l'**AAB** e l'**APK di test**. **Non cambiare il version code**: lo aumenta l'utente dal menu.
4. Verifica nel manifest dell'AAB (con `bundletool` o `aapt2` se disponibili) che la modifica sia presente. Se non puoi verificarlo, scrivilo nel riepilogo.
5. Commit e push (messaggio tipo `ErNa-014: uses-feature portrait facoltativa`).

## Da non toccare
Regole di gioco, annunci, consenso, grafica, salvataggi e orientamento solo verticale.

## Riepilogo finale (solo messaggio)
- Quali `uses-feature` c'erano e come sono state rese facoltative.
- Se l'AAB contiene la modifica.
- Scelte fatte e problemi incontrati.
- Test, controlli del validatore e hash del commit.