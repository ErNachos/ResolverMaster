# Resolver Master — regole di lavoro

Progetto: app Android in Unity 6 (`6000.0.85f1`, in `C:\Users\filip\UnityEditors\`), raccolta di minigiochi puzzle.
Leggi prima [WIP_Comuni](../x-Comuni/WIP_Comuni.md) e [WIP_ResolverMaster](WIP_ResolverMaster.md). Consulta GUIDELINES, PROGRESS, architettura, prompt e report solo quando necessari al mandato.

## Inizio sessione
1. Leggi i due WIP indicati sopra e le [regole comuni](../x-Comuni/AGENTS.md).
2. Consulta il prompt pertinente solo se necessario a ricostruire il mandato; il numero più alto non assegna un nuovo lavoro.
3. Nel repository di Resolver Master (sotto): `git branch --show-current` e `git status` (modifiche non tue: elencale e chiedi), poi `git fetch` e `git pull --ff-only`. Se il pull non è fast-forward (storie divergenti, conflitti): **fermati e chiedi**.

## Durante il lavoro
- **Unity è chiuso** durante gli Update: test, validatore, anteprime e Apply All si lanciano in batchmode (comandi sotto).
- **Build APK/AAB e Bump Version Code li lancia solo l'utente.** I relativi comandi batchmode restano documentati sotto solo come riferimento: non usarli senza una sua richiesta esplicita.
- Un solo Update alla volta. I file in `Prompt/` sono dell'utente: non modificarli.
- Rispondi in italiano; codice e commenti in inglese.
- Bug visivi: **prima misurare, poi correggere** (Make Previews + report delle misure), mai correzioni "a occhio".
- Se qualcosa è ambiguo, chiedi.

## Test
- Al massimo circa **5 nuovi test per Update**, solo sulla **logica** (EditMode). Nessun test su layout, grafica o fotogrammi dell'Editor: per quelli bastano le anteprime in `Previews/`.

## Fine lavoro
- Aggiorna i WIP interessati (UTF-8), eliminando informazioni obsolete e cronologia ridondante; conserva i report in `Prompt/Report/`, senza duplicarli in PROGRESS. Aggiorna GUIDELINES solo se cambia una regola o decisione tecnica.
- Commit e push **solo con test e validatore verdi**. Messaggio: `Update ErNa-NNN: titolo breve`. Controlla che i `.meta` nuovi siano inclusi.
- Update fallito o a metà: niente commit, riporta il problema.

## Git
- **Repository proprio** (dal 02/12/2026): https://github.com/ErNachos/ResolverMaster.git, ramo principale `main`, radice `C:\Users\filip\Desktop\Progetti\12-ResolverMaster`. Il vecchio repository unico `Applicazioni` è solo archivio. Regole di inizio e fine lavoro: [x-Comuni/AGENTS.md](../x-Comuni/AGENTS.md) («Repository e regole Git»), applicate a questo repository; le modifiche a `x-Comuni` si committano nel repository x-Comuni.
- **Vietati**: `git push --force`, `git reset --hard`, `git clean`, cancellare lavoro locale o remoto.
- Se `fetch`/`push` chiedono autenticazione: fermati, l'utente si autentica da sé. Mai token o password in file, chat o comandi.

## Non toccare
- Nessun file fuori dalla cartella del progetto.
- `ArtSource/` (originali di Gemini): mai modificata dal codice.
- Nessun keystore né password nel repository; la firma **non** va in `ProjectSettings.asset` (solo variabili d'ambiente al momento della build).
- **Mai condividere `Editor.log`** (contiene percorsi e dati della macchina): riporta solo le righe utili.

## Comandi batchmode (dalla root del progetto)
```
U="C:/Users/filip/UnityEditors/6000.0.85f1/Editor/Unity.exe"; P="<percorso del progetto>"
"$U" -batchmode -projectPath "$P" -buildTarget Android -runTests -testPlatform EditMode -testResults "$P/Logs/tests.xml" -logFile "$P/Logs/tests.log"
"$U" -batchmode -projectPath "$P" -buildTarget Android -executeMethod ResolverMaster.Editor.Validation.Validator.RunBatch -logFile "$P/Logs/validate.log"   # exit 0 OK, 3 errori
"$U" -batchmode -projectPath "$P" -buildTarget Android -executeMethod ResolverMaster.Editor.PreviewMaker.MakePreviewsBatch -logFile "$P/Logs/previews.log"
"$U" -batchmode -projectPath "$P" -buildTarget Android -executeMethod ResolverMaster.Editor.ProjectSetup.ApplyAllBatch -logFile "$P/Logs/setup.log"
# Solo riferimento: build e version code li lancia l'utente (non usarli senza sua richiesta esplicita)
"$U" -batchmode -projectPath "$P" -buildTarget Android -executeMethod ResolverMaster.Editor.ReleaseBuild.BuildApkBatch -logFile "$P/Logs/build.log"   # o BuildAabBatch
"$U" -batchmode -projectPath "$P" -buildTarget Android -executeMethod ResolverMaster.Editor.VersionTools.BumpVersionCodeBatch -logFile "$P/Logs/bump.log"
```
