# SPECS.md — Maui (application Windows)

**Statut :** Implémenté (parité avec le site + agents IA Stock et Actualités, workflow d'analyse du portefeuille)  
**Version :** 1.2  
**Date :** 2026-11-02

---

## 1. Objectif

Offrir sur le PC du propriétaire une application native affichant le **même dashboard que le site InvestZapto**, avec les mêmes données, sans navigateur. Les fonctionnalités (connexion, KPI, répartitions, suivi, échéancier, mode confidentialité, synchronisation) sont spécifiées dans `src/Frontend/Client.Shared/Docs/SPECS.md` et ne sont pas redéfinies ici.

## 2. Exigences propres à l'application

| # | Exigence |
|---|---|
| 1 | Application Windows 10 (1809, build 17763) ou plus récent, installable ou mise à jour en une commande (`src/Frontend/Maui/Scripts/Update-App.ps1`) via un package MSIX signé : entrée « Suivi des Investissements » dans le menu Démarrer, épinglable à la barre des tâches, désinstallable depuis les Paramètres Windows |
| 2 | Fenêtre unique intitulée « Suivi des Investissements », contenant le dashboard |
| 3 | Les données viennent de l'Api de production (`https://invest.zapto.fr/`)  ; l'URL est fixe (non configurable) |
| 4 | Le même mot de passe que le site est demandé à la connexion ; session à expiration glissante d'1 h |
| 5 | Le mot de passe de session et la préférence « masquer les montants » sont stockés **chiffrés** par l'OS (jamais en clair sur disque) |
| 6 | Si une entrée stockée est illisible, elle est ignorée et supprimée : l'utilisateur retombe sur l'écran de connexion |
| 7 | Icône d'application (exécutable, barre des tâches, écran de démarrage) identique au favicon du site |
| 8 | Aucune clé d'API ni secret n'est embarqué dans l'application (un binaire se décompile) |
| 9 | Le lien « Documentation » ouvre le PDF du site hors de l'application |
| 10 | Aucune configuration n'est saisie dans l'application : l'endpoint du projet Azure AI Foundry et le nom du modèle (`gpt-5-mini` par défaut) sont lus dans l'Api (App Settings `AGENT_FOUNDRY_ENDPOINT`, `AGENT_FOUNDRY_MODEL`) à chaque lancement d'agent ; un changement côté Azure s'applique sans redémarrer l'application |
| 11 | Sur chaque ligne d'action (`Stock`) de la liste, une icône ouvre le choix d'un agent IA : **Analyse de l'action** ou **Actualités de la société**. La réponse s'affiche dans une boîte de dialogue, avec un indicateur de progression pendant l'exécution |
| 12 | Les agents répondent en un seul tour : pas de question finale, pas de conversation. Fermer la boîte de dialogue annule l'exécution |
| 13 | Si l'endpoint Foundry n'est pas configuré dans l'Api, ou si l'agent échoue, un message d'erreur est affiché dans la boîte de dialogue (l'application démarre normalement sans configuration) |
| 14 | Les agents s'exécutent dans le processus de l'application avec l'identité Azure du poste (`az login`) ; aucun secret Azure n'est embarqué. Leur usage consomme des tokens Azure AI Foundry facturés à l'usage |
| 15 | *(retiré le 2026-11-02)* Entrée de menu **Allocation du portefeuille** : l'étape d'allocation sert désormais le workflow d'analyse (n° 19), sans modèle depuis le 2026-11-04 |
| 16 | Le serveur MCP est appelé avec le mot de passe du dashboard déjà saisi à la connexion : aucune clé MCP n'est saisie ni stockée dans l'application. Si l'Api refuse le mot de passe, un message invite à se déconnecter puis à se reconnecter |
| 17 | Un agent qui ne répond pas au bout de 3 minutes est interrompu avec un message nommant l'étape bloquée (création de l'agent ou réponse du modèle) |
| 18 | L'application journalise son activité dans un fichier texte local (`logs/maui.log`, dossier de données de l'application, 1 Mo maximum) pour diagnostiquer un agent bloqué |
| 19 | La barre d'application propose un lien **Analyse**, à côté de **Suivi**, vers une page dont le bouton **Lancer l'analyse** démarre le workflow d'analyse du portefeuille (allocation et watchlist, contexte, répartitions géographique et sectorielle des actions et obligations en parallèle, puis synthèse par un agent, qui produit avertissements, forces, faiblesses et recommandations à partir de ces entrées et du profil de l'investisseur), affiche l'état de chaque étape pendant l'exécution, puis le rapport, conservé jusqu'à la fermeture de l'application mais jamais enregistré. En cas d'échec, la liste des étapes reste affichée au-dessus du message et indique celle qui a échoué. La qualité du rapport reste à évaluer. L'exécution est bornée à 3 minutes et s'annule avec le bouton **Annuler** ou si l'on quitte la page ; si l'Api refuse le mot de passe, un message invite à se reconnecter ; si le contexte revient sans aucun facteur (recherches web en échec), l'analyse échoue avec un message au lieu de produire un rapport sans fondement. L'étape contexte établit, par recherche web (au plus 15 recherches par analyse, faites par l'Api), l'état des lieux macro-économique et géopolitique à la date du jour, indépendamment du portefeuille ; aucune clé de recherche n'est saisie dans l'application |
| 20 | La page d'une action évaluée (`/evaluations/{isin}`) propose un panneau **Actualités** : son bouton lance l'agent Actualités sur l'action (nom et ISIN), avec progression et bouton **Annuler**. La réponse s'affiche dans la page et n'est jamais enregistrée ; elle est conservée pendant la session et réapparaît au retour sur l'action, jusqu'à la fermeture de l'application. Quitter la page ou passer à une autre action pendant une recherche l'annule. Panneau absent du site (voir `src/Frontend/Client.Shared/Docs/SPECS.md` §11.3) |

## 3. Hors périmètre (évolutions prévues)

- Agents Chat et Météo (déjà dans la bibliothèque `AgentAI.Core`, non exposés dans l'interface) — voir `CLAUDE.md` racine §14.
- Réglage de l'URL de l'Api et connexion Azure interactive (sans `az login`).
- Boucle conversationnelle avec les agents (questions de relance).
- Distribution à d'autres postes (certificat de confiance ou signature par une autorité).
- Exécution des tests et du build MAUI en CI.
