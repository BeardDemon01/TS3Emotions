# EmotionsTS3 (prototype)

*[English version](README.md)*

Émotions, souvenirs et autonomie pour Les Sims 3, patch 1.67. Script mod pur : aucune méthode du jeu n'est remplacée.

**[Télécharger la dernière version](https://github.com/BeardDemon01/TS3Emotions/releases)**

**C'est un prototype :** toutes les fonctions n'ont pas encore été essayées en jeu. Utilise une nouvelle partie ou une copie de ta sauvegarde.

## Documentation

| Pour | Français | English |
|---|---|---|
| Jouer : actions et activités liées aux émotions | [ACTIONS.md](docs/ACTIONS.md) | [ACTIONS.en.md](docs/ACTIONS.en.md) |
| Classer les moodlets de ton mod, ajouter une émotion, sans code | [MODDEURS.md](docs/MODDEURS.md) | [MODDERS.en.md](docs/MODDERS.en.md) |
| Écrire un mod de script, modifier, compiler ou publier EmotionsTS3 | [DEVELOPPEURS.md](docs/DEVELOPPEURS.md) | [DEVELOPERS.en.md](docs/DEVELOPERS.en.md) |
| Nouveautés de chaque version | | [Releases](https://github.com/BeardDemon01/TS3Emotions/releases) |

## Installer
Télécharge `EmotionsTS3.package` depuis les [releases](https://github.com/BeardDemon01/TS3Emotions/releases) et copie-le dans `Documents/Electronic Arts/Les Sims 3/Mods/Packages`. Pour une mise à jour, remplace l'ancien fichier.

Ne reviens pas à la version 0.7.0 ou plus ancienne avec une sauvegarde qui contient une émotion ajoutée par un autre mod.

## Vérifier
1. Clique sur la plaque de l'émotion, sous le portrait : une fenêtre s'ouvre avec son état. Pour un adulte, choisis d'abord « État de... ».
2. Fais insulter un Sim par un autre : un souvenir « Dispute » doit apparaître dans le livre « Souvenirs » de ceux qui sont du foyer. Le livre est rangé du plus ancien au plus récent : regarde la dernière page.
3. Sauvegarde, relance : le souvenir doit être toujours là.

## Journal
En cas d'erreur, le mod écrit un fichier `ScriptError_*.xml` dans `Documents/Electronic Arts/Les Sims 3`. Seules les vraies erreurs sont notées, en anglais, une fois chacune par session (cinq fichiers au plus). Seule exception : `kMapReport`, éteint par défaut, y écrit aussi son rapport. Un plantage du jeu lui-même produit un fichier `xcpt*.txt` au même endroit.

## Désinstaller
Clique sur le bouton « ... » du jeu (celui de Sauvegarder et Options) > « EmotionsTS3 : préparer la désinstallation », sauvegarde, quitte, puis retire le package.

## Drame
- Transmission des émotions fortes dans une pièce (`kContagion`).
- Choix à chaud au niveau 3 pour la colère, la tristesse, la tension et la gêne (`kChoices`, `kChoiceCooldownHours`).
- Refoulement : encaisser remplit une jauge ; au-delà de 80 %, le Sim peut craquer. Sport, méditation, peinture, écriture et discussions avec un ami la font baisser.
- Livre « Souvenirs » du jeu : disputes, bagarres, trahisons, deuils, rancunes, premières nuits, œuvres, changements de caractère et émotions très fortes du foyer y entrent avec un texte et l'émotion ressentie, sans image pour ne pas alourdir la sauvegarde. Les souvenirs que le jeu crée reçoivent aussi l'émotion du moment. Au plus 40 souvenirs du mod par Sim ; ensuite, le moins grave s'efface le premier, une dispute avant une bagarre (`kMemoryBook`, `kMaxBookMemories`, `kStrongMemoryDays`).
- Excuses, lieux marquants et anniversaires des souvenirs (`kDaysPerYear`).
- À la manière des Sims 2 : un souvenir revient de lui-même, le Sim en parle à quelqu'un ou y repense seul (`kMemoryRecall`). Grandir, obtenir un diplôme, être promu ou renvoyé laisse un souvenir. Parents, enfants, frères et sœurs retiennent les mariages, naissances, diplômes et pertes d'emploi de la famille (`kFamilyNews`). L'ensemble des bons et des mauvais souvenirs donne un léger fond d'humeur (`kMemoryMood`). Un Sim non joué garde au plus 8 souvenirs (`kMaxTownMemories`).

## Société
- Rumeurs (`kRumors`) : les témoins racontent, surtout en échangeant des potins ; l'histoire s'use ou empire.
- Ambiance du foyer (`kHomeMood`), de glaciale à rayonnante.
- Émotions cachées (`kHiddenEmotions`) : au survol d'un Sim, « Marc semble en colère » (`kHoverHints`) ; plus la relation est bonne, plus c'est vrai.
- Ville vivante (`kTownSimsPerTick`) : le reste de la ville est recalculé à tour de rôle.

## Entre adultes
Réservé aux jeunes adultes et plus, dans les deux sens et sans lien de sang. Enfants et ados gardent les émotions d'avant.
- Cinq émotions : Désir, Amour, Jalousie, Manque, Comblé.
- Turn on et turn off (`kAttraction`) : jusqu'à quatre choses qui plaisent et deux qui refroidissent, parmi 38 critères. Couleur des cheveux et des yeux, silhouette, barbe, lunettes, bijoux, tenue, caractère, talents, réussite... Tirées au sort pour chaque Sim (trois ou quatre attirances, une ou deux répulsions), ou choisies par toi ; une case peut rester vide. Chaque goût satisfait compte un peu moins que le précédent. Un Sim ne reçoit jamais au hasard un physique qui le refroidit.
- Orientation : hommes, femmes, les deux, personne, ou laisser le jeu décider ; et désir et amour, asexualité ou aromantisme. Elle passe avant les goûts, et ton choix l'emporte toujours. Une avance hors de l'orientation d'un Sim ne provoque aucune réaction hostile du mod.
- Où choisir : dans le CAS, quatrième onglet du panneau Personnalité, l'aimant (`kCasButton`, `kCasButtonOffsetX`, `kCasButtonOffsetY`) : clique sur une case en haut, puis sur une icône dans l'une des sept catégories (cheveux, yeux, corps, style, caractère, talents, mode de vie). Aussi par le bouton « ... » du CAS ; en jeu, plaque de l'émotion > « Attirances et orientation ».
- Conversations « Attirances... » (`kTasteTalks`) : demander ce qui attire, avouer un faible, avouer son attirance, parler de son orientation.
- Désir accumulé (`kLibido`) : il monte avec les jours, et la nuit peut être torride, agréable ou décevante.
- Jalousie (`kJealousy`) : un doute, puis une question, puis une crise, fondée ou non.

## Vie intérieure
- Œuvres teintées (`kAuras`) : une toile faite au niveau 2 ou plus prend un titre, change de valeur et transmet son émotion.
- Portraits et toiles qui rappellent quelqu'un (`kKeepsakes`) : les vendre libère ou se regrette.
- Travail et école (`kWork`), envies du moment (`kWishes`, `kWishReward`), rêves (`kDreamChance`).
- Changement de trait proposé après des événements répétés (`kEvolution`), rancunes de famille (`kGrudges`).
- Réactions des autres Sims selon leur caractère (`kNpcReactions`).
- Frise de vie, interactions propres à chaque émotion (`kMoves`) et à chaque souvenir (`kMemoryTalks`), thérapie à l'hôpital (`kTherapy`, `kTherapyCost`).
- Démarches (`kWalkStyles`), et morts émotionnelles coupées par défaut (`kEmotionalDeaths`).

## Actions et émotions
- Actions réservées à une émotion (`kEmotionActions`) : clique sur ton propre Sim. Le menu porte le nom de l'émotion du moment, par exemple « Tristesse... », et n'apparaît que si une action est possible. Chaque émotion a la sienne, comme hurler un bon coup, pleurer, faire le pitre ou respirer profondément.
- Activités qui agissent sur l'émotion (`kActionEffects`) : sport, musique, bain, pêche, câlins, compliments... Une activité apaise d'abord ce qu'elle sait apaiser ; sinon, elle donne sa propre émotion.

Liste complète : [ACTIONS.md](docs/ACTIONS.md).

## Menus
- Sur un Sim : seulement le menu de l'émotion du moment (« Tristesse... », « Colère... »). Rien à faire de cette émotion, pas de menu.
- Sur un autre Sim : « Souvenirs... », seulement si les deux ont un souvenir dont parler ; « Attirances... », seulement entre adultes qui ont quelque chose à s'en dire.
- État du Sim : un clic sur la plaque de l'émotion, sous le portrait, ouvre une fenêtre avec l'émotion, sa cause, les rumeurs et la frise de vie. Pour un adulte, elle propose aussi ses attirances et son orientation.
- Souvenirs : dans le livre « Souvenirs » du jeu.
- Bouton « ... » du jeu : couper ou remettre les souvenirs du mod dans le livre, préparer la désinstallation, ou réactiver le mod.

## Interface
Plaque intégrée au panneau, sous le portrait, qui remonte avec le soleil et la lune, jauge d'humeur à la couleur de l'émotion, dont l'infobulle sépare l'émotion du bien-être et des besoins (`kMoodTooltip`), icônes propres à chaque émotion et niveau. Réglages : `kShowBanner`, `kLiftPortrait`, `kPlateWidth`, `kPlateHeight`, `kTintMoodBar`, `kBannerOffsetX`, `kBannerOffsetY`.

## Régler
Avec S3PE, ouvre la ressource `EmotionsTS3.Main` dans `EmotionsTS3.package`. Chaque réglage `k...` cité ici s'y trouve, souvent avec une explication. Avec `kStacking` et `kSwitchMargin` à 1, on se rapproche des Sims 4.

Pour changer les textes, le classement des moodlets ou les images, voir la [documentation pour développeurs](docs/DEVELOPPEURS.md#compiler-tester-et-publier).

## Pour les moddeurs
Un autre mod peut classer ses propres moodlets et ajouter des émotions, sans code et sans toucher à celui-ci : voir [MODDEURS.md](docs/MODDEURS.md).

## Limites
- Les cadeaux ordinaires ne portent pas de souvenir : le jeu ne signale pas qui les a offerts. Seuls les tableaux comptent.
- Les choix d'attirances restent dans la sauvegarde : un Sim exporté vers une autre partie les perd.
- Les démarches marquées demandent l'extension qui les contient.
- Les souvenirs créés pendant un voyage peuvent être perdus au retour.
