# SPECS.md — Client.Shared (dashboard partagé WASM + MAUI)

**Statut :** Implémenté  
**Version :** 1.10  
**Date :** 2026-12-17

---

## 1. Vue d'ensemble

Ces spécifications décrivent le dashboard tel qu'il s'affiche dans les deux hôtes (site `src/Frontend/Client/` et application `src/Frontend/Maui/`), qui partagent le même code. Avant toute page, un **écran de connexion** (§8) protège l'ensemble ; une fois connecté, le dashboard expose les pages suivantes, dont une réservée à l'application Windows :

| Route | Vue |
|---|---|
| `/` | Dashboard — état instantané du portefeuille |
| `/suivi` | Suivi — évolution de la performance dans le temps et échéancier de remboursement obligataire |
| `/evaluations` | Classement des évaluations d'actions (grille moat) — voir §11 |
| `/evaluations/{isin}` | Détail et historique des évaluations d'une action — voir §11.3 |
| `/analyse` | Analyse du portefeuille — application Windows uniquement (voir §3.7) |

---

## 2. En-tête KPI

5 cartes affichées en haut de chaque page :

| Carte | Source | Comportement si indisponible |
|---|---|---|
| Capital net engagé | `SnapshotDto.NetCapital` | `—` |
| Dernière mise à jour | `SnapshotDto.Date` | `—` |
| Actifs en portefeuille | `AssetDto[]` count | `0` |
| ROI / Capital Engagé | `PortfolioMetricsDto.RoiOnCapitalEngaged` | `N/A` |
| Risque moyen (0 – 4) | `PortfolioMetricsDto.AverageRisk` | `—` |

La carte ROI est colorée en vert (`roi-positive`) si positif, rouge (`roi-negative`) si négatif, neutre si `null`.

Les cartes **Capital net engagé** et **ROI (Capital Engagé)** affichent à droite de leur valeur jusqu'à cinq chips de variation, mesurant deux choses différentes :

- **Capital net engagé** : variation de `NetCapital` — combien a été versé/retiré sur la période, pas une performance
- **ROI (Capital Engagé)** : variation du `ROIC` (série TWR, `GetIndexedHistoryAsync`) — la vraie performance de marché du portefeuille, neutralisée de l'effet des versements/retraits

| Chip | Calcul | Source |
|---|---|---|
| J (quotidien) | `(last − ref) / ref × 100` | dernier vs avant-dernier point |
| S (hebdomadaire) | idem | dernier vs point ≤ J−7 |
| M (mensuel) | idem | dernier vs point ≤ J−30 |
| YTD (depuis le 1er janvier) | idem | dernier vs **1er point de l'année courante** |
| 1A (annuel) | idem | dernier vs point ≤ J−365 |

- Capital net engagé : calculé depuis `_snapshotHistory` (`GET /api/snapshot/history`), base `NetCapital`
- ROI (Capital Engagé) : calculé depuis `_performanceHistory` (`GET /api/portfolio/metrics/history`, série TWR), base `ROIC`
- Chip vert/rouge via `roi-positive` / `roi-negative`
- Chaque chip n'est affichée que si une référence existe pour sa période ; `null` (chip masquée) si historique insuffisant, aucun point de référence trouvé, ou valeur de référence = 0. Pour YTD avec un seul point dans l'année, la référence est ce point → variation `0 %`

---

## 3. Vue principale — Dashboard (`/`)

### 3.1 Vue initiale — 3 donuts côte à côte

3 graphiques à secteurs (ApexCharts) affichés simultanément :

| Donut | Dimension |
|---|---|
| Classes d'actifs | `AssetClass` |
| Types de supports | `SupportType` |
| Niveaux de risque | `Risk` (0–4) |

Cliquer sur un secteur active le **mode Master-Detail** pour la hiérarchie correspondante.

### 3.2 Mode Master-Detail — layout drill-down

Quand une hiérarchie est active, la vue affiche :
- **Colonne gauche (5/12)** : `DrillDownDonut` — graphique en mode plein écran avec fil d'Ariane en titre et bouton retour
- **Colonne droite (7/12)** :
  - `DistributionTable` si le niveau courant n'est pas le niveau feuille
  - `AssetTable` si le niveau feuille est atteint

### 3.3 Hiérarchies de drill-down

| Hiérarchie | Niveau 0 | Niveau 1 | Niveau 2 | Niveau 3 |
|---|---|---|---|---|
| Classes d'actifs | AssetClass | AssetType | Actifs (feuille) | — |
| Classes d'actifs (ETF_Stocks + toggle) | AssetClass | AssetType=ETF_Stocks | Information (thématique) | Actifs (feuille) |
| Classes d'actifs (Stocks/Bonds + géographie) | AssetClass | Stocks ou Bonds | Zone géographique | Actifs (feuille) |
| Classes d'actifs (Stocks/Bonds + secteur) | AssetClass | Stocks ou Bonds | Secteur économique | Actifs (feuille) |
| Types de supports | SupportType | Support | Actifs (feuille) | — |
| Niveaux de risque | Risk | Actifs (feuille) | — | — |

### 3.4 Toggle ETF_Stocks — groupement par thématique

Quand le drill-down Classes d'actifs atteint le niveau `AssetType = ETF_Stocks`, un switch **"Grouper par thématique"** apparaît dans l'en-tête du donut. Activé, il insère un niveau intermédiaire groupant les ETF_Stocks par leur champ `information` avant d'atteindre les actifs individuels. Désactivé, la hiérarchie descend directement aux actifs.

### 3.5 Tableau des actifs (niveau feuille)

Colonnes affichées : Nom, Valeur actuelle (€), Plus-value latente (€), ROI (%), Rendement (€).  
Tri : par valeur actuelle décroissante.  
Footer : somme de la colonne Valeur actuelle.  
Les champs `null` (données incomplètes) sont affichés `—`.

Dans le drill-down **par zone géographique** (§3.7), une colonne **Coefficient zone** (%) s'insère après Valeur actuelle : part de chaque actif allouée à la zone sélectionnée. Le total du footer est alors pondéré par ces coefficients au lieu d'être la somme brute des valeurs.

### 3.6 Tableau de distribution (niveaux intermédiaires)

Colonnes affichées : Nom, Valeur actuelle (€), Poids (%).  
Footer : total de la colonne Valeur actuelle.

### 3.7 Répartition géographique et par secteur (Stocks / Bonds — niveau 1)

Quand le drill-down Classes d'actifs atteint le niveau 1 et que la classe sélectionnée est `Stocks` ou `Bonds`, la colonne droite affiche **deux donuts côte à côte** à la place du tableau de distribution habituel :

- **Zones géographiques** : alimenté par `ViewModel.GetGeographyForClass(assetClass)`, pré-chargé au démarrage depuis `GET /api/portfolio/geography/{assetClass}`
- **Secteurs** : alimenté par `ViewModel.GetSectorForClass(assetClass)`, pré-chargé au démarrage depuis `GET /api/portfolio/sector/{assetClass}` (l'Api ne retient que les `AssetType` marqués éligibles, `GeoSectorEligible = TRUE` dans l'onglet `AssetType` du Sheet ; un secteur simple compte pour 100 % de la valeur de l'actif, une ventilation `Secteur : X% - …` la répartit au prorata)
- Si l'un de ces appels échoue, son donut reste vide (l'erreur est journalisée) sans empêcher le reste du dashboard de s'afficher

**Agents IA (MAUI uniquement)** : dans l'application Windows, chaque ligne `Stock` d'un `AssetTable` propose un bouton « Lancer un agent » ; un dialogue demande l'agent (Stock ou News), puis une fenêtre affiche la réponse (progression, résultat ou erreur). Absent du site web. Voir `CLAUDE.md` §7.10.

**Analyse du portefeuille (MAUI uniquement)** : le lien « Analyse » de la barre d'application ouvre une page avec un bouton **Lancer l'analyse** : ouvrir la page ne lance rien, car chaque analyse est payante. Le bouton lance le workflow d'analyse du portefeuille (allocation, contexte et répartitions en parallèle, puis synthèse). Pendant l'exécution, une carte regroupe les étapes en deux phases, « Collecte des données » puis « Rédaction ». Chaque ligne affiche le libellé de l'étape et une icône pour son état : cercle vide (en attente), animation (en cours), coche (terminée) ou icône d'erreur (en échec). Aucun état n'est écrit, et aucune durée ni aucun pourcentage n'est affiché, car la durée des appels au modèle n'est pas prévisible. Si l'analyse échoue, la carte, intitulée « Analyse interrompue », reste affichée au-dessus du message et indique l'étape en échec. La page affiche ensuite la date et le rapport : verdict sur chaque scénario de l'investisseur (conforté, fragilisé ou neutre, avec les faits et l'effet sur le portefeuille), avertissements, recommandations (direction, cible, niveau, confiance, moteur, justification), forces et faiblesses. Le rapport reste affiché si l'on change de page et que l'on revient, jusqu'à la fermeture de l'application ; il n'est pas enregistré. Un bouton **Annuler** interrompt l'analyse en cours et affiche « Analyse annulée. » ; quitter la page pendant l'exécution l'annule aussi. Les tokens déjà consommés restent facturés. Absente du site web. Voir `CLAUDE.md` §7.13.

**Paramètres des agents** : aucune page de saisie. La configuration des agents de l'application MAUI (endpoint Foundry, modèle) est lue dans l'Api, et le serveur MCP accepte le mot de passe du dashboard. Voir `CLAUDE.md` §7.12.

**Navigation zone** : cliquer sur une zone remplace les deux donuts par un `AssetTable` filtré via `ViewModel.GetAssetsForZone(assetClass, zone)` — actifs dont le champ `geography` contient la zone. Bouton **Retour** ramène aux deux donuts. Géré par `DashboardViewModel.SelectedZone`.

**Navigation secteur** : cliquer sur un secteur remplace les deux donuts par un `AssetTable` filtré via `ViewModel.GetAssetsForSector(assetClass, sector)` — actifs dont le champ `sector` contient ce secteur (secteur simple ou entrée de la ventilation), avec une colonne « Coefficient secteur » (`ViewModel.GetSectorCoefficients`) et un total pondéré, avec le même filtre d'éligibilité (`GeoSectorEligible`) que le donut pour que les totaux concordent. Bouton **Retour** ramène aux deux donuts. Géré par `DashboardViewModel.SelectedSector`.

`SelectedZone` et `SelectedSector` (`DashboardViewModel`) sont mutuellement exclusifs — en sélectionner un efface l'autre. Les deux sont indépendants de `PanelState`.

---

## 4. Vue Suivi (`/suivi`)

La vue présente 3 onglets (`MudTabs`/`MudTabPanel`) : Performance, Échéancier et Rapports, chacun occupant toute la hauteur disponible — plutôt qu'un empilement vertical. Chaque onglet charge ses données à sa première ouverture (indicateur de chargement propre à l'onglet) et les garde quand on y revient ; une erreur de chargement s'affiche dans l'onglet concerné sans affecter l'autre. Après une synchronisation manuelle, les onglets déjà ouverts sont rechargés.

### 4.1 Onglet "Performance"

Graphique en courbes (ApexCharts, `HistoryChart.razor`) représentant l'évolution de la performance, indexée à 100 à la date T0 (première entrée disponible). 3 séries :

| Série | Calcul | Masquée si |
|---|---|---|
| Portefeuille (ROIC) | TWR chaîné (rendement journalier neutralisant les flux de capital), base 100 — voir `src/Backend/Api/Docs/SPECS.md` §2.7 | jamais |
| LifeStrategy 40 | prix unitaire / prix T0 × 100 | `LifeStrategy` absent sur un point |
| MSCI World | prix unitaire / prix T0 × 100 | `MsciWorld` absent sur un point |

Les données sont fournies par `GET /api/portfolio/metrics/history` (`PerformancePointDto[]`), déjà normalisées base 100 par l'Api. Seuls les snapshots avec `NetCapital > 0`, `LifeStrategy` et `MsciWorld` renseignés sont inclus dans le calcul.

### 4.2 Onglet "Échéancier"

Graphique en barres **empilées** (ApexCharts, `BondScheduleChart.razor`, `Chart.Stacked`) représentant, par période, le capital obligataire remboursé (série `Chart_Series_BondSchedule`, bleu `#2383E2`) et les coupons à percevoir (série `Chart_Series_Coupons`, orange `#F2A93B`) ; la légende est affichée sous le graphique. **Sans animation** (`Chart.Animations.Enabled = false`) : animées, les deux séries montent séparément et semblent côte à côte avant de s'empiler ; les barres s'affichent donc directement à leur taille finale. La hauteur d'une barre est donc tout ce qui est perçu sur la période. Les coupons sont calculés par l'Api (taux annuel en colonne P de `Asset`, voir `src/Backend/Api/Docs/SPECS.md` §2.5).

Les données sont fournies par `GET /api/assets/bondschedule` (`BondScheduleDto[]`), agrégées **par mois** par l'Api (granularité la plus fine), avec le détail par obligation (`bonds[]`) — voir `src/Backend/Api/Docs/SPECS.md` §2.5 pour la logique de calcul. C'est le Client qui ré-agrège ensuite ces données mensuelles en trimestre ou en année pour l'affichage (`BondScheduleViewModel.BondScheduleDisplayed`), sans nouvel appel réseau.

**Bascule trimestre/année** : un `MudSwitch` (`BondScheduleQuarterlyView`, clé `BondSchedule_QuarterlyToggle`) au-dessus du graphique permet de choisir la granularité d'affichage. Par défaut, la vue est annuelle. Chaque bascule réinitialise la période sélectionnée pour le drill-down.

**Drill-down au clic** : cliquer sur une barre (période — année ou trimestre selon le mode actif) affiche un tableau (`BondScheduleDetailTable.razor`) précédé d'un en-tête rappelant la période sélectionnée (clé `BondSchedule_DetailTitle`, ex. "2027" ou "T2 2027"), listant les obligations de cette période en colonnes Nom / Capital / Coupons / Total (clés `Col_Name`, `Col_Capital`, `Col_Coupons`, `Table_Total`), avec une ligne de total par colonne. Une obligation qui apparaît sur deux mois de la période (coupon un mois, capital un autre) n'occupe qu'une ligne ; une obligation qui ne verse qu'un coupon sur la période y figure avec un capital à 0 ; les lignes sans rien à percevoir sont masquées. Sur écran large (`MudItem md="7"`/`md="5"`), le tableau apparaît à droite du graphique, côte à côte — le graphique passant de `md="12"` (pleine largeur, aucune période sélectionnée) à `md="7"` dès qu'une période est cliquée. Sur écran étroit (`xs="12"` sur les deux blocs), le tableau reste empilé sous le graphique.

---

### 4.3 Onglet "Rapports"

Historique des rapports hebdomadaires (`GET /api/reports`, `WeeklyReportEntry[]`, voir `src/Backend/Api/Docs/SPECS.md` §2.20), affiché par `ReportHistoryTab.razor` (`ReportHistoryViewModel`). L'onglet défile verticalement (`overflow-y:auto`). Sans rapport, il affiche `Reports_Empty` ; en cas d'échec, `Error_LoadingReports` avec le message.

Trois sections (`MudPaper`), chacune avec une courbe et un tableau d'une ligne par rapport, du plus récent au plus ancien :

| Section | Courbe | Tableau |
|---|---|---|
| Capital net engagé (`Kpi_NetCapital`) | `ReportLineChart`, montant en € (masqué par le mode confidentialité), bleu `#2383E2` | `ReportFigureTable` : Date, Valeur, S, M, YTD, 1A |
| ROI capital engagé (`Kpi_RoiCapital`) | `ReportLineChart`, en %, vert `#4DAB9A` ; un rapport sans ROI n'a pas de point | `ReportFigureTable`, mêmes colonnes |
| Répartition par classe d'actifs (`Reports_AssetClasses`) | `ReportAssetClassChart` : aires empilées, une série par classe (palette des classes d'actifs), en poids (axe 0–100 %) par défaut, en valeur via l'interrupteur `Reports_ShowWeights` | `ReportAssetClassTable` : Date, une colonne par classe (valeur et, dessous, poids), Total |

- Variations : `ToSignedPercentage`, classe `roi-positive` / `roi-negative` ; une période sans référence s'affiche « — », comme dans l'e-mail.
- Classes d'actifs : toutes celles rencontrées dans un rapport, triées par poids dans le plus récent (une classe disparue vient en dernier), puis par nom ; libellés traduits par `Translations.resx` (même clés que les donuts). Une classe absente d'un rapport compte pour 0 dans la courbe et s'affiche « — » dans le tableau. Le total est la somme des classes du rapport.
- Mode confidentialité : montants des tableaux et axe des courbes en € masqués (`*****`) ; ROI, variations et poids restent visibles.

---

## 5. Page de chargement

Affichée pendant les deux phases de démarrage :
1. **Phase hôte** (`index.html` de l'hôte) : téléchargement du runtime Blazor (WASM) ou démarrage du `BlazorWebView` (MAUI)
2. **Phase données** (`Dashboard.razor`) : pendant les appels API parallèles à l'initialisation

Overlay plein écran (`position: fixed`, `z-index: 9999`) — couvre la barre de navigation. Texte "Chargement" animé en typewriter (lettre par lettre, 1s), maintenu 1s, puis réinitialisé — sans écriture inversée. Police 38px semi-bold, couleur `#787774`. Classes CSS : `.loading-screen`, `.loading-text` dans `css/app.css`.

---

## 6. Formatage

| Méthode | Exemple de sortie |
|---|---|
| `value.ToEurAmount()` | `€ 12 345,67` |
| `value.ToEurAmount(hidden: true)` | `*****` |
| `value.ToPercentage()` | `15,50 %` |
| `value.CssRoiClass()` | `"roi-positive"` / `"roi-negative"` / `""` |
| `value.ToSignedPercentage()` | `"+1,23 %"` / `"-0,45 %"` |

---

## 7. Mode confidentialité (masquage des montants)

Entrée du menu « ⋮ » de la barre d'application (icône `Visibility`/`VisibilityOff`) qui masque tous les montants en euros affichés dans l'application (KPIs, tableaux d'actifs/répartition/échéancier, tooltips et axes des graphiques ApexCharts) — utile pour un partage d'écran.

- Masquage : chaîne fixe `*****` à la place du montant formaté.
- État persisté (clé `investissements.hideAmounts`) via `IKeyValueStore` — `localStorage` du navigateur sur le site, stockage sécurisé de l'OS dans l'application MAUI ; retrouvé au rechargement / redémarrage.
- La bascule se trouve dans le menu « ⋮ » de la barre d'application (voir §9).
- Voir `src/Frontend/Client.Shared/Docs/CLAUDE.md` §7.6 pour le détail d'implémentation (`IPrivacyModeService`).

---

## 8. Écran de connexion

Tant que l'utilisateur n'est pas authentifié, seul `LoginGate` est affiché (logo, champ mot de passe, bouton de validation) — aucune route du dashboard n'est montée.

- Le mot de passe saisi est testé via `GET /api/auth/verify`, mémorisé via `IKeyValueStore`, puis envoyé automatiquement (`x-dashboard-password`) sur chaque appel à l'Api.
- Session à **expiration glissante d'1 h** : chaque appel réussi la repousse ; après 1 h sans appel réussi, retour à l'écran de connexion.
- Mot de passe refusé (réponse 401) : message d'erreur `Login_InvalidPassword` ; bouton désactivé pendant la vérification.
- Api en panne ou injoignable : message `Login_ServiceUnavailable`, qui ne met pas le mot de passe en cause. Au démarrage, une session mémorisée qui ne peut pas être vérifiée n'est pas effacée : l'écran de connexion s'affiche, et le démarrage suivant la revérifie.

---

## 9. Barre d'application et menu « ⋮ »

Barre en haut de page : logo + titre, liens **Portefeuille** (`/`), **Suivi** (`/suivi`), **Évaluations** (`/evaluations`) et, dans l'application Windows uniquement, **Analyse** (`/analyse`), puis le menu « ⋮ » :

| Entrée | Action |
|---|---|
| Masquer / Afficher les montants | Bascule le mode confidentialité (§7) |
| Synchroniser | Relance l'ETL via `POST /api/sync`, puis recharge les données des pages ouvertes (dashboard, suivi, classement des évaluations) sans recharger le navigateur : l'écran actuel reste affiché, avec un spinner dans le menu. Notification ensuite : succès (avec le nombre d'actifs ajoutés s'il est > 0) ou erreur. Si seul le rechargement échoue, l'écran garde ses données et une erreur le signale |
| Documentation | Ouvre `docs/presentation.pdf` du site (lien absolu construit depuis l'URL de l'Api — nouvel onglet / navigateur externe) |
| Déconnexion | Efface la session et revient à l'écran de connexion |

---

## 10. Hôtes

| Hôte | Particularités fonctionnelles |
|---|---|
| Site (`src/Frontend/Client/`) | Stockage de session dans `localStorage` ; Api à la même origine que le site |
| Application Windows (`src/Frontend/Maui/`) | Stockage chiffré (`SecureStorage`) ; Api de production (URL fixe) ; voir `src/Frontend/Maui/Docs/SPECS.md` |

---

## 11. Évaluations d'actions (`/evaluations`)

Les évaluations sont enregistrées par l'outil MCP `save_stock_evaluation` (grille moat : 9 critères notés sur 10, score sur 90 ; verdict tiré d'un score sur 100, SRS_39) ; le dashboard les consulte et les archive, sans jamais en créer. Données : `GET /api/evaluations` (classement), `GET /api/evaluations/{isin}` (historique avec détail et rapport), `DELETE /api/evaluations/{isin}` (archivage) — voir `src/Backend/Api/Docs/SPECS.md`.

### 11.1 Classement

| Colonne | Contenu |
|---|---|
| (case) | Sélection pour la comparaison (§11.4) — 3 au plus, les autres cases se grisent |
| Rang | Position dans le classement complet (score moat, puis score sur 100, puis date, décroissants) ; un filtre ne renumérote pas |
| Nom, Pays | Tels qu'enregistrés |
| Secteur | Traduit avec les libellés des donuts sectoriels du dashboard (« Healthcare » → « Santé », « Consumer Staples » → « Conso. courante ») ; un secteur inconnu s'affiche tel qu'enregistré |
| Capitalisation | Small / Mid / Large |
| Moat | Pastille `score/90` : vert ≥ 64, orange 50–63, rouge < 50 ; flèche ↑ ou ↓ si l'évaluation précédente avait un autre score, avec en infobulle « ancien → nouveau (évaluation du jj/mm/aaaa) ». Un clic ouvre le panneau (§11.2) |
| Q, P, T | Qualité, prix et tendance, sur 100. L'en-tête porte une infobulle |
| Score | Score sur 100 |
| Verdict | Achat conseillé (vert), Achat possible (bleu), Surveiller (orange), À fuir pour le moment (rouge), en pastille pleine |
| Graphique | Date de la capture graphique, avec la pastille « périmé » si elle a plus de 14 jours |
| Date | Date de la dernière évaluation |
| Statut | Portefeuille (prioritaire), Watchlist ou « — » |
| (corbeille) | Retire l'action du classement après confirmation « Supprimer X du classement ? » ; l'historique reste dans le Sheet. Notification de succès ou d'erreur |

- Le tableau défile horizontalement si l'écran est trop étroit.
- Filtres combinables, effaçables : verdict, statut, pays. La liste Pays ne propose que les pays présents dans le classement ; si la dernière action du pays filtré disparaît (archivage, synchronisation), le filtre est effacé. L'enveloppe n'est ni affichée ni filtrable dans le classement : elle figure sur la page de l'action (§11.3).
- Un clic sur la ligne ouvre la page de l'action (§11.3).
- Classement vide : « Aucune évaluation enregistrée. » ; aucun résultat filtré : « Aucune évaluation ne correspond aux filtres. »

### 11.2 Panneau latéral

S'ouvre à droite sans quitter le classement ; contenu chargé à l'ouverture (dernière évaluation non archivée). Il affiche le détail commun (§11.5), un lien vers la page de l'action et un bouton de fermeture. Retirer l'action affichée ferme le panneau.

### 11.3 Page d'une action (`/evaluations/{isin}`)

En-tête (nom ; ticker · ISIN · pays · secteur traduit comme au §11.1 · enveloppe (PEA, CTO ou Assurance vie) · taille), détail commun (§11.5) de la dernière évaluation, et historique de ses évaluations non archivées (date, score moat, score sur 100, verdict). ISIN inconnu ou action retirée du classement : « Aucune évaluation pour cette action. »

**Application Windows uniquement :** un panneau « Actualités » lance l'agent Actualités sur demande (nom et ISIN de l'action), avec progression et bouton Annuler ; la réponse est affichée mais jamais enregistrée. Elle est conservée pendant la session : en revenant sur l'action, elle réapparaît sans nouvelle recherche, jusqu'à la fermeture de l'application ; une nouvelle recherche la remplace, une recherche en erreur ou annulée la laisse en place pour la visite suivante. Quitter la page ou changer d'action pendant une recherche l'annule, et rien n'est conservé. Absent du site.

### 11.4 Comparaison

Le bouton **Comparer (n/3)** est actif à partir de deux actions cochées. Il ouvre une boîte de dialogue avec un radar des 9 critères (une série par action, échelle fixe de 0 à 10) et un tableau : score moat, qualité, prix, tendance, score sur 100, verdict, date du graphique, statut, puis une ligne par critère. Un critère absent compte 0. Si moins de deux actions ont une évaluation lisible, un message d'erreur remplace la boîte de dialogue.

### 11.5 Détail commun d'une évaluation

Score moat, verdict, date, puis un tableau (qualité, prix, tendance et phase Weinstein, score sur 100, date du graphique), synthèse et deux onglets :
- **Analyse** : les 9 critères dans l'ordre de la grille (barre sur 10 colorée comme le score, justification, icône « Données partielles » le cas échéant), valorisation (cours, PER, VE/EBITDA, prix d'entrée ; une valeur absente n'est pas affichée), catalyseurs, contre-thèse, décorrélation avec le portefeuille.
- **Rapport complet** : le rapport markdown (titres, listes, tableaux). Le HTML qu'il contient est affiché comme du texte, et seuls les liens web (`http`, `https`, `mailto`) et relatifs sont conservés. Onglet grisé s'il n'y a pas de rapport.
