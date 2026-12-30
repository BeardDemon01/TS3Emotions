# Classer les moodlets de ton mod

*[English version](MODDERS.en.md)*

EmotionsTS3 transforme les moodlets en émotions. Sans indication, un moodlet inconnu est classé d'après l'humeur : positif = Joyeux, négatif = Triste, En colère, Tendu ou Mal à l'aise. Avec un petit fichier XML, ton mod choisit lui-même l'émotion et sa force. Il n'y a rien à compiler, et ton mod ne dépend pas d'EmotionsTS3 : sans lui, le jeu ignore ce fichier.

Pour l'instant, on classe des moodlets dans les 21 émotions existantes. On ne peut pas encore en ajouter de nouvelles : [DEVELOPPEURS.md](DEVELOPPEURS.md) explique pourquoi, et comment lire l'émotion d'un Sim depuis un mod de script.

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

## Si deux classements parlent du même moodlet
Le classement d'un autre mod passe avant celui d'EmotionsTS3. Entre deux autres mods, celui dont la ressource a la plus grande instance gagne, et le rapport ci-dessous le signale.

## Vérifier en jeu
Dans `EmotionsTS3.package`, ouvre la ressource `EmotionsTS3.Main` avec S3PE et mets `kMapReport` à `True`. Au chargement d'une partie, une notification donne le nombre de classements lus et les lignes refusées. Le même rapport, avec toutes les lignes refusées, est écrit dans un fichier `ScriptError_*.xml` du dossier `Documents/Electronic Arts/Les Sims 3`. Remets `False` ensuite.

- « Classements d'autres mods : 0 » : la ressource n'a pas le bon type ou le bon groupe.
- `unknown moodlet` : le nom n'existe pas dans le jeu, ou l'identifiant est mal écrit.
- `unknown emotion` : le nom de l'émotion est mal écrit.

## Sans l'outil Python
Avec S3PE, importe le XML dans ton package comme ressource :

| Champ | Valeur |
|---|---|
| Type | `0x0333406C` (_XML) |
| Groupe | `0x454D4F54` |
| Instance | le FNV64 d'un nom unique, par exemple `MonPseudo_MonMod` |

Le groupe est ce qui permet à EmotionsTS3 de trouver ton fichier. Deux mods avec la même instance s'écraseraient, d'où le nom unique.
