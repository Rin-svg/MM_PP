# SlideStudio — application de présentation en C# (WinForms)

Projet de cours réalisé en **équipe de 5** : une application de présentation « type PowerPoint », écrite en C# avec une interface WinForms.

**État actuel : M1 à M6 sont fusionnés dans `main`; M7 (design, accessibilité et qualité) est en cours.** Le modèle, la validation et l'historique du Core sont couverts par 219 tests; les Presenters par 12 tests; le stockage `.slds` par 12 tests et l'UI par 33 tests. Les médias sont embarqués dans `media/` et validés avant décodage (format, taille et dimensions). La fenêtre M4 est reliée aux Presenters : documents, diapositives, menu contextuel, état du document et propriétés du texte et des formes via la liste des éléments. L'interface adopte un thème sombre bleu-nuit à accents orange, des panneaux arrondis et des boutons animés au survol et au clic; les combinaisons de texte et de fonds du thème, y compris les cartes d'accueil survolées, sont testées pour un contraste d'au moins 4,5:1. Les commandes de la barre d'outils ont des noms et descriptions accessibles; l'accueil, le chargement et le canevas exposent leur état aux lecteurs d'écran. L'écran d'accueil propose la création ou l'ouverture d'une présentation, avec une transition de chargement animée et des illustrations en perspective. La sélection multiple, le copier/couper/coller, la duplication, la suppression et l'ordre de superposition sont accessibles par le menu Édition et le menu contextuel. Le panneau applique la mise en forme à toutes les zones de texte sélectionnées, montre les valeurs mixtes pour gras/italique et synchronise les changements avec l'historique. Les propriétés des éléments proposent des effets d'entrée, d'emphase et de sortie; les diapositives proposent des transitions jouées dans le diaporama et sauvegardées dans `.slds`. Le `SlideRenderer` dessine texte, formes et images à plusieurs échelles; le `SlideCanvas` affiche le rendu, prend en charge le zoom ancré à la souris, le déplacement de la vue, la sélection multiple, la rotation, le déplacement et le redimensionnement avec annulation groupée du geste. Le diaporama, l'export PNG/PDF et les miniatures partagent le renderer; les miniatures utilisent un cache LRU borné à 24 Mo, adapté aux présentations jusqu'à 500 diapositives.

## Démarrage rapide

Prérequis : le SDK **.NET 10** et un IDE compatible (Visual Studio 2026, Rider récent ou VS Code). L'interface WinForms ne fonctionnera que sous **Windows**. Le `Core` et ses tests tournent partout.

```powershell
git clone https://github.com/Rin-svg/MM_PP.git
cd MM_PP
dotnet build src/SlideStudio.Core          # compile en mode strict (avertissements = erreurs)
dotnet test  tests/SlideStudio.Core.Tests  # lance les 217 tests
```

Pour compiler toute la solution et lancer les quatre suites de tests, depuis Windows :

```powershell
dotnet build SlideStudio.sln
dotnet test tests/SlideStudio.Core.Tests
dotnet test tests/SlideStudio.Presenters.Tests
dotnet test tests/SlideStudio.Infrastructure.Tests
dotnet test tests/SlideStudio.UI.Tests
```

Les tests Infrastructure restent hors solution et sont lancés explicitement. Les tests UI ciblent Windows (`net10.0-windows`). La CI Windows exécute aussi les quatre suites explicitement après une compilation Release.

Avant votre premier commit : configurez votre identité git (voir [CONTRIBUTING.md](CONTRIBUTING.md), section 1), sinon vos commits ne seront pas associés à votre profil GitHub.

## Architecture

Les dépendances vont dans un seul sens : **UI → Presenters → Core ← Infrastructure**. Le `Core` ne dépend de rien ; seul le point d'entrée de l'UI (`Program.cs`) connaît toutes les couches pour les assembler.

| Projet | Cible | Rôle | Jalon | Responsable |
|---|---|---|---|---|
| `SlideStudio.Core` | net10.0 | Modèle (`Presentation`, `Slide`, éléments), validation, commandes, historique annuler/rétablir. Aucune dépendance. | **M1 ✔** | Tout le groupe : toute modification passe par une PR relue par **2 personnes** |
| `SlideStudio.Infrastructure` (`SlideStudio/SlideStudio.Infrastructure`) | net10.0 | Archive `.slds`, sérialisation JSON, écriture atomique avec copie de secours, lecture des présentations. | **M2 ✔** | Membre 1 |
| `SlideStudio.Presenters` (`src/SlideStudio.Presenters`) | net10.0 | Logique de chaque écran (patron MVP), testable sans fenêtre. | **M3 ✔** | Membre 2 |
| `SlideStudio.UI` (`SlideStudio/SlideStudio.UI`) | net10.0-windows | Interface WinForms; fenêtre principale connectée aux opérations M3, panneau de propriétés, rendu partagé et canevas interactif. | **M4 ✔, M5 ✔** | Membres 3 et 4 |
| Diaporama, export, design, qualité | UI + documentation | Diaporama, exports PNG/PDF, thème, accessibilité, scénarios de validation et CI. | **M6 ✔**, M7 (validation manuelle finale à faire) | Membre 5 |

## L'équipe et la répartition des tâches

> **À faire en premier :** chaque personne écrit son pseudo GitHub dans la colonne « Responsable » (dans une petite PR `docs/equipe`). Les rôles ci-dessous sont une proposition : ajustez-les selon les envies et le niveau de chacun, mais gardez **un seul responsable par zone du code**, c'est ce qui évite les conflits.

| # | Rôle | Responsable (pseudo GitHub) | Zone du code | Jalon |
|---|---|---|---|---|
| 1 | Persistance et sécurité des fichiers | *à compléter* | `SlideStudio/SlideStudio.Infrastructure` | M2 |
| 2 | Logique applicative (Presenters) | *à compléter* | `src/SlideStudio.Presenters` | M3 |
| 3 | Fenêtre principale et panneaux | Atangana-Monique | `SlideStudio/SlideStudio.UI` (hors `Canvas/`) | M4 |
| 4 | Zone de dessin et édition | *à compléter* | `SlideStudio/SlideStudio.UI/Canvas` | M5 |
| 5 | Diaporama, export, design et qualité | *à compléter* | `SlideStudio/SlideStudio.UI/Slideshow`, `docs/`, CI | M6, M7 |

Chaque tâche ci-dessous devient une **Issue GitHub** (une par ligne de liste), assignée à son responsable et suivie dans un tableau « À faire / En cours / En revue / Terminé ».

### Membre 1 — Persistance et sécurité des fichiers (jalon M2)
- Ajouter au `Core` `MediaStore` (images embarquées) et `DocumentPackage` (présentation + images).
- Définir le format de fichier `.slds` (archive zip : `presentation.json` et dossier `media/`).
- Lire et écrire un fichier `.slds` ; écriture « atomique » (jamais de fichier à moitié écrit) ; messages d'erreur clairs (fichier verrouillé, disque plein…).
- Vérifier les images **avant** de les décoder (taille, dimensions) ; copie de secours automatique.
- Se protéger des fichiers piégés (zip malveillant, JSON trop profond, image géante) et le **prouver par des tests**.
- *Livrable :* une implémentation de `IDocumentStorage` + tests (aller-retour, fichiers hostiles). *Fournit à :* membre 2 (ouvrir/enregistrer), membre 4 (images).

### Membre 2 — Logique applicative, les Presenters (jalon M3)
- Définir les interfaces des vues et des services (`IMainView`, `IDialogService`, `IDocumentStorage`…) : c'est la **première tâche de l'équipe**, voir « Contrats communs » plus bas.
- `MainPresenter` : nouveau, ouvrir, enregistrer, enregistrer sous, fermeture avec confirmation s'il y a des modifications non enregistrées, annuler/rétablir, état des boutons (actifs/grisés), ajout, déplacement et duplication de diapositives.
- `SelectionPresenter` : sélection, copier/couper/coller, dupliquer, supprimer, ordre de superposition et mise en forme du texte et des formes.
- Protéger contre les doubles clics et les actions pendant une opération de fichier.
- Tester avec de « fausses vues » (aucune fenêtre nécessaire) : 12 tests M3.
- *Livrable :* Presenters + tests. *Fournit à :* membres 3 et 4.

### Membre 3 — Fenêtre principale et panneaux (jalon M4)
- Compléter le projet WinForms existant (`SlideStudio/SlideStudio.UI`, `net10.0-windows`) et `Program.cs` : prise en charge DPI PerMonitorV2, filet d'erreurs non gérées et assemblage des couches. La fenêtre est reliée au `MainPresenter` pour les opérations de document et de diapositives.
- Fenêtre principale : menus, barre d'outils, raccourcis (Ctrl+N/O/S/Z/Y…), barre d'état, astérisque « modifié » dans le titre.
- Panneau de diapositives avec glisser-déposer, menu contextuel et miniatures rendues par le `SlideRenderer` de M5; cache LRU borné validé avec 500 diapositives.
- Panneau de propriétés pour le titre, le fond, et les éléments sélectionnés (police, taille, alignement, gras, italique, couleurs et épaisseur du contour) avec boîtes de dialogue WinForms; la mise en forme s'applique aux sélections homogènes de texte ou de formes, et l'état mixte du gras/italique est indiqué; les modifications suivent l'historique annuler/rétablir.
- *Livrable :* fenêtre complète branchée aux Presenters. *Dépend de :* interfaces du membre 2, `SlideRenderer` du membre 4 (miniatures).

### Membre 4 — Zone de dessin et édition (jalon M5)
- `SlideRenderer` : dessine une diapositive (texte, formes, images) à n'importe quelle échelle. **Implémenté** et partagé par le canevas, les miniatures, le diaporama et l'export PNG.
- `SlideCanvas` : affichage, zoom et déplacement de la vue, sélection multiple, rotation à la souris, poignées de redimensionnement et déplacement groupé avec une seule étape d'annulation par glisser. Ctrl+A, flèches, Maj+flèches, Suppr et Échap complètent la navigation clavier.
- Édition du texte directement sur la diapositive, insertion d'images et outils de création des formes : implémentés.
- Affichage fluide (double buffering), sans scintillement.
- *Livrable :* contrôle `SlideCanvas`. C'est la partie **la plus longue** : les autres membres peuvent l'aider une fois leur zone terminée.

### Membre 5 — Diaporama, design et qualité (jalons M6 et M7, et transversal)
- Mode diaporama plein écran (flèches, Échap, écran noir), branché à la présentation courante via F5; le lancement depuis des fichiers image reste également disponible.
- Export des diapositives en images PNG : **implémenté**; export PDF : **implémenté**.
- Design et accessibilité : contraste ≥ 4,5:1 vérifié automatiquement pour les combinaisons de texte et de surface de l'interface; commandes nommées, navigation clavier et annonces du lecteur d'écran implémentées. Le contraste des contenus personnalisés des diapositives dépend des couleurs choisies par l'utilisateur.
- Qualité : CI de compilation et tests configurée pour chaque PR; suites Core, Presenters, Infrastructure et UI réussies localement. Scénarios de risques, navigation clavier/lecteur d'écran et test DPI multi-écran restent à vérifier manuellement; répéter la démonstration finale avec le parcours documenté.
- *Dépend de :* `SlideRenderer` du membre 4.

### Pistes produit à planifier après les jalons actuels
Ces idées sont inspirées des références UI/UX partagées. Elles ne font pas partie des livrables M4–M7 et seront à prioriser et spécifier séparément avant implémentation.
- Générateur assisté par IA pour proposer une présentation ou du contenu à partir d'un sujet ou d'un prompt; périmètre, fournisseur, confidentialité des données et coûts à définir avant de choisir une intégration.
- Tableau de bord d'accueil pour retrouver les présentations récentes, en créer une et accéder aux modèles ou actions principales.

## Ordre de travail

1. **Étape 0 — Mise en place (tous).** Cloner, configurer son identité git, compiler, lancer les tests. Le propriétaire du dépôt ajoute les collaborateurs et protège `main` (voir CONTRIBUTING.md, section 9).
2. **Étape 1 — Contrats communs (petites PR, relues par tous).** Avant de coder en parallèle, on se met d'accord sur les « prises » entre les parties :

   | Contrat | Où | Écrit par | Utilisé par |
   |---|---|---|---|
   | `MediaStore`, `DocumentPackage` | Core | Membre 1 | 2, 3, 4 |
   | `IDocumentStorage` (ouvrir / enregistrer) | Core | Membre 2 définit, membre 1 implémente | 2 |
   | `IDialogService`, interfaces de vues (`IMainView`…) | Presenters | Membre 2 | 3, 4 |
   | `SlideRenderer` (dessiner une diapositive à une échelle) | UI | Membre 4 | 3 (miniatures), 5 (diaporama, export) |

3. **M1, M2 et M3 sont intégrés dans `main`.** Le stockage embarque les médias, et `MainPresenter` utilise le contrat de paquet pour ouvrir et enregistrer.
4. **M4, M5 et M6 sont intégrés dans `main`.** Le renderer partagé sert le canevas, les miniatures, le diaporama et les exports PNG/PDF; le cache des miniatures est validé avec 500 diapositives.
5. **Finitions M7.** Exécuter les vérifications manuelles du lecteur d'écran et du clavier, tester le DPI sur plusieurs écrans, dérouler les scénarios de risque et répéter la démonstration finale.

## Travailler avec git (résumé)

On applique le principe le plus simple : **`main` ne contient que du code qui compile et que les tests valident ; tout le travail se fait sur des branches courtes, fusionnées par Pull Request.**

1. `git switch main` puis `git pull` : on part du code à jour.
2. `git switch -c feat/persistance-lecture-slds` : **une branche par tâche** (nommage : `type/zone-sujet`).
3. On travaille, on commit souvent : `git commit -m "feat(infra): lecture d'un fichier .slds"`.
4. `dotnet build` (0 avertissement) puis `dotnet test` : **avant** de pousser.
5. `git push -u origin feat/persistance-lecture-slds`, puis on ouvre une **Pull Request** sur GitHub.
6. Un autre membre **relit** et approuve (jamais le même que l'auteur).
7. L'auteur fusionne avec **« Squash and merge »** et supprime la branche.
8. Tout le monde fait `git switch main` puis `git pull`.

Jamais de push direct sur `main`, jamais de `git push --force` sur une branche partagée. Le guide complet (commandes pas à pas, conflits, problèmes fréquents, règles de relecture) est dans **[CONTRIBUTING.md](CONTRIBUTING.md)**.

## Où lire le code en premier
1. `src/SlideStudio.Core/Limits.cs` : toutes les limites (taille de texte, nombre de diapositives…) et pourquoi elles existent.
2. `src/SlideStudio.Core/DocumentRules.cs` : la validation en liste blanche, c'est la barrière de sécurité du modèle.
3. `src/SlideStudio.Core/Editing/UndoHistory.cs` : l'historique annuler/rétablir et le suivi des modifications non enregistrées.
4. `tests/` : chaque règle est documentée par un test ; les noms de tests se lisent comme des phrases.

## Conventions de code
- Commentaires en français qui expliquent le **pourquoi**, pas le quoi. Balises : `POURQUOI`, `SÉCURITÉ`, `ROBUSTESSE`, `UTILISATEUR`, `LIMITE`, `ATTENTION`.
- Toute modification du document passe par une **commande** (`EditCommands`, `UndoHistory.Execute`) pour rester annulable.
- Une valeur refusée par la validation ne modifie jamais le document.
- Toute entrée venant de l'extérieur (fichier, saisie, presse-papiers) est validée en **liste blanche**.
- Pas de `// TODO` dans le code fusionné : une tâche à faire est une Issue.
- Les avertissements du compilateur sont des erreurs : on corrige, on ne désactive pas une règle sans en parler au groupe.

## Éléments d'une diapositive

Une diapositive peut contenir différents types d'éléments positionnés et mis en forme sur le canevas :

- **Texte :** zones de texte avec alignement et mise en forme (dont le texte souligné).
- **Formes :** formes géométriques configurables (dimensions, position, ordre d'affichage et propriétés).
- **Images :** médias intégrés au document et gérés via le magasin de médias du projet (`MediaStore`).
## Dépannage courant

* **Erreur de compilation liée aux avertissements :** Le projet traite les avertissements comme des erreurs (`TreatWarningsAsErrors`). Corrigez tout avertissement C# avant de commiter.
* **Impossible de lancer `SlideStudio.UI` :** Ce projet cible `net10.0-windows` et nécessite Windows ainsi que le SDK .NET 10 installé.
* **Échec des tests UI sous Linux/macOS :** Exécutez uniquement `dotnet test tests/SlideStudio.Core.Tests` sur les systèmes non-Windows.
## Raccourcis clavier principaux

| Raccourci | Contexte | Action |
| :--- | :--- | :--- |
| `Ctrl + N` / `Ctrl + O` / `Ctrl + S` | Fenêtre principale | Créer, ouvrir ou enregistrer une présentation |
| `Ctrl + Z` / `Ctrl + Y` | Édition | Annuler ou rétablir la dernière modification |
| `Ctrl + A` | Canevas | Sélectionner tous les éléments de la diapositive |
| `Suppr` / `Échap` | Canevas | Supprimer la sélection ou tout désélectionner |
| `F5` | Fenêtre principale | Démarrer le diaporama en plein écran |
| `Flèches` / `Espace` / `Échap` | Diaporama | Naviguer entre les diapositives ou quitter |
## Format de fichier `.slds`

Une présentation enregistrée avec SlideStudio utilise l'extension `.slds` (archive ZIP standard) structurée ainsi :
* `presentation.json` : contient la hiérarchie des diapositives, les propriétés de mise en page, les formes et les zones de texte.
* `media/` : stocke les ressources images intégrées après vérification de leur format, de leur poids et de leurs dimensions par `MediaStore`.

