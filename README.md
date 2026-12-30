# EmotionsTS3 0.8.0 (prototype)

Émotions, souvenirs et autonomie pour Les Sims 3, patch 1.67. Script mod pur : aucune méthode du jeu n'est remplacée.

**Interface et sauvegarde pas encore vérifiées en jeu.** Utilise une nouvelle partie ou une copie de ta sauvegarde.

## Installer
Copie `EmotionsTS3.package` dans `Documents/Electronic Arts/Les Sims 3/Mods/Packages`.

## Vérifier
1. Clique sur un Sim > « Émotions... » > « Émotion et souvenirs ».
2. Fais insulter un Sim par un autre : un souvenir « Dispute » doit apparaître chez la victime.
3. Sauvegarde, relance : le souvenir doit être toujours là.

## Journal
En cas d'erreur, le mod écrit un fichier `ScriptError_*.xml` dans `Documents/Electronic Arts/Les Sims 3`. Seules les vraies erreurs sont notées, en anglais, une fois chacune par session (cinq fichiers au plus). Seule exception : `kMapReport`, éteint par défaut, y écrit aussi son rapport. Un plantage du jeu lui-même produit un fichier `xcpt*.txt` au même endroit.

## Désinstaller
Clique sur un Sim > « Émotions... » > « Préparer la désinstallation », sauvegarde, quitte, puis retire le package.

## Drame
- Transmission des émotions fortes dans une pièce (`kContagion`).
- Choix à chaud au niveau 3 pour la colère, la tristesse, la tension et la gêne (`kChoices`, `kChoiceCooldownHours`).
- Refoulement : encaisser remplit une jauge ; au-delà de 80 %, le Sim peut craquer. Sport, méditation, peinture, écriture et discussions avec un ami la font baisser.
- Excuses, lieux marquants et anniversaires des souvenirs (`kDaysPerYear`).

## Société
- Rumeurs (`kRumors`) : les témoins racontent, surtout en échangeant des potins ; l'histoire s'use ou empire.
- Ambiance du foyer (`kHomeMood`), de glaciale à rayonnante.
- Émotions cachées (`kHiddenEmotions`) : au survol d'un Sim, « Marc semble en colère » (`kHoverHints`) ; plus la relation est bonne, plus c'est vrai.
- Ville vivante (`kTownSimsPerTick`) : le reste de la ville est recalculé à tour de rôle.

## Entre adultes
Réservé aux jeunes adultes et plus, dans les deux sens et sans lien de sang. Enfants et ados gardent les émotions d'avant.
- Cinq émotions : Désir, Amour, Jalousie, Manque, Comblé.
- Attirance (`kAttraction`) : deux choses qui plaisent et une qui refroidit, propres à chaque Sim, visibles dans son journal.
- Désir accumulé (`kLibido`) : il monte avec les jours, et la nuit peut être torride, agréable ou décevante.
- Jalousie (`kJealousy`) : un doute, puis une question, puis une crise, fondée ou non.

## Vie intérieure
- Œuvres teintées (`kAuras`) : une toile faite au niveau 2 ou plus prend un titre, change de valeur et transmet son émotion.
- Portraits et toiles qui rappellent quelqu'un (`kKeepsakes`) : les vendre libère ou se regrette.
- Travail et école (`kWork`), envies du moment (`kWishes`, `kWishReward`), rêves (`kDreamChance`).
- Changement de trait proposé après des événements répétés (`kEvolution`), rancunes de famille (`kGrudges`).
- Réactions des autres Sims selon leur caractère (`kNpcReactions`).
- Frise de vie, interactions propres à chaque émotion (`kMoves`), thérapie à l'hôpital (`kTherapy`, `kTherapyCost`).
- Démarches (`kWalkStyles`), et morts émotionnelles coupées par défaut (`kEmotionalDeaths`).

## Actions et émotions
- Actions réservées à une émotion (`kEmotionActions`) : clique sur ton propre Sim > « Émotions... ». Chaque émotion a la sienne, comme hurler un bon coup, pleurer, faire le pitre ou respirer profondément. L'action est grisée si l'émotion est trop faible ou si elle a servi il y a moins de 12 heures. Un Sim qui n'a personne vers qui aller peut aussi la faire de lui-même.
- Activités qui agissent sur l'émotion (`kActionEffects`) : sport, méditation, nage, danse, bain, lecture, peinture, musique, jardinage, pêche, jeux, télé, étoiles, ménage, réparation, progrès, discours, recueillement, et les câlins, compliments ou blagues reçus. Une activité apaise d'abord ce qu'elle sait apaiser ; sinon, elle donne sa propre émotion. Il faut une vraie séance, et l'effet revient au plus toutes les 6 heures.
- Règles et dosages : `src/ActionCore.cs`.

## Interface
Plaque intégrée au panneau, sous le portrait, qui remonte avec le soleil et la lune, jauge d'humeur à la couleur de l'émotion, dont l'infobulle sépare l'émotion du bien-être et des besoins (`kMoodTooltip`), icônes propres à chaque émotion et niveau. Réglages : `kShowBanner`, `kLiftPortrait`, `kPlateWidth`, `kPlateHeight`, `kTintMoodBar`, `kBannerOffsetX`, `kBannerOffsetY`. Images : `tools/make_icons.py` et `tools/make_plates.py`.

## Régler
- `xml/EmotionsTS3.Main.xml` : inertie, bonus, fréquence des actions. Avec `kStacking` et `kSwitchMargin` à 1, on se rapproche des Sims 4.
- `tools/make_map.py` : classement des moodlets. Un moodlet d'un autre mod peut être ajouté par son identifiant `0x...`.
- `strings/fr.txt` et `strings/en.txt` : textes. L'anglais sert pour toutes les autres langues ; pour en ajouter une, voir `tools/make_package.py`.

## Pour les moddeurs
Un autre mod peut classer ses propres moodlets et ajouter des émotions, sans code et sans toucher à celui-ci : voir le guide des moddeurs ([français](docs/MODDEURS.md), [English](docs/MODDERS.en.md)). Pour aller plus loin, la documentation pour développeurs ([français](docs/DEVELOPPEURS.md), [English](docs/DEVELOPERS.en.md)). `kMapReport` affiche au chargement ce qui a été lu.

## Compiler
`./build.sh` (Mono et Python 3) produit `build/EmotionsTS3.package`. Au premier lancement, il télécharge dans `build/dll` les DLL du jeu depuis le dépôt public de [NRaas](https://github.com/Chain-Reaction/NRaas), où leurs membres privés ont été rendus publics, et vérifie leur empreinte. Pour utiliser les tiennes : `./build.sh <dossier>`. Celles extraites directement du jeu ne suffisent pas. Elles appartiennent à EA : ne les ajoute pas au dépôt.

GitHub compile aussi le package à chaque pull request et à chaque mise à jour de `main` : il se télécharge dans l'onglet Actions, en bas de la page de l'exécution « Package ».

Publier une version : changer le numéro dans `src/Log.cs`, `src/AssemblyInfo.cs` et ce fichier, écrire `notes/<version>.md` en anglais, puis fusionner dans `main`. GitHub lance les tests, crée le tag et la release, et y joint le package. Le texte d'une release se corrige dans `notes/`, pas sur GitHub, où il serait remplacé.

Tests des classements : `mcs -out:t2.exe tests/TableTests.cs src/EmotionTable.cs src/EmotionCore.cs && mono t2.exe`

Tests du calcul : `mcs -out:t.exe tests/Tests.cs src/EmotionCore.cs && mono t.exe`

Tests des actions : `mcs -out:t3.exe tests/ActionTests.cs src/ActionCore.cs src/EmotionCore.cs && mono t3.exe`

Textes français et anglais : `python3 tools/check_strings.py`

GitHub lance ces deux contrôles à chaque pull request.

Banc d'essai : `tests/banc` exécute le mod avec le vrai code de moodlets du jeu (`Pub.cs` prépare une copie locale des DLL).

## Limites
- Les cadeaux ordinaires ne portent pas de souvenir : le jeu ne signale pas qui les a offerts. Seuls les tableaux comptent.
- Les démarches marquées demandent l'extension qui les contient.
- Les souvenirs créés pendant un voyage peuvent être perdus au retour.
