# Statistiques de jeu (Unity Analytics)

Ajoutées le 24/12/2026 (idée 18). Module `com.unity.services.analytics` 6.3.0. Tout le code est dans `Assets/Scripts/Core/Stats.cs` ; la fenêtre d'accord est `SafeArea/Statistiques` (`StatsPanel`) ; la case est dans les Réglages (`StatsToggle`).

- **Sans accord, rien ne démarre** : ni collecte, ni envoi. Après un oui puis un non, les données envoyées sont effacées chez Unity.
- **Hors connexion**, le jeu marche ; les événements partent plus tard.
- **Le moteur Unity envoie aussi des données de lui-même, sans demander.** Deux envois sont coupés, ne pas les rallumer :
  - statistiques de matériel (`cdp.cloud.unity3d.com`, `config.uca.cloud.unity3d.com`) : `Stats.StopEngineStats` ;
  - diagnostics (`engine-data.unity3d.com`, allumés par défaut depuis Unity 6.7) : `PublicBuild.NoEngineDiagnostics`, car le réglage est dans `Library`, pas dans git.
- **À refaire après une mise à jour de Unity** : lancer l'APK neuve sur le téléphone virtuel, `adb emu network capture start`, ne pas répondre à la fenêtre : aucune adresse `unity3d.com` ne doit apparaître. L'éditeur ne montre pas ces envois.

## Les événements (site de Unity : Analytics > Event Manager, environnement « production »)
**Unity jette les événements qu'il ne connaît pas.** Les 12 ci-dessous y ont été créés et activés le 24/12/2026. Pour en ajouter un : même nom exactement, créer aussi ses paramètres, et cocher « Enable event » (décoché par défaut).

| Événement | Paramètres | Quand |
|---|---|---|
| `tuto_etape` | `etape` | une étape du tuto s'affiche |
| `tuto_passe` | `etape` | bouton « Passer » |
| `booster_ouvert` | `album`, `special`, `total` | un booster est ouvert (`total` = depuis le début) |
| `reserve_vide` | `total` | le dernier booster de la réserve vient d'être ouvert |
| `ecran` | `ecran` | changement d'écran |
| `jeu_quitte` | `ecran`, `secondes` | le jeu passe en arrière-plan |
| `combat_debut` | `zone`, `niveau` | une partie de Conquête commence |
| `combat_fin` | `zone`, `niveau`, `resultat` | elle se termine (`gagne`, `perdu`, `egalite`) |
| `combat_abandon` | `zone`, `niveau`, `tour` | retour avant la fin |
| `carte_fabriquee` | `rarete` | carte fabriquée avec de la poussière |
| `recompense` | `type` | `cadeau_du_jour`, `mission`, `album`, `quiz`, `evenement` |
| `reglage` | `reglage`, `valeur` | langue ou couleur changée |

Types : entiers pour `etape`, `total`, `secondes`, `niveau`, `tour` ; booléen pour `special` ; texte pour les autres.
`zone` : nom de l'album de la zone, ou `tour` pour la Tour sans fin. Boss = niveau 10 hors de la tour.
`tuto_etape` et `tuto_passe` : depuis la 1.24, les étapes du combat vont de 13 à 31 (avant : 17 à 35).
