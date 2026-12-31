### Spécifications fonctionnelles

#### KPIs d’en-tête

SRS_01 Le capital net engagé (NetCapital) doit être affiché en euros

SRS_12 La date de la dernière mise à jour des données doit être affichée

SRS_13 Le nombre total d’actifs en portefeuille doit être affiché

SRS_15 Le ROI du portefeuille doit être affiché :
- ROI (Capital Engagé) = TotalReturns / NetCapital × 100
où TotalReturns = plus-values réalisées et latentes depuis l'origine (les cours sont saisis à la main chaque jour)

SRS_17 Le risque moyen du portefeuille (0–4) doit être affiché, calculé comme la moyenne pondérée par la valeur actuelle des actifs

#### Répartition par classes d’actifs

SRS_02 Afficher dans le dashboard la répartition du portefeuille en pourcentage en fonction des classes d’actifs à la date du jour sous forme de graphique à secteurs

SRS_03 Lorsque l’utilisateur sélectionne une classe d’actifs sur le graphique à secteurs présentant les classes d'actifs, un nouveau graphique à secteurs s’affiche présentant la répartition des types d’actifs de la classe en pourcentage, le nouveau graphique occupe toute l'espace de la vue principale. Seul ce graphique est affiché, ainsi qu'un tableau à côté (SRS_19) listant la liste des types d'actifs. (Master-Detail)

SRS_04 Lorsque l’utilisateur sélectionne un type d’actifs sur le graphique à secteurs présentant les types d'actifs, un nouveau graphique à secteurs s’affiche présentant la répartition des actifs du type en pourcentage, le nouveau graphique occupe toute l'espace de la vue principale. Seul ce graphique est affiché, ainsi qu'un tableau à côté (SRS_19) listant la liste des actifs du type. (Master-Detail)

#### Répartition par types de supports

SRS_05 Afficher dans le dashboard la répartition du portefeuille en pourcentage en fonction des types de supports à la date du jour sous forme de graphique à secteurs

SRS_06 Lorsque l’utilisateur sélectionne un type de supports sur le graphique à secteurs, un nouveau graphique à secteurs s’affiche présentant la répartition des supports du type en pourcentage, le nouveau graphique occupe toute l'espace de la vue principale. Seul ce graphique est affiché, ainsi qu'un tableau à côté (SRS_19) listant la liste des supports. (Master-Detail)

SRS_07 Lorsque l’utilisateur sélectionne un support sur le graphique à secteurs, un nouveau graphique à secteurs s’affiche présentant la répartition des actifs du support en pourcentage, le nouveau graphique occupe toute l'espace de la vue principale. Seul ce graphique est affiché, ainsi qu'un tableau à côté (SRS_19) listant la liste des actifs du support. (Master-Detail)

#### Répartition par niveau de risque

SRS_09 Afficher dans le dashboard la répartition du portefeuille en pourcentage en fonction des niveaux de risque à la date du jour sous forme de graphique à secteurs

SRS_10 Lorsque l’utilisateur sélectionne un niveau de risque sur le graphique à secteurs, un nouveau graphique à secteurs s’affiche présentant la répartition des actifs de ce niveau en pourcentage, le nouveau graphique occupe toute l'espace de la vue principale. Seul ce graphique est affiché, ainsi qu'un tableau à côté (SRS_19) listant la liste des actifs du support. (Master-Detail)

### Vue Principale
SRS_16 Le contenu de la vue principale (du dashboard) intègre les 3 graphiques à secteurs (SRS_02, SRS_05, SRS_09)
    - Portefeuille suivant les classes d'actifs
    - Portefeuille suivant les types de support
    - Portefeuille suivant les niveaux de risque

#### Navigation

SRS_08 Un contrôle graphique doit permettre de revenir au graphique à secteurs précédent et de revenir à la vue précédente
- Classes d’actifs(Parent) → (Detail)Types d’actifs(Parent) → (Detail)Actifs du type
- Classes d’actifs(Parent) → Stocks ou Bonds → (Géographie)Zones → (Detail)Actifs de la zone
- Classes d’actifs(Parent) → Stocks ou Bonds → (Secteur)Secteur économique → (Detail)Actifs du secteur
- Types de supports(Parent) → (Detail)Supports(Parent) → (Detail)Actifs du support
- Niveaux de risque(Parent) → (Detail)Actifs du niveau

#### Détail des actifs

SRS_14 Lorsque le dernier niveau de drill-down est atteint (actifs du type, actifs du support, actifs du niveau de risque), un tableau s'affiche à côté du graphique à secteurs (SRS_19) présentant pour chaque actif : le nom, la valeur actuelle en euros, la plus-value latente en euros, le ROI en % et le rendement en euros. Dans le drill-down par zone géographique (SRS_21), une colonne « coefficient de zone » (SRS_30) s'ajoute après la valeur actuelle ; dans le drill-down par secteur (SRS_22), une colonne « coefficient de secteur » (SRS_30) s'y ajoute de la même façon

#### ETF Stocks — Groupement par thématique

SRS_18 Lorsque le drill-down Classes d'actifs atteint le type d'actif `ETF_Stocks`, un toggle "Grouper par thématique" doit permettre d'activer un niveau intermédiaire groupant les ETF_Stocks par leur champ `information` avant de descendre aux actifs individuels

#### Répartition géographique

SRS_20 Lorsque le drill-down Classes d'actifs atteint le niveau 1 (type d'actif) sur la classe `Stocks` ou `Bonds`, la colonne droite du mode Master-Detail affiche **deux graphiques à secteurs côte à côte** : la répartition géographique pondérée et la répartition par secteur économique des actifs éligibles.

SRS_21 Lorsque l'utilisateur sélectionne une zone géographique sur le graphique de répartition géographique (Stocks/Bonds niveau 1), un tableau remplace les deux graphiques et liste les actifs de la classe dont le champ `geography` contient la zone sélectionnée. Un bouton retour permet de revenir aux deux graphiques.

SRS_22 Lorsque l'utilisateur sélectionne un secteur économique sur le graphique de répartition par secteur (Stocks/Bonds niveau 1), un tableau remplace les deux graphiques et liste les actifs de la classe appartenant à ce secteur. Un actif peut être réparti sur plusieurs secteurs (`Secteur : X% - …`) : sa valeur est alors ventilée au prorata dans le graphique. Un bouton retour permet de revenir aux deux graphiques.

SRS_23 Les sélections zone géographique et secteur économique sont mutuellement exclusives — en sélectionner une efface l'autre.

#### Layout en mode Master-Detail

SRS_19 En mode Master-Detail (drill-down actif), le graphique à secteurs occupe la partie gauche de la vue et le tableau de données (distribution ou actifs selon le niveau) occupe la partie droite en mode côte à côte

#### Vue Suivi

SRS_11 Afficher un graphique en courbe représentant l’évolution de la performance du portefeuille dans le temps, comparée aux références LifeStrategy 40 et MSCI World. Les 3 courbes sont indexées à une base commune à la date T0 (première date disponible dans l’historique) afin de permettre une comparaison relative de la performance.

SRS_24 Afficher un graphique en barres empilées représentant, par période, le capital obligataire remboursé et les coupons à percevoir, agrégés depuis les actifs dont le champ `information` contient une échéance au format `MM/AAAA`. Les coupons sont calculés à partir du taux annuel saisi en colonne P de l'onglet `Asset` (coupon annuel, versé à chaque anniversaire du mois d'échéance, seuls les coupons à venir sont comptés). La granularité est l'année par défaut ; un interrupteur permet de passer au trimestre (SRS_28).

SRS_25 La vue Suivi présente le graphique de performance (SRS_11), l'échéancier obligataire (SRS_24) et l'historique des rapports hebdomadaires (SRS_41) sous forme de 3 onglets, plutôt qu'empilés verticalement avec défilement. Chaque onglet charge ses données à sa première ouverture et les garde quand on y revient.

SRS_26 Lorsque l'utilisateur clique sur une barre (année ou trimestre selon la granularité) de l'échéancier obligataire, un tableau affiche la liste des obligations de cette période avec leur nom, le capital remboursé, les coupons et leur somme, ainsi qu'une ligne de total pour chacune de ces colonnes.

SRS_27 Sur écran large, le tableau du détail par obligation (SRS_26) s'affiche à droite du graphique de l'échéancier, côte à côte, plutôt qu'empilé en dessous — sur écran étroit il reste empilé sous le graphique.

SRS_28 Un interrupteur au-dessus de l'échéancier obligataire permet de basculer l'affichage entre année et trimestre ; la bascule réinitialise la période sélectionnée et ne déclenche aucun nouvel appel réseau (les données sont agrégées au mois par l'Api puis ré-agrégées par le Client)

SRS_40 Après chaque envoi du rapport hebdomadaire, ses principaux chiffres sont conservés dans le Google Sheet, une ligne par rapport, jamais modifiée : capital net engagé, ROI du capital engagé, leurs variations S / M / YTD / 1A, et répartition par classe d'actifs (nom, valeur, poids). Le nombre d'actifs, le risque moyen et les répartitions par type de support et par niveau de risque ne sont pas conservés. Un échec de l'historisation n'empêche jamais l'envoi ; les rapports antérieurs à la mise en service ne sont pas récupérés.

SRS_41 Un onglet « Rapports » de la vue Suivi affiche cet historique (SRS_40) en trois sections, chacune avec une courbe dans le temps et un tableau (une ligne par rapport, du plus récent au plus ancien) : capital net engagé et ROI du capital engagé (date, valeur, variations S / M / YTD / 1A colorées en vert ou rouge, « — » pour une période sans référence), puis répartition par classe d'actifs (aires empilées, en poids par défaut ou en valeur ; tableau d'une colonne par classe, valeur et poids, plus le total). Une classe absente d'un rapport compte pour zéro dans la courbe et s'affiche « — » dans le tableau. Le mode confidentialité masque les montants, pas les pourcentages. Tant qu'aucun rapport n'est enregistré, l'onglet l'indique.

#### Authentification

SRS_29 Tout le dashboard est protégé par un mot de passe unique : tant qu'il n'a pas été saisi correctement, seul un écran de connexion est affiché. La session expire après 1 h sans appel réussi (expiration glissante). Le mot de passe n'est jamais embarqué dans le code ; l'Api refuse (401) toute requête sans le bon mot de passe, sauf l'endpoint MCP (protégé par sa propre clé ou ce même mot de passe)

#### Coefficient géographique

SRS_30 Dans le tableau des actifs d'une zone géographique (SRS_21), la colonne « coefficient de zone » affiche pour chaque actif la part de sa valeur allouée à cette zone ; le total du tableau est pondéré par ces coefficients. Il en va de même pour la colonne « coefficient de secteur » dans le tableau des actifs d'un secteur (SRS_22)

#### Synchronisation manuelle

SRS_31 Un menu de la barre d'application propose « Synchroniser » : l'action relance l'ETL complet (synchro des actifs depuis le Bilan, création des actifs manquants, snapshot du jour) sans attendre le déclenchement automatique de 06h00, recharge les données affichées sans recharger la page ni passer par le cache de l'Api, affiche un indicateur d'attente puis une notification de succès ou d'erreur

#### Mode confidentialité

SRS_32 Un bouton du menu de la barre d'application masque tous les montants en euros (KPI, tableaux, infobulles et axes des graphiques) pour le partage d'écran ; ce choix est mémorisé entre deux sessions. Ce n'est pas une frontière de sécurité

#### Application Windows

SRS_33 Une application Windows (MAUI) affiche le même dashboard, avec les mêmes fonctionnalités et les mêmes données que le site, sans navigateur (voir `src/Frontend/Maui/Docs/SPECS.md`). Elle stocke le mot de passe de session chiffré par le système

#### Accès par assistant IA

SRS_34 Un endpoint MCP (JSON-RPC, protégé par clé) expose en lecture les données du portefeuille (actifs, répartitions, métriques, snapshots, géographie, watchlist, classement des évaluations d'actions) à un assistant IA compatible (Claude Code, Claude Desktop, Claude Web). Chaque outil indique s'il lit ou écrit (`readOnlyHint`) : tous lisent, sauf l'enregistrement d'une évaluation (SRS_36)

#### Évaluations d'actions

SRS_36 Un outil MCP enregistre une évaluation d'action selon la grille moat (9 critères notés sur 10, score sur 90) dans le Google Sheet, une ligne par évaluation, l'historique étant conservé. La date de l'évaluation est celle du jour par défaut, ou une date passée pour exporter une analyse ancienne. Toute entrée invalide est refusée sans rien écrire, avec la liste de tous les problèmes : ISIN invalide (longueur, préfixe pays, clé de contrôle), type autre que `Moat`, score hors bornes, critère manquant, inconnu ou mal noté, verdict ou score incohérent (SRS_39), date de graphique absente ou future, valeur d'énumération inconnue, texte de plus de 50 000 caractères. Enregistrer une action retirée du classement l'y remet. Un second outil MCP renvoie le classement (SRS_37), filtrable par verdict, détention et watchlist, avec en option le détail des critères (jamais le rapport complet)

SRS_37 Le classement des évaluations présente une ligne par action non archivée : sa dernière évaluation, le score de l'évaluation précédente du même type, et deux états calculés à chaque lecture, jamais stockés. « En portefeuille » : un actif de même ISIN a une valeur actuelle strictement positive. « En watchlist » : une action de la watchlist porte le même nom normalisé (sans accents, ponctuation ni forme juridique) ; l'ISIN de la watchlist n'est pas utilisé. Tri par score sur 100, puis par score moat, puis par date, décroissants. Retirer une action du classement l'archive (toutes ses évaluations), sans rien supprimer

SRS_39 Le verdict d'une évaluation vient d'un score sur 100 : 35 % qualité (score moat ramené sur 100), 35 % prix (écart entre le cours et le prix d'entrée, par paliers de 20) et 30 % tendance (Weinstein). « Achat conseillé » à partir de 75, « Achat possible » de 60 à 74, « Surveiller » de 45 à 59, « À fuir pour le moment » en dessous, ou quel que soit le score si l'action est en phase 4. Le serveur recalcule la qualité et le score (tolérance de 1 point) ainsi que le verdict, et refuse toute incohérence. Une évaluation sans qualité, prix, tendance, phase ou date de graphique n'est pas lisible : elle est ignorée

SRS_38 Une page « Évaluations » du dashboard (site et application Windows) affiche ces actions, classées par score moat puis par score sur 100 et par date : rang, nom, pays, secteur, taille, score moat coloré (vert à partir de 64, orange de 50 à 63, rouge en dessous) avec la tendance par rapport à l'évaluation précédente, qualité, prix, tendance, score sur 100, verdict coloré, date du graphique (marquée « périmé » au-delà de 14 jours), date et statut (portefeuille, watchlist ou aucun). Le classement est filtrable par verdict, statut et pays, le rang restant celui du classement complet. Un clic sur le score moat ouvre un panneau latéral avec le détail de la dernière évaluation : 9 critères notés sur 10 avec leur justification et un marqueur de données partielles, valorisation, catalyseurs, contre-thèse, décorrélation et rapport complet. Un clic sur la ligne ouvre la page de l'action (dont l'enveloppe : PEA, CTO ou assurance vie), avec le même détail et l'historique de ses évaluations. Deux ou trois actions cochées se comparent sur un radar des 9 critères. Retirer une action du classement (SRS_37) demande une confirmation. Le rapport est affiché sans exécuter de HTML ni de lien autre que web. Dans l'application Windows, la page de l'action peut lancer l'agent Actualités à la demande (SRS_35)

#### Agents IA (application Windows)

SRS_35 Dans l'application Windows uniquement, une icône sur chaque action (`Stock`) du tableau des actifs permet de lancer un agent IA — analyse de l'action ou actualités de la société — dont la réponse s'affiche en un seul tour dans une boîte de dialogue (progression, résultat ou erreur ; fermer la boîte annule l'exécution). Aucune saisie n'est nécessaire : l'endpoint Azure AI Foundry et le modèle sont servis par l'Api. La page d'une action évaluée lance aussi l'agent Actualités à la demande (SRS_38). Une page « Analyse » lance aussi, sur un bouton, un workflow d'analyse du portefeuille et affiche son rapport. Absent du site web (voir `src/Frontend/Maui/Docs/SPECS.md`)
