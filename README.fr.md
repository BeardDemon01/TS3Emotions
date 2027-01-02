# EmotionsTS3 (bêta)

*[English version](README.md)*

Émotions, souvenirs et autonomie pour Les Sims 3, patch 1.67. Script mod pur : aucune méthode du jeu n'est remplacée.

**[Télécharger la dernière version](https://github.com/BeardDemon01/TS3Emotions/releases)**

**C'est une bêta, pas une version stable :** toutes les fonctions n'ont pas encore été essayées en jeu. Utilise une nouvelle partie ou une copie de ta sauvegarde.

## Ce que le mod ajoute
- **[26 émotions](#émotions)** à trois niveaux, qui changent l'apprentissage et le comportement des Sims, et se transmettent dans une pièce.
- **[Des souvenirs](#souvenirs)** dans le livre du jeu, qui reviennent d'eux-mêmes comme dans Les Sims 2, et dont les Sims peuvent parler.
- **[Attirances, répulsions et orientation](#attirances-répulsions-et-orientation)** pour les adultes, à choisir par icônes dans le CAS.
- **[Désir et jalousie](#désir-et-jalousie)** entre adultes.
- **[Rumeurs, ambiance du foyer et émotions cachées](#société)**.
- **[Rêves, envies, œuvres, travail, thérapie et traits qui changent](#vie-intérieure)**.
- **[Des actions pour chaque émotion](#actions-et-émotions)**, et des activités du quotidien qui agissent sur elles.
- **[Des menus](#menus)**, et une [plaque de l'émotion](#interface) sous le portrait.
- **[Avec BetterCAS](#attirances-répulsions-et-orientation)** : la feuille du Sim et les boutons d'attirance du CAS de ce mod suivent l'orientation de celui-ci, tout seul.
- **[Les émotions, souvenirs, animations et moodlets d'autres mods](#pour-les-moddeurs)**, sans code.

En français, en anglais et en espagnol ; les autres langues affichent l'anglais.

## Documentation

| Pour | Français | English |
|---|---|---|
| Jouer : actions et activités liées aux émotions | [ACTIONS.md](docs/ACTIONS.md) | [ACTIONS.en.md](docs/ACTIONS.en.md) |
| Animations des Sims 4 pour tes Sims (outil facultatif) | [ANIMATIONS.md](docs/ANIMATIONS.md) | [ANIMATIONS.en.md](docs/ANIMATIONS.en.md) |
| Classer les moodlets de ton mod, ajouter une émotion, un souvenir, une animation, une attirance ou des réglages, sans code | [MODDEURS.md](docs/MODDEURS.md) | [MODDERS.en.md](docs/MODDERS.en.md) |
| Écrire un mod de script, modifier, compiler ou publier EmotionsTS3 | [DEVELOPPEURS.md](docs/DEVELOPPEURS.md) | [DEVELOPERS.en.md](docs/DEVELOPERS.en.md) |
| Nouveautés de chaque version | | [Releases](https://github.com/BeardDemon01/TS3Emotions/releases) |

## Installer
Télécharge `EmotionsTS3.package` depuis les [releases](https://github.com/BeardDemon01/TS3Emotions/releases) et copie-le dans `Documents/Electronic Arts/Les Sims 3/Mods/Packages`. Pour une mise à jour, remplace l'ancien fichier.

Ne reviens pas à la version 0.11.0 ou plus ancienne avec une sauvegarde faite avec la 0.12.0 ou plus récente. Revenir à la 0.12.1 avec une sauvegarde faite avec la 0.13 n'a pas été testé : garde une copie. Ne reviens pas à la 0.14.5 ou plus ancienne avec une sauvegarde qui contient un souvenir ajouté par un autre mod, ni à la 0.7.0 ou plus ancienne avec une sauvegarde qui contient une émotion ajoutée par un autre mod. Les émotions Fier, Nostalgique, Curieux, Soulagé, Coupable et Seul sont inconnues des versions 0.16.1 et plus anciennes : ne rouvre pas avec elles une sauvegarde qui en contient.

## Vérifier
1. Clique sur la plaque de l'émotion, sous le portrait : une fenêtre s'ouvre avec son état. Pour un adulte, choisis d'abord « État de... ».
2. Fais insulter un Sim par un autre : un souvenir « Dispute » doit apparaître dans le livre « Souvenirs » de ceux qui sont du foyer. Le livre est rangé du plus ancien au plus récent : regarde la dernière page.
3. Sauvegarde, relance : le souvenir doit être toujours là.

## Journal
En cas d'erreur, le mod écrit un fichier `ScriptError_*.xml` dans `Documents/Electronic Arts/Les Sims 3`. Seules les vraies erreurs sont notées, en anglais, une fois chacune par session (cinq fichiers au plus). Seule exception : `kMapReport`, éteint par défaut, y écrit aussi son rapport. Un plantage du jeu lui-même produit un fichier `xcpt*.txt` au même endroit.

## Désinstaller
Clique sur le bouton « ... » du jeu (celui de Sauvegarder et Options) > « EmotionsTS3... » > « Préparer la désinstallation d'EmotionsTS3 », valide, confirme, sauvegarde, quitte, puis retire le package.

## Émotions
- Vingt et une émotions pour tous : Joyeux, Confiant, Énergique, Séducteur, Concentré, Inspiré, Enjoué, En colère, Ennuyé, Étourdi, Gêné, Triste, Effrayé, Tendu, Mal à l'aise, Fier, Nostalgique, Curieux, Soulagé, Coupable, Seul. Cinq de plus pour les adultes : Troublé, Amoureux, Jaloux, En manque, Comblé.
- Trois niveaux chacune, comme En colère, Très en colère et Furieux. L'émotion vient des moodlets du Sim, de ses souvenirs et de ce qui l'entoure, et retombe peu à peu (`kHalfLifeHours`). Une seconde émotion peut se mêler à la première.
- Chaque émotion fait monter ou baisser certaines compétences tant qu'elle dure (`kSkillBonusPerLevel`), et donne aux Sims inoccupés des idées qui lui ressemblent (`kNudgeChancePerLevel`, `kNudgeActiveHousehold`).
- La joie se mérite (`kComfortCap`) : le confort seul, comme un beau décor, un repas ou un bon lit, laisse un Sim serein. Il renforce seulement une vraie joie.
- Un gros chagrin dure : tant que la cause est là, se calmer ne fait perdre qu'un niveau.
- Le deuil passe par des étapes (`kGriefStages`, `kGriefLength`) : déni, colère, tristesse, puis paix. Environ six jours et demi pour un proche, plus ou moins selon les traits et l'âge. Être entouré aide à avancer. Détails : [ACTIONS.md](docs/ACTIONS.md#deuil).
- Chaque Sim réagit à sa façon : les traits changent la force d'une émotion et le temps qu'elle s'attarde. Une tête brûlée reste fâchée plus longtemps, un insouciant se détend plus vite. L'humeur des enfants et des ados change plus vite que celle des aînés.
- Les émotions négatives coûtent (`kHardship`, et un réglage en jeu) : dès le niveau 2, la colère donne faim, la tristesse fatigue et les bons moments durent moins longtemps. L'ennui freine l'apprentissage dès le niveau 1. Ces effets s'arrêtent quand le besoin passe un peu sous la moitié.
- Transmission des émotions fortes dans une pièce (`kContagion`).
- Choix à chaud au niveau 3 pour la colère, la tristesse, la tension et la gêne (`kChoices`, `kChoiceCooldownHours`).
- Refoulement : encaisser remplit une jauge ; au-delà de 80 %, le Sim peut craquer. Sport, méditation, peinture, écriture et discussions avec un ami la font baisser.

## Souvenirs
**Dans le livre « Souvenirs » du jeu** (`kMemoryBook`)
- Ce que vit le foyer y entre, avec un texte et l'émotion ressentie : disputes, bagarres, coups d'éclat, trahisons, deuils, rancunes de famille, premiers baisers, premières nuits, mariages, naissances, diplômes, promotions, pertes d'emploi, œuvres, changements de caractère et émotions très fortes (`kStrongMemoryDays`).
- Pas d'image, pour ne pas alourdir la sauvegarde. Quand le jeu crée son propre souvenir du moment, le mod y ajoute seulement l'émotion.
- Au plus 40 souvenirs du mod par Sim (`kMaxBookMemories`). Ensuite, le moins grave s'efface le premier : une dispute avant une bagarre.

**À la manière des Sims 2**
- Un souvenir revient de lui-même : le Sim en parle à quelqu'un de la pièce, ou y repense seul (`kMemoryRecall`).
- Parents, enfants, frères et sœurs retiennent les mariages, naissances, diplômes et pertes d'emploi de la famille (`kFamilyNews`).
- L'ensemble des bons et des mauvais souvenirs donne un léger fond d'humeur (`kMemoryMood`).
- Les lieux et les personnes ravivent les souvenirs, et les plus forts ont leur anniversaire (`kDaysPerYear`).
- Le reste de la ville se souvient aussi : au plus 8 souvenirs pour un Sim jamais joué (`kMaxTownMemories`).

**Interactions liées aux souvenirs** (`kMemoryTalks`)
- Clique sur un autre Sim > « Souvenirs... » : s'excuser d'une bagarre, reprocher une trahison, se confier sur un deuil, évoquer un mariage, féliciter pour un diplôme... Au plus trois choix, le plus grave d'abord.
- Une dispute, une bagarre ou une trahison peut se raconter à un autre Sim. Il prend parti, et peut répandre l'histoire.

Chaque souvenir et ses interactions : [ACTIONS.md](docs/ACTIONS.md#interactions-liées-aux-souvenirs).

## Société
- Rumeurs (`kRumors`) : les témoins racontent, surtout en échangeant des potins ; l'histoire s'use ou empire.
- Ambiance du foyer (`kHomeMood`), de glaciale à rayonnante.
- Émotions cachées (`kHiddenEmotions`) : au survol d'un Sim, « Marc semble en colère » (`kHoverHints`) ; plus la relation est bonne, plus c'est vrai.
- Météo (`kWeather`, demande l'extension Saisons) : une pluie qui dure plus de six heures (`kLongRainHours`) pèse un peu sur les Sims, la première neige de l'année les réjouit pendant une journée, et une nuit d'été dégagée fait du bien à ceux qui sont dehors. Les traits comptent : qui aime le froid savoure la neige, et la pluie ne dérange pas un jardinier.
- Ville vivante (`kTownSimsPerTick`) : le reste de la ville est recalculé à tour de rôle.
- Rivalités (`kFeuds`) : deux Sims qui se disputent sans cesse deviennent rivaux. Ils s'évitent, et il faut un [vrai geste](docs/ACTIONS.md#rivalités-et-trêves) pour faire la paix.

## Attirances, répulsions et orientation
Réservé aux jeunes adultes et plus, jamais entre Sims du même sang.

**Attirances et répulsions** (`kAttraction`) : jusqu'à quatre choses qui plaisent et deux qui refroidissent, parmi 38 critères en cinq catégories. D'autres mods peuvent en ajouter.

**Ados** : ils ont aussi une orientation et des attirances, limitées au caractère et aux talents (rien de physique). Sans choix de ta part, ils découvrent ce qui leur plaît par des béguins entre ados, notés dans leur état (`kTeenDiscovery`). Les béguins ne créent ni désir ni geste romantique.

| Catégorie | Critères |
|---|---|
| Cheveux | blonds, bruns, noirs, roux, gris ou blancs, de couleur vive |
| Yeux | bleus, verts, marron, gris, d'une couleur étonnante |
| Allure | corps athlétique, rondeurs, silhouette fine, barbe, lunettes, bijoux, maquillage, tenue de soirée, surnaturel |
| Caractère | humour, côté mauvais genre, gentillesse, ambition, timidité, audace en amour, goût de l'ordre, négligence, mauvaise humeur |
| Talents et vie | intelligence, art, charisme, cuisine, musique, amour de la nature, célébrité, richesse, réussite professionnelle |

- Tirés au sort pour chaque Sim (trois ou quatre attirances, une ou deux répulsions), ou choisis par toi. Une case peut rester vide, et le dé tire à nouveau des goûts au hasard.
- Chaque goût satisfait compte un peu moins que le précédent. Un Sim ne reçoit jamais au hasard un physique qui le refroidit.

**Orientation**
- Attiré par les hommes, les femmes, les deux, personne, ou laisser le jeu décider. Désir et amour, asexualité ou aromantisme.
- Elle passe avant les goûts, ton choix l'emporte toujours, et les Sims autonomes le suivent. Une avance hors de l'orientation d'un Sim ne provoque aucune réaction hostile du mod.

**Où choisir**
- Dans le CAS : quatrième onglet du panneau Personnalité, l'aimant (`kCasButton`, `kCasButtonOffsetX`, `kCasButtonOffsetY`). Clique sur une case sous Attirances, Répulsions ou Orientation, puis sur une icône. Les cinq catégories sont aussi des icônes, et chaque choix a son nom dessous.
- Aussi dans le CAS : le bouton « ... ».
- En jeu : plaque de l'émotion > « Attirances et orientation » montre les choix, sans pouvoir les changer.

**Conversations « Attirances... »** (`kTasteTalks`) : demander ce qui attire, avouer un faible, avouer son attirance, parler de son orientation.

**Avec BetterCAS** : si [BetterCAS](https://github.com/SulSulJB/BetterCAS) est installé, ce mod s'y adapte tout seul au démarrage (`BetterCas.cs`) : sa feuille du Sim (« Sim Identity »), ses boutons d'attirance du CAS et la dérive romantique suivent ton orientation, y compris personne, asexuel et aromantique. Dans le CAS, deux lignes s'ajoutent sous la ligne « Attirance » de BetterCAS pour les choix que ses trois boutons ne montrent pas (personne, laisser le jeu décider, et la façon d'aimer) : tout se choisit au même endroit. Un clic dans son CAS s'écrit dans les deux mods, retirer l'un garde donc le choix. Sans BetterCAS, rien ne change.

## Désir et jalousie
Entre les mêmes adultes, pour les émotions Troublé, Amoureux, Jaloux, En manque et Comblé. Enfants et ados gardent les émotions tout public.
- Désir accumulé (`kLibido`) : il monte avec les jours, et la nuit peut être torride, agréable ou décevante.
- Jalousie (`kJealousy`) : un doute, puis une question, puis une crise, fondée ou non.

## Vie intérieure
- Œuvres teintées (`kAuras`) : une toile faite au niveau 2 ou plus prend un titre, change de valeur et transmet son émotion.
- Portraits et toiles qui rappellent quelqu'un (`kKeepsakes`) : les vendre libère ou se regrette.
- Travail et école (`kWork`), envies du moment (`kWishes`, `kWishReward`), rêves (`kDreamChance`).
- Changement de trait proposé après des événements répétés (`kEvolution`), rancunes de famille (`kGrudges`).
- Réactions des autres Sims selon leur caractère (`kNpcReactions`).
- Frise de vie, plusieurs interactions entre Sims selon leur humeur (`kMoves`), s'asseoir ou manger en groupe quand plusieurs Sims parlent ensemble (`kGroupActions`), moment d'intimité hors champ pour un adulte sans partenaire (`kPrivateTime`), thérapie à l'hôpital (`kTherapy`, `kTherapyCost`).
- Liens parent-enfant avec des sentiments mêlés, et crise d'adolescence (`kFamilyBonds`, `kTeenCrisis`, `kCrisisChance`).
- Émotions simples pour les bébés et les bambins, qui touchent aussi leurs parents (`kLittleOnes`).
- Caractère des bambins, enfants et ados en cinq valeurs, et questions posées au parent de temps en temps (`kGrowth`, `kQuestionDays`).
- Chiens et chats consolent un Sim triste qu'ils aiment, et se cachent quand on crie (`kPets`, demande Animaux & Cie).
- Démarches, allure dans les escaliers droits et attentes debout pour neuf émotions, à partir du niveau 2 (`kWalkStyles`) ; vitesse de la démarche triste (`kSadPace` : 0 traînante, 1 normale, 2 rapide), et morts émotionnelles coupées par défaut (`kEmotionalDeaths`).

## Actions et émotions
- Actions réservées à une émotion (`kEmotionActions`) : clique sur ton propre Sim. Le menu porte le nom de l'émotion du moment, par exemple « Tristesse... », et n'apparaît que si une action est possible. Chaque émotion a la sienne, comme hurler un bon coup, pleurer, faire le pitre ou respirer profondément. Une lettre écrite sous la colère peut être [retrouvée par un proche](docs/ACTIONS.md#la-lettre-retrouvée) (`kLetterChance`).
- Activités qui agissent sur l'émotion (`kActionEffects`) : sport, musique, bain, pêche, câlins, compliments... Une activité apaise d'abord ce qu'elle sait apaiser ; sinon, elle donne sa propre émotion.

Liste complète : [ACTIONS.md](docs/ACTIONS.md).

## Menus
- Sur ton propre Sim : seulement le menu de l'émotion du moment (« Tristesse... », « Colère... »). Rien à faire de cette émotion, pas de menu.
- Sur un autre Sim : les actions de l'émotion sont dans les catégories du jeu (Amical, Drôle, Romantique, Méchant), avec un coin à sa couleur. Il y a aussi « Souvenirs... », seulement si les deux ont un souvenir dont parler ; « Attirances... », seulement entre adultes qui ont quelque chose à s'en dire.
- État du Sim : un clic sur la plaque de l'émotion, sous le portrait, ouvre une fenêtre avec l'émotion, sa cause, les rumeurs et la frise de vie. Pour un adulte, elle propose aussi ses attirances et son orientation.
- Souvenirs : dans le livre « Souvenirs » du jeu.
- Bouton « ... » du jeu > « EmotionsTS3... » : une fenêtre pour choisir le [rythme des émotions](#régler), couper ou remettre les souvenirs du mod dans le livre (tu choisis d'effacer ou non ceux déjà écrits), couper les conséquences des émotions négatives, préparer la désinstallation, ou réactiver le mod. Si d'autres mods complètent celui-ci, les flèches du bas mènent à leurs réglages. Rien ne change avant la coche.
- Dans le CAS, le même bouton ouvre les attirances et l'orientation du Sim.

## Interface
Plaque intégrée au panneau, sous le portrait, qui remonte avec le soleil et la lune, halo derrière le portrait (`kHalo`), plumbob (`kTintPlumbBob`) et fond des portraits du foyer (`kTintHousehold`) à la couleur de l'émotion de chaque Sim, coin de la même couleur sur les actions d'émotion dans le menu des interactions (`kActionCorners`), jauge d'humeur de la même couleur, dont l'infobulle sépare l'émotion du bien-être et des besoins (`kMoodTooltip`), icônes propres à chaque émotion et niveau, notifications pour les grands moments (`kNotifications`, `kNotificationPortraits`). Réglages : `kShowBanner`, `kLiftPortrait`, `kPlateWidth`, `kPlateHeight`, `kTintMoodBar`, `kBannerOffsetX`, `kBannerOffsetY`, `kHaloOffsetX`, `kHaloOffsetY`, `kCornerOffsetX`, `kCornerOffsetY`.

**Avec Tiny UI Fix** : si [Tiny UI Fix](https://github.com/just-harry/tiny-ui-fix-for-ts3) agrandit l'interface, les fenêtres, la plaque, le halo et les coins du mod suivent son échelle tout seuls (`UiScale.cs`). Sans lui, rien ne change. En venant de la version 0.19.0 ou d'une plus ancienne avec le correctif de compatibilité EmotionsTS3 pour Tiny UI Fix : relancer Tiny UI Fix après la mise à jour, car son package contient une ancienne copie du mod qui remplacerait la nouvelle. Ce correctif n'est plus nécessaire.

## Régler
**Rythme des émotions**, en jeu : bouton « ... » > « EmotionsTS3... ». Le choix est gardé dans la sauvegarde et vaut pour toute la ville.

| Rythme | Après une faim extrême soignée, retour à la joie |
|---|---|
| Lent | environ 7 heures de jeu |
| Normal (par défaut) | environ 3 h 30 de jeu |
| Rapide | un peu plus d'une heure de jeu |
| Immédiat | 10 minutes de jeu au plus |

Les émotions changent volontairement moins vite que dans Les Sims 4 : une émotion s'attarde après la disparition de sa cause, que le besoin soit rempli par un repas ou par une triche. Le rythme change cette durée et l'avance qu'il faut à une autre émotion pour prendre sa place. Les heures données ici supposent un Sim qui a par ailleurs une vraie raison d'être joyeux, adulte et sans trait qui change la durée.

**Tout le reste**, dans le fichier : avec S3PE, ouvre la ressource `EmotionsTS3.Main` dans `EmotionsTS3.package`. Chaque réglage `k...` cité ici s'y trouve, souvent avec une explication. Le rythme choisi en jeu se combine avec `kHalfLifeHours` et `kSwitchMargin`. Avec `kStacking` et `kSwitchMargin` à 1, on se rapproche des Sims 4.

Pour changer les textes, le classement des moodlets ou les images, voir la [documentation pour développeurs](docs/DEVELOPPEURS.md#compiler-tester-et-publier).

## Pour les moddeurs
Un autre mod peut classer ses propres moodlets, ajouter des émotions, des souvenirs, des animations et des attirances, et mettre ses réglages dans la fenêtre de ce mod, sans code et sans toucher à celui-ci : voir [MODDEURS.md](docs/MODDEURS.md). Un mod de script peut aussi lire l'émotion et les souvenirs d'un Sim, ou lui donner un souvenir : voir [DEVELOPPEURS.md](docs/DEVELOPPEURS.md).

## Limites
- Les cadeaux ordinaires ne portent pas de souvenir : le jeu ne signale pas qui les a offerts. Seuls les tableaux comptent.
- Les choix d'attirances restent dans la sauvegarde : un Sim exporté vers une autre partie les perd.
- Les démarches marquées demandent l'extension qui les contient. Les attentes debout et l'allure dans les escaliers marchent avec le jeu de base.
- Les souvenirs créés pendant un voyage devraient maintenant revenir avec le Sim, mais ce n'est pas encore essayé en jeu.

## Remerciements
- [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) de XSauroxPlayer (licence MIT), une réplique hors ligne du moteur d'animation des Sims 3, vérifiée contre le jeu. Il nous a aidés à lire et à contrôler les animations de Sims utilisées par le mod.
- [Tiny UI Fix](https://github.com/just-harry/tiny-ui-fix-for-ts3) de Harry Gillanders (Boost Software License 1.0), pour sa façon de donner son échelle aux autres mods. Aucun de ses fichiers n'est repris.
