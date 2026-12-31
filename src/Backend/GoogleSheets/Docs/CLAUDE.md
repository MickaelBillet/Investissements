# GoogleSheets — Client de lecture de l'API Google Sheets

## 1. Rôle

Bibliothèque `net9.0` qui isole la dépendance à `Google.Apis.Sheets.v4` : l'Api (`src/Backend/Api/`) ne référence **que** ce projet pour lire le Google Sheet `InvestData` (`DEST_ID`) et écrire son onglet `StockEvaluations` — aucune dépendance Google directe dans l'Api. Les autres onglets restent écrits par Google Apps Script (`src/Backend/Scripts/`), voir `CLAUDE.md` racine §5.2.3.

## 2. Contenu

| Fichier | Rôle |
|---|---|
| `IGoogleSheetsClient.cs` | Contrat : `GetRangeAsync(sheetName)` (lecture), `AppendRowAsync(sheetName, values)` et `UpdateCellsAsync(sheetName, updates)` (écriture) ; `SheetCellUpdate(RowNumber, ColumnIndex, Value)` : numéro de ligne 1-based, index de colonne 0-based comme les constantes de `SheetMappers` |
| `GoogleSheetsClient.cs` | Implémentation (singleton, `IDisposable`) enregistrée dans `src/Backend/Api/Program.cs` |

`GetRangeAsync` lit `<onglet>!A:Z` avec `ValueRenderOption = UNFORMATTED_VALUE` : valeurs typées (nombres en nombres, dates en numéros de série ; un texte de date avec heure, ex. `2026-12-31T09:34:50`, arrive en `DateTime`, converti par la bibliothèque Google elle-même), sans formatage de locale ni de devise — c'est ce que supposent les mappers de l'Api (`SheetMappers`, voir `src/Backend/Api/Docs/CLAUDE.md` §7). Une feuille vide donne une liste vide.

## 3. Configuration

Lue via `IConfiguration` (App Settings en production, `local.settings.json` en local) ; une valeur manquante lève `InvalidOperationException` à la construction :

| Clé | Contenu |
|---|---|
| `GOOGLE_SHEET_ID` | ID du Sheet `InvestData` |
| `GOOGLE_SERVICE_ACCOUNT_EMAIL` | Email du compte de service (accès **Éditeur** partagé sur le Sheet, voir §3bis) |
| `GOOGLE_SERVICE_ACCOUNT_KEY` | Clé privée PEM sur une ligne, avec des `\n` littéraux (remplacés à la lecture) |

Le scope demandé est `Spreadsheets` (lecture et écriture) depuis les évaluations d'actions (2026-12-14).

## 3bis. Écriture

- **Liste blanche** : `AppendRowAsync` et `UpdateCellsAsync` lèvent `InvalidOperationException` pour tout onglet hors de `WritableSheets` (aujourd'hui `StockEvaluations` seul). Google ne sait pas limiter un compte à un onglet : cette liste est la seule barrière entre un bug et les onglets de l'ETL (`Asset`, `Snapshot`…). L'élargir est une décision d'architecture, à consigner dans `CLAUDE.md` racine §5.2.3.
- **`RAW`** : les valeurs sont écrites telles quelles (`ValueInputOption = RAW`), jamais interprétées : un texte `=IMPORTXML(...)` venu d'un client MCP reste du texte, et une date s'écrit en texte `yyyy-MM-dd`.
- `AppendRowAsync` ajoute après la dernière ligne (`INSERT_ROWS`) ; `UpdateCellsAsync` écrit toutes ses cellules en un seul appel (`values.batchUpdate`).
- Pas de test unitaire : la classe exige de vraies informations d'identification. Les appelants sont testés avec un `Mock<IGoogleSheetsClient>`.

## 4. Règles

- Ne jamais logguer ni exposer ces trois valeurs.
- Pas de logique métier ici : le mapping lignes → DTO est dans `src/Backend/Api/Mappers/SheetMappers.cs`.
- Le projet figure dans `Investissements.Maui.slnx` mais pas dans `Investissements.slnx` : la CI le construit via la `ProjectReference` de l'Api. Les services de l'Api sont testés avec un `Mock<IGoogleSheetsClient>` (`tests/Api.Tests/`).

## 5. Git — Règle absolue

**Ne jamais faire de commit, push ou créer une PR sans que l'utilisateur le demande explicitement.**

Après avoir appliqué des modifications, s'arrêter et attendre. Ne commiter que si l'utilisateur dit explicitement "commit" ou "commit et PR". Ne jamais commiter de sa propre initiative pour "sauvegarder" ou "tester le CI". Le merge des PRs est toujours de la responsabilité de l'utilisateur.
