# Plan — nouvelles fonctionnalités

*Rédigé le 2026-12-30, avant toute implémentation. Chaque fonctionnalité est réalisée et livrée séparément (branche et PR propres), dans l'ordre du §5, après validation de son plan.*

| # | Fonctionnalité | Objet | État |
|---|---|---|---|
| F1 | Historique des e-mails | Conserver et consulter dans le dashboard les principaux chiffres du rapport hebdomadaire | Implémentée (branche `feat/report-history`, 2026-12-31), à valider |
| F2 | Journal des décisions | Noter pourquoi on achète ou vend, et se le faire remontrer plus tard | Plan à valider |
| F3 | Source de cours | Connaître le cours actuel des actions (prérequis de F2 « résultat » et de F4) | Décision à prendre (§3.1) |
| F4 | Tribunal de la grille moat | Confronter les verdicts passés à l'évolution réelle des cours | Plan à valider |

**Décisions déjà prises (2026-12-30)** : F1 stocke des **données brutes (JSON)**, pas le HTML de l'e-mail ; F2 est **saisi à la main dans le Sheet** (l'application lit, n'écrit pas). Aucune des quatre fonctionnalités n'élargit donc les droits d'écriture de l'Api (§5.2.3 du `CLAUDE.md` racine).

---

## 1. F1 — Historique des e-mails

### 1.1 Besoin
Le rapport hebdomadaire du lundi n'est conservé que dans la boîte mail. On veut retrouver dans le dashboard **une partie** de ses chiffres, semaine après semaine — la répartition par classe d'actifs et les variations calculées par le rapport ne sont historisées nulle part ailleurs.

**Périmètre retenu (2026-12-30)** — seules ces données du rapport sont conservées :

| Bloc | Données |
|---|---|
| Capital net engagé | Montant, et ses variations S / M / YTD / 1A |
| ROI capital engagé | Valeur, et ses variations S / M / YTD / 1A |
| Répartition par classe d'actifs | Pour chaque classe : nom, valeur, poids ; total |

Sont **exclus** : le nombre d'actifs et le risque moyen (déjà affichés, à leur valeur actuelle, sur la page Portefeuille), les répartitions par type de support et par niveau de risque, et l'alerte « nouveaux actifs ».

### 1.2 Données — nouvel onglet `ReportHistory` (DEST_ID)
Écrit **uniquement par Apps Script**, une ligne par rapport hebdomadaire envoyé, jamais modifiée. Ligne 1 = en-tête.

| Index | Colonne | Nom | Description |
|---|---|---|---|
| 0 | A | `SentAt` | Texte ISO 8601 (`yyyy-MM-ddTHH:mm:ss`, fuseau du script) : moment de l'envoi |
| 1 | B | `ReportDate` | Texte `yyyy-MM-dd` : date du snapshot sur lequel porte le rapport |
| 2 | C | `PayloadJson` | Données du périmètre §1.1 (schéma §1.3) |

Écriture en valeurs brutes (le JSON ne doit jamais être interprété comme formule).

### 1.3 Contenu de `PayloadJson`
Extrait de l'objet `reportData` déjà construit par `rapportHebdomadaire()`, sans calcul nouveau :

```json
{
  "netCapital": 0.0,
  "roiOnCapitalEngaged": 0.0,
  "variations": {
    "weekly":  { "netCapital": 0.0, "roiOnCapitalEngaged": 0.0 },
    "monthly": { "netCapital": 0.0, "roiOnCapitalEngaged": 0.0 },
    "ytd":     { "netCapital": 0.0, "roiOnCapitalEngaged": 0.0 },
    "yearly":  null
  },
  "assetClasses": [
    { "name": "Stocks", "currentTotal": 0.0, "weight": 0.0 }
  ]
}
```

- Une période sans référence (ex. 1A la première année) vaut `null`, comme dans l'e-mail (« — »).
- La variation du capital net engagé, nommée `portfolio` par `computeVariations()`, est renommée `netCapital` dans le JSON ; variations et poids sont en pourcentage (0–100), comme dans l'e-mail (vérifié le 2026-12-31).
- `assetClasses` ne garde que `name`, `currentTotal` et le poids de la classe dans le portefeuille (pas les achats, ventes, dividendes ni rendements) ; le total se recalcule, il n'est pas stocké.
- Taille : quelques centaines d'octets, très loin de la limite de 50 000 caractères par cellule.

### 1.4 Apps Script
- Nouveau fichier `ReportHistoryService.gs` :
  - `buildReportHistoryPayload(reportData)` — extrait le périmètre §1.1 (fonction pure, testable seule) ;
  - `logWeeklyReport(reportData)` — ajoute la ligne ; toute erreur est **attrapée et journalisée** (`Logger.log`), jamais propagée : l'historique ne doit pas empêcher l'envoi.
- `rapportHebdomadaire()` appelle `logWeeklyReport` **après** un `MailApp.sendEmail` réussi.
- Constantes de l'onglet et des colonnes dans `Config.gs`, comme pour les autres onglets.
- Tests manuels dans `Test.gs` : `testBuildReportHistoryPayload`, `testLogWeeklyReport`.
- Les rapports envoyés avant la mise en service ne sont pas récupérés.

### 1.5 Api
- Modèles partagés (`src/Common/Shared/Models/Reports/`) : `WeeklyReportEntry` (`SentAt`, `ReportDate`, `NetCapital`, `RoiOnCapitalEngaged`, `Variations`, `AssetClasses`), `ReportVariations`, `ReportVariation`, `ReportAssetClass`.
- `ReportHistoryService` : lit l'onglet, désérialise le JSON ; une ligne illisible (date, JSON invalide) est **ignorée et journalisée**, comme pour `StockEvaluations`. Cache de 5 min, vidé par la synchro manuelle, qui n'écrit pourtant pas cet onglet : un rapport envoyé ou une ligne corrigée à la main apparaît ainsi dès la synchro (décision du 2026-12-31, qui remplace celle de ne pas l'invalider). Onglet absent = historique vide.
- `GET /api/reports` (protégé par le mot de passe du dashboard) : liste du plus récent au plus ancien.
- Pas d'outil MCP pour l'instant (décision du 2026-12-30) : le capital net engagé et le ROI sont déjà servis jour par jour par `get_snapshot_history` ; un outil `get_report_history` pourra s'ajouter plus tard sans rien changer au reste.
- Tests xUnit : mapping, période `null`, ligne illisible, tri, cache.

### 1.6 Client (`Client.Shared`, site et MAUI)
- Nouvel onglet **« Rapports »** de la page Suivi (`/suivi`), à droite de « Performance » et « Échéancier » — pas de nouvelle page ni de lien dans la barre de menu (décision du 2026-12-31). Contenu dans un composant `ReportHistoryTab.razor` ; l'onglet défile verticalement (`overflow-y:auto`, comme l'Échéancier), car ses trois sections ne tiennent pas dans la hauteur de l'écran. Trois sections, chacune avec une courbe dans le temps **et** un tableau (une ligne par rapport, du plus récent au plus ancien) :
  - **Capital net engagé** : courbe du montant ; tableau `Date | Valeur | S | M | YTD | 1A` ;
  - **ROI capital engagé** : courbe du ROI ; tableau `Date | Valeur | S | M | YTD | 1A` ;
  - **Répartition par classe d'actifs** : évolution du poids de chaque classe (aires empilées, avec bascule valeur / poids) ; tableau une ligne par rapport, une colonne par classe (valeur et poids), plus le total.
- Une variation `null` s'affiche « — », comme dans l'e-mail ; les variations sont colorées (vert / rouge) comme dans le dashboard.
- Une classe d'actifs absente d'un rapport (apparue ou disparue entre deux semaines) compte pour zéro dans les courbes, et « — » dans le tableau.
- Le mode confidentialité masque les montants, comme ailleurs.
- **Un ViewModel par onglet** (décision du 2026-12-31) : `ReportHistoryViewModel` (`IRefreshableViewModel`, rechargé par la synchro manuelle comme les autres), chargé à la première ouverture de l'onglet (`MudTabs` ne rend que l'onglet actif) et pas rechargé quand on y revient (ViewModel scoped). Tests bUnit des composants et tests du ViewModel.

**Étape préalable — découpage de la page Suivi (refactoring, sans nouvelle fonctionnalité)**, livrée dans sa propre PR avant F1 :

- `TrackingViewModel` est remplacé par `PerformanceViewModel` (séries base 100, `HistoryError`) et `BondScheduleViewModel` (échéancier, bascule trimestre/année, période sélectionnée, `BondScheduleError`), tous deux `IRefreshableViewModel`.
- Chaque onglet devient un composant (`PerformanceTab.razor`, `BondScheduleTab.razor`) qui injecte son ViewModel ; `Tracking.razor` ne garde que les `MudTabs`.
- Seul changement visible : chaque onglet se charge à sa première ouverture, au lieu de charger les deux à l'arrivée sur la page.
- Les erreurs de chargement, aujourd'hui seulement affichées, sont aussi journalisées (`ILogger`), conformément à la règle « jamais de catch sans logging ».
- `TrackingViewModelTests` est réparti entre `PerformanceViewModelTests` et `BondScheduleViewModelTests` ; `RefreshAfterSyncTests`, `ServiceCollectionExtensionsTests`, l'enregistrement dans `AddInvestissementsClient`, `Client.Shared/Docs` (CLAUDE.md §7.5 et §7.8, SPECS.md §4) et le diagramme de classes sont mis à jour.

### 1.7 Documentation à mettre à jour
`CLAUDE.md` racine §6 (nouvel onglet, §6.3quinquies) et §4.2 ; `Docs/SPECS.md` (SRS_40, SRS_41) ; `Docs/` de `Scripts`, `Api`, `Shared` et `Client.Shared` ; diagrammes de classes `Api` et `Client.Shared` ; `Docs/Presentation.md` (le PDF se régénère).

### 1.8 Décisions F1 (2026-12-30)
1. L'alerte « nouveaux actifs » n'est pas historisée.
2. Pas d'outil MCP `get_report_history` pour l'instant.
3. Nombre d'actifs et risque moyen : ni historisés, ni affichés dans l'onglet « Rapports » (ils sont déjà sur la page Portefeuille) — décision du 2026-12-31.
4. Pas de page dédiée : un onglet « Rapports » dans la page Suivi — décision du 2026-12-31.
5. Un ViewModel par onglet de la page Suivi : `TrackingViewModel` est découpé avant F1, dans une PR de refactoring séparée — décision du 2026-12-31.

---

## 2. F2 — Journal des décisions

### 2.1 Besoin
Au moment d'acheter, de vendre ou de renoncer, écrire **pourquoi**, et ce qui prouverait qu'on s'est trompé. Plus tard, l'application remontre la décision avec ce qui s'est passé depuis. Le Bilan ne contient que des totaux, sans transactions datées : le journal est donc une saisie à part, et volontairement courte.

### 2.2 Données — nouvel onglet `DecisionJournal` (DEST_ID)
**Saisi à la main**, jamais écrit par un script ni par l'Api. Ligne 1 = en-tête. Listes déroulantes (validation de données Google Sheets) sur `Action` et `Confidence`.

| Index | Colonne | Nom | Obligatoire | Description |
|---|---|---|---|---|
| 0 | A | `Date` | oui | Date de la décision |
| 1 | B | `Name` | oui | Nom de l'action ou de l'actif |
| 2 | C | `Isin` | non | Sert aux jointures (`Asset`, `StockEvaluations`, cours) |
| 3 | D | `Action` | oui | `Buy` / `Add` / `Trim` / `Sell` / `Hold` / `Pass` (renoncer à acheter) |
| 4 | E | `Amount` | non | Montant engagé ou dégagé (EUR) |
| 5 | F | `Price` | non | Cours au moment de la décision |
| 6 | G | `Currency` | non | Devise du cours |
| 7 | H | `Reason` | oui | Pourquoi, en une ou deux phrases |
| 8 | I | `WrongIf` | non | Ce qui prouverait que la décision était mauvaise |
| 9 | J | `Confidence` | non | Confiance de 1 à 5 |
| 10 | K | `ReviewDate` | non | Date de revue ; vide = `Date` + 6 mois |
| 11 | L | `ReviewNote` | non | Bilan écrit à la revue (rempli plus tard, à la main) |

Une ligne illisible (date, action inconnue) est ignorée et journalisée.

### 2.3 Api
- Modèles partagés : `DecisionEntry`, `DecisionAction` (enum).
- `DecisionJournalService` : lit l'onglet et ajoute, à chaque lecture, des données **calculées, jamais stockées** :
  - `IsDueForReview` : date de revue atteinte et `ReviewNote` vide ;
  - `EvaluationAtDecision` : la dernière évaluation de la même action (par ISIN) antérieure à la décision — score moat, verdict — pour savoir ce que disait la grille ce jour-là ;
  - `CurrentPrice` et `ChangeSinceDecision` : **uniquement après F3**, `null` avant.
- `GET /api/journal` (mot de passe du dashboard), filtre facultatif `?isin=` ou `?due=true`.
- Outil MCP en lecture `get_decision_journal` : permet de demander à Claude de contester un nouvel achat à la lumière des décisions passées.
- Tests xUnit : mapping, défaut de `ReviewDate`, `IsDueForReview`, jointure avec l'évaluation antérieure, ligne illisible.

### 2.4 Client
- Page **« Journal »** (`/journal`) : bandeau « À revoir » en tête (décisions dont la revue est due), puis toutes les décisions de la plus récente à la plus ancienne, filtrables par action et par type de décision. Pour chacune : raison, critère d'erreur, confiance, verdict de la grille à cette date, et (après F3) évolution du cours.
- Page d'une action évaluée (`/evaluations/{Isin}`) : section « Mes décisions » sur cette action.
- Tests bUnit et tests du ViewModel.

### 2.5 Rappel par e-mail
Le rapport hebdomadaire (Apps Script) ajoute une section **« Décisions à revoir »** (date, nom, raison) quand il y en a. Apps Script lit l'onglet, sans l'écrire. Cette section n'entre pas dans l'historique de F1, dont le périmètre est fixé au §1.1.

### 2.6 Documentation à mettre à jour
Comme F1, plus la section « Mes décisions » de la page d'action dans `Client.Shared/Docs/SPECS.md` §11.

### 2.7 Questions ouvertes F2
1. Liste des actions (`Buy`, `Add`, `Trim`, `Sell`, `Hold`, `Pass`) : à compléter ou réduire ?
2. Délai de revue par défaut : 6 mois ? Un seul délai, ou un délai par action (ex. 3 mois pour un `Pass`) ?
3. Le journal couvre-t-il seulement les actions, ou tous les actifs (ETF, obligations, crowdlending) ? (Proposition : tous ; `Isin` facultatif, les calculs de cours ne s'appliquent qu'aux lignes qui en ont un.)

---

## 3. F3 — Source de cours

### 3.1 Décision à prendre
L'application ne connaît aujourd'hui le cours actuel d'**aucune** action : `Asset` ne stocke qu'une valeur totale en euros, et les actions de la watchlist ou simplement évaluées n'ont aucune donnée de marché. F2 (résultat d'une décision) et F4 (tout le Tribunal) en dépendent.

| Option | Principe | Pour | Contre |
|---|---|---|---|
| **A. `GOOGLEFINANCE`** | Onglet `Prices` (ISIN, ticker au format Google — ex. `EPA:MC` —, formule de cours, formule de devise), lu par l'Api | Gratuit, sans quota visible, reste dans « Google Sheets = base de données » | Un ticker Google à saisir par action ; **à vérifier d'abord** : Google interdit l'accès aux données *historiques* de `GOOGLEFINANCE` par l'API Sheets et Apps Script (`#N/A`) — le cours *actuel* serait lisible, à confirmer par un essai |
| **B. Yahoo Finance par l'Api** | L'Api interroge Yahoo (ISIN → ticker déjà résolu par l'agent Actualités, puis cours) | Fonctionne avec l'ISIN seul, rien à saisir | Endpoints non documentés, peuvent casser sans préavis ; logique à déplacer d'`AgentAI.Core` vers l'Api |
| **C. Saisie manuelle** | Colonne de cours dans `Prices`, remplie à la main | Zéro dépendance | Rien d'automatique ; peu réaliste pour le Tribunal |

**Recommandation** : A, avec un essai préalable (une formule dans le Sheet, lue par `GoogleSheetsClient`). En cas d'échec, B.

### 3.2 Esquisse (option A)
- Onglet `Prices` maintenu à la main : `Isin`, `GoogleTicker`, `Price` (`=GOOGLEFINANCE(B2)`), `Currency` (`=GOOGLEFINANCE(B2;"currency")`).
- Apps Script (facultatif) : ajouter automatiquement une ligne vide pour tout ISIN présent dans `StockEvaluations`, `DecisionJournal` ou `Asset` mais absent de `Prices`, et le signaler dans l'alerte e-mail — même principe que la création automatique d'actifs.
- Api : `PriceService` (`IPriceService.GetCurrentPricesAsync()` → dictionnaire ISIN → cours et devise), cache court ; valeur `#N/A` ou vide = cours inconnu.
- Page de contrôle ou indicateur : actions évaluées ou journalisées **sans cours**, pour savoir quoi compléter.

---

## 4. F4 — Tribunal de la grille moat

### 4.1 Besoin
Savoir si la grille moat et le verdict sur 100 ont un **pouvoir prédictif** : les actions jugées *Achat conseillé* ont-elles mieux évolué que les *À fuir* ? Laquelle des trois composantes (qualité Q, prix P, tendance T) explique le mieux la suite ?

### 4.2 Données utilisées (aucune nouvelle saisie)
- Cours à la date de l'évaluation : `details.valuation.price` (déjà dans `DetailsJson`) ; évaluations sans ce prix exclues et comptées.
- Cours actuel : F3.
- Référence : prix du MSCI World dans `Snapshot` (colonne D), à la date de l'évaluation et aujourd'hui.
- **Toutes** les évaluations, archivées comprises : une action écartée (*Avoid*) puis archivée est justement celle qu'il faut juger.

### 4.3 Calculs (Api, `MoatTribunalService`)
Pour chaque évaluation assez ancienne (horizon minimal, proposition : 3 mois) :
- variation du cours depuis l'évaluation, variation du MSCI World sur la même période, **écart** entre les deux ;
- regroupements : par verdict (moyenne, médiane, part des actions qui battent la référence), par tranche de score moat, par composante (corrélation de Q, P et T avec l'écart) ;
- nombre d'évaluations jugées et exclues (sans prix, trop récentes, sans cours actuel), affiché pour que l'échantillon soit lu à sa juste mesure.

`GET /api/evaluations/tribunal`, et outil MCP en lecture `get_moat_tribunal` (Claude pourrait proposer d'ajuster les poids 35/35/30 à partir des résultats).

### 4.4 Client
Page **« Tribunal »** (onglet de la page Évaluations) :
- tableau par verdict : nombre, variation moyenne et médiane, écart moyen à la référence, taux de réussite ;
- nuage de points score sur 100 / écart à la référence (un point par évaluation, couleur du verdict, clic → page de l'action) ;
- liste « erreurs notables » : *Achat conseillé* très en dessous de la référence, *À fuir* très au-dessus.

### 4.5 Limites à afficher dans la page
Échantillon petit au début ; dividendes ignorés ; actions en devise étrangère comparées à un indice en euros (effet de change) ; une seule évaluation par action et par date. Le Tribunal informe, il ne prouve pas.

### 4.6 Questions ouvertes F4
1. Horizon minimal avant de juger : 3 mois ? Plusieurs horizons (3, 6, 12 mois) — ce qui demanderait les cours historiques, donc l'option B de F3 ?
2. Référence : MSCI World seul, ou aussi un indice de la zone de l'action ?

---

## 5. Ordre de réalisation

1. **F1 — Historique des e-mails** : indépendante, livrable vite ; commence à accumuler des données dès sa mise en service, ce qui la rend utile le plus tôt possible.
2. **F2 — Journal, sans cours** : la saisie commence tôt (un journal ne vaut que par son ancienneté) ; liste, revues dues, verdict de la grille à la date de la décision, rappel dans le rapport hebdomadaire.
3. **F3 — Source de cours** : essai `GOOGLEFINANCE` d'abord, puis `PriceService` ; complète F2 (évolution depuis la décision).
4. **F4 — Tribunal** : dès que F3 donne des cours.

Pour chaque fonctionnalité : plan détaillé validé → implémentation par étapes (Sheet/Apps Script, puis Api et tests, puis Client et tests) → documentation et diagrammes dans le même geste → `dotnet test` au vert (Api, Client, Maui selon les projets touchés) → commit et PR sur demande.
