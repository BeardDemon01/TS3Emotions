# Classer tes moodlets, ajouter des émotions, des souvenirs, des animations, des attirances et des réglages

*[English version](MODDERS.en.md) · [Retour au README](../README.fr.md)*

EmotionsTS3 transforme les moodlets en émotions. Sans indication, un moodlet inconnu est classé d'après l'humeur : positif = Joyeux (un bonus de moins de +18 n'est que du confort), négatif = Triste, En colère, Tendu ou Mal à l'aise. Avec un petit fichier XML, ton mod choisit lui-même l'émotion et sa force. Il n'y a rien à compiler, et ton mod ne dépend pas d'EmotionsTS3 : sans lui, le jeu ignore ce fichier.

Le même fichier peut aussi [ajouter de nouvelles émotions](#ajouter-une-émotion), [de nouveaux souvenirs](#ajouter-un-souvenir), [de nouvelles animations](#ajouter-une-animation), [de nouvelles attirances](#ajouter-une-attirance) et [des réglages pour le joueur](#ajouter-des-réglages). Pour lire l'émotion d'un Sim depuis un mod de script, voir [DEVELOPPEURS.md](DEVELOPPEURS.md).

## En bref
1. Copie [`exemple/Exemple_Moodlets.xml`](exemple/Exemple_Moodlets.xml) et renomme la copie avec un nom unique, par exemple `MonPseudo_MonMod.xml`.
2. Remplace les deux exemples par tes moodlets.
3. Dans le dossier du dépôt, lance `python3 tools/make_addon.py MonPseudo_MonMod.xml`. L'outil signale les erreurs, puis crée `MonPseudo_MonMod.package`.
4. Distribue ce package avec ton mod, ou importe sa ressource dans le tien.

## Le fichier
```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <Entry>
    <Moodlet></Moodlet>
    <Emotion></Emotion>
    <Weight></Weight>
    <Comfort></Comfort>
  </Entry>
  <Entry>
    <Moodlet>0x1234567890ABCDEF</Moodlet>
    <Emotion>Inspired</Emotion>
    <Weight>3</Weight>
    <Comfort>false</Comfort>
  </Entry>
</EmotionsTS3_Map>
```
La première `<Entry>`, vide, est le modèle des colonnes : garde-la en premier. Le jeu avale la première `<Entry>`, donc sans elle ton premier moodlet serait perdu. N'écris pas non plus de balise raccourcie comme `<Weight/>` : le jeu refuserait tout le fichier. L'outil Python corrige ces deux points tout seul.

| Balise | Contenu |
|---|---|
| `Moodlet` | L'identifiant de ton moodlet, `0x...` : la valeur après le `=` dans la colonne `Hex` de ton fichier de moodlets (`Nom=0x...` marche aussi). Pour un moodlet du jeu, son nom : `Amused`. |
| `Emotion` | Un des noms ci-dessous, avec la même majuscule. |
| `Weight` | La force, de 0 à 10, avec un point : `1.5`. Vide ou 0 : calculée d'après la valeur d'humeur du moodlet. |
| `Comfort` | `true` pour un petit confort (décor, repas...). Le confort seul ne rend jamais joyeux : il renforce une joie qui a une autre cause. |

Avec un seul moodlet, une force de 1 donne le niveau 1, 3 le niveau 2 et 6 le niveau 3. Les traits, l'accoutumance et les autres moodlets font ensuite varier le résultat.

## Les émotions
- Agréables : `Happy`, `Confident`, `Energized`, `Flirty`, `Focused`, `Inspired`, `Playful`, `Proud`, `Curious`, `Relieved`
- Désagréables : `Angry`, `Bored`, `Dazed`, `Embarrassed`, `Sad`, `Scared`, `Tense`, `Uncomfortable`, `Guilty`, `Lonely`
- Douce-amère : `Nostalgic`
- Adultes seulement : `Desire`, `InLove`, `Jealous`, `Craving`, `Fulfilled`. Chez les plus jeunes, le mod les remplace par une émotion tout public, ou les ignore.
- `Fine` : ignorer ce moodlet.

## Ajouter une émotion
Exemple complet : [`exemple/Exemple_Emotion.xml`](exemple/Exemple_Emotion.xml). `tools/make_addon.py` en fait un package, comme pour un simple classement.

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomEmotion>
    <Key>MonPseudo_Nostalgic</Key>
    <Like>Sad</Like>
    <Color>C08A5B</Color>
    <Name>Nostalgic|Very nostalgic|Lost in the past</Name>
    <Name_fr>Nostalgique|Très nostalgique|Perdu dans le passé|Nostalgique|Très nostalgique|Perdue dans le passé</Name_fr>
    <Effect>Everything was sweeter back then.</Effect>
    <SkillsUp>Writing, Painting</SkillsUp>
  </CustomEmotion>
  <Entry>
    <Moodlet>Remembering</Moodlet>
    <Emotion>MonPseudo_Nostalgic</Emotion>
    <Weight>3</Weight>
  </Entry>
</EmotionsTS3_Map>
```

Le mod a maintenant sa propre émotion `Nostalgic`. Celle de cet exemple reste à part, avec sa propre clé : les deux peuvent coexister.

| Balise | Contenu |
|---|---|
| `Key` | Son nom unique, avec ton pseudo et un `_`. **Ne le change plus après publication** : les sauvegardes en dépendent. |
| `Like` | Son modèle : une des 26 émotions ci-dessus (pas `Fine`). Ne le change plus non plus. |
| `Color` | Sa couleur, `RRVVBB`. Vide : celle du modèle. |
| `Name` | Les niveaux 1, 2 et 3 séparés par `|`. Tu peux donner six noms : trois au masculin, puis trois au féminin. Le premier sert aussi de nom au menu des actions du Sim. |
| `Effect` | Le texte de l'infobulle. Vide : celui du modèle. |
| `Art` | Le sujet des tableaux peints sous cette émotion. Vide : celui du modèle. |
| `SkillsUp`, `SkillsDown` | Les compétences qui progressent plus vite ou moins vite, séparées par des virgules : `Writing, Painting`. Les deux vides : celles du modèle. `None` : aucune. |
| `Icon` | À laisser vide avec l'outil Python. Sinon, le début du nom de tes images. |

**Traductions.** `Name`, `Effect` et `Art` servent pour toutes les langues, donc écris-les plutôt en anglais. Ajoute `_fr`, `_de`, `_pt_br`... pour une langue précise : `<Name_fr>`.

**Le modèle.** La nouvelle émotion a son nom, sa couleur, ses icônes et ses compétences. Pour tout le reste, elle se comporte comme son modèle : traits, contagion, travail, envies, interactions, [actions et activités](ACTIONS.md), démarche. Un modèle d'adulte (`Desire`, `InLove`, `Jealous`, `Craving`, `Fulfilled`) la réserve aux adultes.

**Les images.** Sans images, l'outil les dessine à partir de celles du modèle, dans ta couleur (il faut [Pillow](https://pypi.org/project/pillow/)). Pour fournir les tiennes, pose à côté du XML `MonPseudo_Nostalgic_1.png` à `_3.png` (54 × 54) et `MonPseudo_Nostalgic_plate_1.png` à `_plate_3.png` (96 × 30). Tu peux n'en fournir qu'une partie.

**Si ton mod est retiré**, la partie reste lisible : l'émotion est remplacée par son modèle.

**Entre mods.** Un mod peut classer ses moodlets dans l'émotion d'un autre, en donnant sa `Key`. Si cet autre mod est absent, la ligne est ignorée.

## Ajouter un souvenir
Exemple complet : [`exemple/Exemple_Souvenir.xml`](exemple/Exemple_Souvenir.xml). `tools/make_addon.py` en fait un package.

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomMemory>
    <Key>MonPseudo_Bet</Key>
    <Emotion>Angry</Emotion>
    <Strength>5</Strength>
    <Nature>Grudge</Nature>
    <Moodlet></Moodlet>
    <Title>Bet lost against %1</Title>
    <Title_fr>Pari perdu contre %1</Title_fr>
    <Text>%2 won the bet, and %1 suspects some cheating.</Text>
    <TalkWith>Demand a Rematch</TalkWith>
    <TalkAbout>Complain About %1's Bet</TalkAbout>
  </CustomMemory>
</EmotionsTS3_Map>
```

| Balise | Contenu |
|---|---|
| `Key` | Son nom unique, avec ton pseudo et un `_`. Ne le change plus après publication. |
| `Emotion` | L'émotion qu'il ravive : une des 26, ou une émotion ajoutée. |
| `Strength` | Sa force, de 1 à 10. Vide : 5. Il s'atténue avec le temps. À partir de 6, il a un anniversaire et une ligne dans la frise de vie. Les plus faibles s'effacent les premiers quand la place manque. |
| `Nature` | `Good` : un bon souvenir (par défaut). `Painful` : un mauvais souvenir. `Grudge` : un tort causé par l'autre Sim, qui nourrit la rancune. |
| `Days` | Nombre de jours avant de pouvoir revivre le même. Vide : 1. |
| `Moodlet` | Les moodlets qui laissent ce souvenir quand le Sim les reçoit, séparés par des virgules : nom du jeu ou `0x...`. Vide : seul un mod de script peut le donner. |
| `Title` | Son titre. `%1` : le nom de l'autre Sim. |
| `Text` | Son texte dans le livre « Souvenirs ». `%1` : le Sim qui se souvient. `%2` : l'autre. |
| `TalkWith` | Le choix du menu « Souvenirs... » pour en parler avec l'autre Sim. `%1` : son nom. Vide : pas de conversation. |
| `TalkAbout` | Pareil, pour en parler à un proche. |

**Sans code.** Avec `Moodlet`, le souvenir arrive tout seul. Il ne concerne alors aucun autre Sim : n'utilise ni `%1` dans le titre, ni `%2` dans le texte, ni `TalkWith`.

**Avec un mod de script.** `MemoryApi` donne le souvenir au moment voulu, avec l'autre Sim. Elle permet aussi de lire les souvenirs : voir [DEVELOPPEURS.md](DEVELOPPEURS.md#se-brancher-sur-les-souvenirs).

**Ce que le mod fait ensuite.** Le souvenir vit comme les autres : livre du jeu, lieux, personnes et tableaux qui le ravivent, rêves, thérapie, conversations. On évoque un bon souvenir, on se confie sur un mauvais, et on reproche un `Grudge` à l'autre Sim. Il ne devient jamais une rumeur.

**Traductions.** `Title`, `Text`, `TalkWith` et `TalkAbout` acceptent `_fr`, `_de`, `_pt_br`... comme pour les émotions.

**Âges.** Un souvenir porté par une émotion d'adulte est réservé aux adultes. S'il est porté par `Flirty`, il est refusé aux enfants, et entre un ado et un adulte.

**Si ton mod est retiré**, le souvenir garde son titre et son émotion, et s'efface avec le temps. Les conversations disparaissent.

## Ajouter une animation
Quand un Sim exprime son émotion avec l'[action qui lui est réservée](ACTIONS.md), par le menu ou de lui-même, il fait un geste des Sims 3. Tu peux ajouter les tiens, sous tes propres noms et sans limite de nombre : ceux de plusieurs mods s'additionnent. Exemple complet : [`exemple/Exemple_Animation.xml`](exemple/Exemple_Animation.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomAnimation>
    <Clip>a_MonPseudo_Sigh_x</Clip>
    <Emotion>Sad, Lonely</Emotion>
  </CustomAnimation>
  <CustomAnimation>
    <Clip>c_trait_virtuoso_x</Clip>
    <Emotion>Inspired</Emotion>
    <Gender>Female</Gender>
  </CustomAnimation>
</EmotionsTS3_Map>
```

| Balise | Contenu |
|---|---|
| `Clip` | Le nom de l'animation. Il commence par `a_` (ados et plus) ou `c_` (enfants), finit par `_x`, et n'a que des lettres sans accent, des chiffres et des `_`. Mets-y ton pseudo. |
| `Emotion` | Une ou plusieurs émotions, séparées par des virgules : une des 26, ou une émotion ajoutée, la tienne ou celle d'un autre mod. |
| `Gender` | `Female` ou `Male` pour la réserver à un genre. Vide : les deux. |

**Ton fichier.** Pose `a_MonPseudo_Sigh_x.clip` à côté du XML : `tools/make_addon.py` le met dans le package, sous le bon identifiant. C'est la ressource CLIP (`0x6B20C4F3`) telle que S3PE l'exporte, à renommer. L'animation se joue une fois, debout, avec un seul Sim.

**Une animation du jeu de base** marche aussi, par son nom et sans fichier, comme `c_trait_virtuoso_x` ci-dessus. Ne mets pas dans ton package une animation extraite du jeu : elle appartient à EA. Celles des extensions ne sont pas trouvées par leur nom.

**Ce que le mod fait ensuite.** Une fois sur deux, il choisit au hasard une animation ajoutée, y compris celles [des Sims 4](ANIMATIONS.md). Sinon, il joue un geste du jeu. Il évite de rejouer aussitôt la même. Une émotion ajoutée qui a ses propres animations ne joue que celles-là et les gestes de son modèle ; sinon, elle prend aussi les animations du modèle.

**Âges.** Le squelette des enfants est différent, d'où un fichier à part. Un enfant ne joue jamais `Flirty` ni une émotion d'adulte.

**Si l'animation manque ou si ton mod est retiré**, le Sim fait les gestes du jeu. Rien n'est écrit dans la sauvegarde.

**Ce qui n'est pas possible :** changer l'animation d'une [activité en solo](ACTIONS.md), comme crier dans un oreiller. Les objets tenus en main y sont réglés sur celle du mod. Les noms en `a_EmotionsTS3_` sont réservés au mod et à l'outil des animations des Sims 4.

## Ajouter une attirance
Le joueur peut la choisir dans le CAS, parmi ce qui plaît ou ce qui refroidit. Elle compte alors comme celles du mod : attirance, drague, compliments et conversations. Exemple complet : [`exemple/Exemple_Attirances.xml`](exemple/Exemple_Attirances.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomTaste>
    <Key>MonPseudo_Vampires</Key>
    <Category>Creatures of the night</Category>
    <Category_fr>Créatures de la nuit</Category_fr>
    <Name>vampires</Name>
    <Name_fr>les vampires</Name_fr>
    <Short>Vampires</Short>
    <Occults>Vampire</Occults>
  </CustomTaste>
  <CustomTaste>
    <Key>MonPseudo_Handy</Key>
    <Category>Life</Category>
    <Name>skillful hands</Name>
    <Name_fr>les mains habiles</Name_fr>
    <Short>Handy</Short>
    <Short_fr>Bricoleur</Short_fr>
    <Traits>Handy</Traits>
    <Skills>Handiness, Inventing</Skills>
    <SkillLevel>6</SkillLevel>
    <Random>Like</Random>
  </CustomTaste>
</EmotionsTS3_Map>
```

| Balise | Contenu |
|---|---|
| `Key` | Son nom unique, avec ton pseudo et un `_`. Ne le change plus après publication : les choix des joueurs sont gardés sous ce nom. |
| `Category` | Une catégorie du mod : `Hair` (cheveux), `Eyes` (yeux), `Look` (allure), `Character` (caractère) ou `Life` (talents et vie). Tout autre texte crée ta propre catégorie. |
| `Name` | Son nom dans une phrase, comme « les vampires ». |
| `Short` | Son nom sous l'icône, une douzaine de lettres au plus. Vide : `Name`. |
| `Traits` | Traits du jeu, séparés par des virgules. |
| `Skills`, `SkillLevel` | Compétences, et le niveau demandé, de 1 à 10. Vide : 5. |
| `Careers` | Métiers, comme `Medical` ou `Firefighter`. |
| `Occults` | `Vampire`, `Werewolf`, `Fairy`, `Witch`, `Genie`, `Mermaid`, `PlantSim`, `Ghost`, `Mummy`, `Robot`... |
| `Moodlets` | Moodlets que l'autre Sim a en ce moment. |
| `Random` | `Like` : peut aussi sortir au hasard parmi ce qui plaît. `Off` : parmi ce qui refroidit. Vide : seulement si le joueur la choisit. |
| `If` | Facultatif : un [réglage](#ajouter-des-réglages). |

**Une seule condition suffit.** Un Sim qui a le trait `Handy`, ou le niveau 6 en `Handiness`, correspond. Pour ce qui vient d'un autre mod, mets son identifiant `0x...` au lieu d'un nom.

**Une règle plus libre.** Un mod de script peut décider lui-même qui correspond, ou changer l'attirance entre deux Sims : voir [DEVELOPPEURS.md](DEVELOPPEURS.md#se-brancher-sur-les-attirances).

**L'image.** Mets `MonPseudo_Vampires.png` (32x32) à côté de ton fichier XML, et l'outil l'ajoute au package. Sans image, c'est un cœur.

**Ce que le mod garde pour lui.**
- Ados : ils ont les attirances ajoutées dans `Character` ou `Life` qui reposent sur `Traits`, `Skills` ou `Careers`, comme celles du mod. Elles servent aux béguins entre ados. Le reste (physique, `Occults`, nouvelles catégories, traits de séduction, règles de script) est réservé aux adultes.
- L'âge, la famille et l'orientation passent avant.
- Le hasard ne remplit que des cases vides, et un choix du joueur n'est jamais remplacé.
- `Random` ne peut pas être `Off` pour un physique (`Hair`, `Eyes`, `Look`) ou un être surnaturel (`Occults`).
- La couleur de peau n'est volontairement pas un critère du mod. Merci de ne pas en ajouter un.

**Si ton mod est retiré.** La case paraît vide et rien d'autre ne change. Le choix revient avec ton mod, sauf si le joueur a rempli la case entre-temps.

**Versions.** EmotionsTS3 0.19.1 et les versions plus anciennes ignorent `<CustomTaste>`.

## Ajouter des réglages
Le joueur les trouve dans la fenêtre d'EmotionsTS3 : bouton « ... » du jeu > « EmotionsTS3... », puis les flèches du bas. Chaque mod a sa page, ou plusieurs s'il a beaucoup de réglages. Ton mod n'a donc pas besoin de son propre menu. Exemple complet : [`exemple/Exemple_Reglages.xml`](exemple/Exemple_Reglages.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomSetting>
    <Key>MonPseudo_Jazz</Key>
    <Mod>My Jazz Mod</Mod>
    <Type>Check</Type>
    <Name>Jazz makes Sims nostalgic</Name>
    <Name_fr>Le jazz rend les Sims nostalgiques</Name_fr>
    <Info>Otherwise it keeps its usual emotion.</Info>
    <Default>true</Default>
  </CustomSetting>
  <CustomSetting>
    <Key>MonPseudo_Frequency</Key>
    <Mod>My Jazz Mod</Mod>
    <Type>Choice</Type>
    <Name>Concerts</Name>
    <Choices>Rare|Normal|Often</Choices>
    <ChoiceNames_fr>Rares|Normaux|Fréquents</ChoiceNames_fr>
    <Default>Normal</Default>
  </CustomSetting>
  <CustomSetting>
    <Key>MonPseudo_Price</Key>
    <Mod>My Jazz Mod</Mod>
    <Type>Number</Type>
    <Name>Ticket price</Name>
    <Min>0</Min>
    <Max>200</Max>
    <Step>10</Step>
    <Default>50</Default>
  </CustomSetting>
  <Entry>
    <Moodlet>EnjoyingMusic</Moodlet>
    <Emotion>Nostalgic</Emotion>
    <Weight>3</Weight>
    <If>MonPseudo_Jazz</If>
  </Entry>
</EmotionsTS3_Map>
```

| Balise | Contenu |
|---|---|
| `Key` | Son nom unique, avec ton pseudo et un `_`. Ne le change plus après publication : le choix du joueur est gardé sous ce nom. |
| `Mod` | Le nom de ton mod, en titre de la page. Écris exactement le même dans tous tes réglages : c'est lui qui les regroupe. |
| `Type` | `Check` : une case à cocher (par défaut). `Choice` : un choix dans une liste. `Number` : un nombre, avec des boutons − et +. |
| `Name` | Le nom du réglage. |
| `Info` | Une explication sous le nom. Facultatif. |
| `Default` | La valeur d'origine : `true` ou `false`, un des `Choices`, ou un nombre. Vide : `false`, le premier choix, ou `Min`. |
| `Choices` | Pour `Choice` : 2 à 8 valeurs, séparées par `|`. Ne les change plus après publication. |
| `ChoiceNames` | Les noms affichés, dans le même ordre. Vide : ceux de `Choices`. |
| `Min`, `Max`, `Step` | Pour `Number` : les bornes, entre -100000 et 100000, et le pas des boutons. `Step` vide : 1. |

**Sans code : `If`.** Ajoute `<If>` à une `Entry`, une `CustomMemory`, une `CustomAnimation` ou une `CustomTaste`, et elle ne compte que si le réglage a cette valeur : `MonPseudo_Jazz` (case cochée), `MonPseudo_Jazz=false` ou `MonPseudo_Frequency=Often`. Tu peux classer deux fois le même moodlet avec deux `If` différents. Une émotion ajoutée n'a pas de `If`, car les sauvegardes en dépendent.

**Avec un mod de script.** `SettingApi` lit la valeur et te prévient quand elle change : voir [DEVELOPPEURS.md](DEVELOPPEURS.md#lire-tes-réglages).

**Quand le choix s'applique.** Dès que le joueur valide. Une émotion en cours suit au prochain calcul.

**Ce qui est gardé.** Les choix sont dans la sauvegarde : chaque partie a les siens. Seuls ceux qui diffèrent de `Default` y sont écrits. Si ton mod est retiré, sa page disparaît et rien d'autre ne change ; s'il revient, les choix aussi. Une valeur que ton mod ne permet plus redevient celle d'origine. « Préparer la désinstallation » les efface.

**Traductions.** `Mod`, `Name`, `Info` et `ChoiceNames` acceptent `_fr`, `_de`, `_pt_br`... Mets `Mod_fr` au moins dans ton premier réglage.

**Limites.** 60 réglages par mod. EmotionsTS3 0.18.0 et les versions plus anciennes ignorent les réglages et les `If` : elles lisent alors toutes les lignes, dont la dernière gagne pour un même moodlet. Indique la version demandée sur ta page de téléchargement.

## Si deux classements parlent du même moodlet
Le classement d'un autre mod passe avant celui d'EmotionsTS3. Entre deux autres mods, celui dont la ressource a la plus grande instance gagne, et le rapport ci-dessous le signale.

## Vérifier en jeu
Dans `EmotionsTS3.package`, ouvre la ressource `EmotionsTS3.Main` avec S3PE et mets `kMapReport` à `True`. Au chargement d'une partie, une notification donne le nombre de classements lus et les lignes refusées. Le même rapport, avec toutes les lignes refusées, est écrit dans un fichier `ScriptError_*.xml` du dossier `Documents/Electronic Arts/Les Sims 3`. Remets `False` ensuite.

- « Classements d'autres mods : 0 » : la ressource n'a pas le bon type ou le bon groupe.
- `unknown moodlet` : le nom n'existe pas dans le jeu, ou l'identifiant est mal écrit.
- `unknown emotion` : le nom de l'émotion est mal écrit, ou le mod qui l'ajoute est absent.
- `emotion ... refused`, `memory ... refused`, `animation ... refused`, `attraction ... refused` ou `setting ... refused` : la suite du message dit ce qui ne va pas.
- `unknown setting` : le réglage cité dans un `<If>` n'existe pas, ou son mod est absent. La ligne est ignorée.
- `attraction ...: unknown name in ...` : ce trait, cette compétence ou ce métier n'existe pas. Les autres conditions comptent quand même.
- `animation ...: no such clip` : le jeu ne trouve pas cette animation. Vérifie son nom et son identifiant.

## Sans l'outil Python
Avec S3PE, importe le XML dans ton package comme ressource :

| Champ | Valeur |
|---|---|
| Type | `0x0333406C` (_XML) |
| Groupe | `0x454D4F54` |
| Instance | le FNV64 d'un nom unique, par exemple `MonPseudo_MonMod` |

Pour une nouvelle émotion, un souvenir, une animation, une attirance ou un réglage, commence aussi par une `<CustomEmotion>`, une `<CustomMemory>`, une `<CustomAnimation>`, une `<CustomTaste>` ou un `<CustomSetting>` vide, avec les mêmes balises, pour la même raison que la première `<Entry>`. Ajoute tes images comme ressources `0x2F7D0004`, groupe 0, avec pour instance le FNV64 de leur nom sans `.png`, et mets ta `Key` dans `Icon`.

Une animation est une ressource `0x6B20C4F3`, groupe 0. Son instance est le FNV64 de son nom, avec le bit de poids fort à 0. Pour un enfant, prends le FNV64 du nom écrit avec `a_` au lieu de `c_`, mets le bit de poids fort à 0, puis applique un XOR avec `0x8300000000000000`. Le « FNV64 CLIP » de S3PE devrait donner la même valeur.

Le groupe est ce qui permet à EmotionsTS3 de trouver ton fichier. Deux mods avec la même instance s'écraseraient, d'où le nom unique.
