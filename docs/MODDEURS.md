# Classer tes moodlets et ajouter des émotions

*[English version](MODDERS.en.md) · [Retour au README](../README.fr.md)*

EmotionsTS3 transforme les moodlets en émotions. Sans indication, un moodlet inconnu est classé d'après l'humeur : positif = Joyeux, négatif = Triste, En colère, Tendu ou Mal à l'aise. Avec un petit fichier XML, ton mod choisit lui-même l'émotion et sa force. Il n'y a rien à compiler, et ton mod ne dépend pas d'EmotionsTS3 : sans lui, le jeu ignore ce fichier.

Le même fichier peut aussi [ajouter de nouvelles émotions](#ajouter-une-émotion). Pour lire l'émotion d'un Sim depuis un mod de script, voir [DEVELOPPEURS.md](DEVELOPPEURS.md).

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
| `Comfort` | `true` pour un petit confort (décor, repas...). Le confort seul ne dépasse jamais le niveau 1. |

Avec un seul moodlet, une force de 1 donne le niveau 1, 3 le niveau 2 et 6 le niveau 3. Les traits, l'accoutumance et les autres moodlets font ensuite varier le résultat.

## Les émotions
- Agréables : `Happy`, `Confident`, `Energized`, `Flirty`, `Focused`, `Inspired`, `Playful`
- Désagréables : `Angry`, `Bored`, `Dazed`, `Embarrassed`, `Sad`, `Scared`, `Tense`, `Uncomfortable`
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

| Balise | Contenu |
|---|---|
| `Key` | Son nom unique, avec ton pseudo et un `_`. **Ne le change plus après publication** : les sauvegardes en dépendent. |
| `Like` | Son modèle : une des 20 émotions ci-dessus (pas `Fine`). Ne le change plus non plus. |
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

## Si deux classements parlent du même moodlet
Le classement d'un autre mod passe avant celui d'EmotionsTS3. Entre deux autres mods, celui dont la ressource a la plus grande instance gagne, et le rapport ci-dessous le signale.

## Vérifier en jeu
Dans `EmotionsTS3.package`, ouvre la ressource `EmotionsTS3.Main` avec S3PE et mets `kMapReport` à `True`. Au chargement d'une partie, une notification donne le nombre de classements lus et les lignes refusées. Le même rapport, avec toutes les lignes refusées, est écrit dans un fichier `ScriptError_*.xml` du dossier `Documents/Electronic Arts/Les Sims 3`. Remets `False` ensuite.

- « Classements d'autres mods : 0 » : la ressource n'a pas le bon type ou le bon groupe.
- `unknown moodlet` : le nom n'existe pas dans le jeu, ou l'identifiant est mal écrit.
- `unknown emotion` : le nom de l'émotion est mal écrit, ou le mod qui l'ajoute est absent.
- `emotion ... refused` : la suite du message dit ce qui ne va pas.

## Sans l'outil Python
Avec S3PE, importe le XML dans ton package comme ressource :

| Champ | Valeur |
|---|---|
| Type | `0x0333406C` (_XML) |
| Groupe | `0x454D4F54` |
| Instance | le FNV64 d'un nom unique, par exemple `MonPseudo_MonMod` |

Pour une nouvelle émotion, commence aussi par une `<CustomEmotion>` vide, avec les mêmes balises, pour la même raison que la première `<Entry>`. Ajoute tes images comme ressources `0x2F7D0004`, groupe 0, avec pour instance le FNV64 de leur nom sans `.png`, et mets ta `Key` dans `Icon`.

Le groupe est ce qui permet à EmotionsTS3 de trouver ton fichier. Deux mods avec la même instance s'écraseraient, d'où le nom unique.
