# Étendre EmotionsTS3 : documentation pour développeurs

*[English version](DEVELOPERS.en.md) · [Retour au README](../README.fr.md)*

Pour seulement classer les moodlets de ton mod, le guide [MODDEURS.md](MODDEURS.md) suffit. Cette page explique comment le mod fonctionne, ce qu'un autre mod peut en faire, et ce qui n'est pas encore possible.

**État :** le chargement d'un classement fourni par un autre mod a été essayé en jeu. L'ajout d'une émotion par un autre mod aussi. Le retrait de ce mod n'est vérifié qu'au banc d'essai. Les exemples C# compilent avec les DLL du jeu.

## Ce qu'un autre mod peut faire

| Besoin | Possible ? | Comment |
|---|---|---|
| Choisir l'émotion de ses propres moodlets | Oui | Fichier XML, [MODDEURS.md](MODDEURS.md) |
| Changer l'émotion d'un moodlet du jeu | Oui | Même fichier, avec le nom du moodlet |
| Faire ignorer un moodlet | Oui | Même fichier, émotion `Fine` |
| Provoquer une émotion chez un Sim | Oui | Ajouter au Sim un moodlet classé |
| Savoir quelle émotion un Sim ressent | Oui | Chercher le moodlet d'émotion, voir plus bas |
| Connaître le niveau d'une émotion | Oui | `EmotionApi`, voir plus bas |
| Connaître la cause ou les souvenirs | Pas de façon stable | Classes internes, elles peuvent changer |
| **Ajouter une nouvelle émotion** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-une-émotion) |
| Donner à une nouvelle émotion un comportement inédit | Non | Elle suit son modèle ; il faut modifier EmotionsTS3 |
| Changer une des 21 émotions du mod | Non | Il faut modifier EmotionsTS3 |

## Comment une émotion est calculée
1. `EmotionMap` transforme chaque moodlet du Sim en `Contribution` : une émotion, un poids, et « petit confort » ou non.
2. L'accoutumance réduit le poids des moodlets reçus trop souvent.
3. Le mod ajoute ses propres contributions : souvenirs, contagion, rumeurs, foyer, œuvres, désir, [actions et activités](ACTIONS.md).
4. Chez les plus jeunes, les émotions d'adultes deviennent tout public ou disparaissent. Puis les traits modifient les poids.
5. `EmotionResolver` additionne et choisit une émotion, avec un niveau de 1 à 3. L'émotion en cours a un avantage, pour éviter les changements incessants.
6. `EmotionEngine` affiche le moodlet d'émotion et applique les bonus de compétence.

Le foyer actif et les Sims du même terrain sont recalculés toutes les dix minutes de jeu. Le reste de la ville passe à tour de rôle : une émotion peut donc apparaître avec du retard.

## Lire l'émotion d'un Sim
Chaque émotion affichée est un vrai moodlet du jeu. Son identifiant est `0x7E3A51C0D4F20000` plus le numéro de l'émotion. Ton mod n'a donc pas besoin de référencer EmotionsTS3 :

```csharp
private const ulong kEmotionBase = 0x7E3A51C0D4F20000;

// 0 = serein, endormi, ou EmotionsTS3 absent.
public static int EmotionOf(Sim sim)
{
    if (sim == null || sim.BuffManager == null) return 0;
    for (int i = 1; i <= 20; i++)
    {
        if (sim.BuffManager.HasElement((BuffNames)(kEmotionBase + (ulong)i))) return i;
    }
    return 0;
}
```

| N° | Émotion | N° | Émotion | N° | Émotion |
|---|---|---|---|---|---|
| 1 | Happy | 8 | Angry | 15 | Uncomfortable |
| 2 | Confident | 9 | Bored | 16 | Desire |
| 3 | Energized | 10 | Dazed | 17 | InLove |
| 4 | Flirty | 11 | Embarrassed | 18 | Jealous |
| 5 | Focused | 12 | Sad | 19 | Craving |
| 6 | Inspired | 13 | Scared | 20 | Fulfilled |
| 7 | Playful | 14 | Tense | | |

Ces numéros sont écrits dans les sauvegardes : ils ne changeront pas. Les émotions 16 à 20 sont réservées aux jeunes adultes et plus.

- Une émotion ajoutée par un mod utilise le moodlet de son modèle : cette méthode renvoie donc le numéro du modèle.
- N'ajoute et ne retire jamais ces moodlets toi-même : le prochain calcul les remplacerait. Pour provoquer une émotion, passe par un moodlet classé.
- N'utilise pas d'identifiant de cette plage pour tes moodlets.

### Avec les émotions ajoutées et le niveau
`EmotionApi` connaît toutes les émotions. `NameOf(sim)` renvoie leur nom, comme `Sad` ou `MonPseudo_Nostalgic`, et `LevelOf(sim)` le niveau de 0 à 3. On l'appelle par réflexion, sans référencer EmotionsTS3 :

```csharp
// using System; using System.Reflection;
public static string EmotionNameOf(Sim sim)
{
    Type api = Type.GetType("EmotionsTS3.EmotionApi, EmotionsTS3");
    if (api == null) return "Fine"; // EmotionsTS3 absent
    return (string)api.GetMethod("NameOf").Invoke(null, new object[] { sim });
}
```

## Provoquer une émotion
Classe ton moodlet dans le fichier XML, puis donne-le au Sim comme d'habitude :

```csharp
sim.BuffManager.AddElement((BuffNames)0x1234567890ABCDEF, Origin.None);
```

L'émotion suit au prochain calcul. Elle n'est pas garantie : un autre moodlet plus fort, un trait ou l'accoutumance peuvent l'emporter. Sans EmotionsTS3, ton moodlet garde son effet normal.

## Ce qui est stable
Tu peux compter sur ces éléments :
- le format du fichier XML, son type `0x0333406C` et son groupe `0x454D4F54` ;
- les noms anglais des émotions et leurs numéros ;
- les identifiants des moodlets d'émotion ;
- `EmotionApi.NameOf` et `EmotionApi.LevelOf` ;
- le numéro d'une émotion ajoutée, tiré de sa `Key` et de son `Like`.

Tout le reste est interne, même les classes marquées `public` (`Store`, `SimState`, `EmotionEngine`...).

## Comment marche une émotion ajoutée
Son numéro contient trois choses : un bit qui dit « ajoutée par un mod », 25 bits tirés de sa `Key`, et 5 bits pour son modèle. Conséquences :
1. **Le format des sauvegardes ne change pas.** Le numéro va dans les mêmes champs que les 21 autres, et les parties existantes restent lisibles.
2. **Le numéro est le même partout**, quel que soit l'ordre des mods. Si deux émotions tombaient sur le même, la seconde serait refusée et signalée par `kMapReport`.
3. **Le modèle survit au retrait du mod**, puisqu'il est dans le numéro.

Dans le code, `Emotions.Base(e)` donne le modèle. Utilise-le dans chaque `switch` ou tableau indexé par émotion, et `Emotions.IsAdult(e)` pour l'âge.

Une version d'EmotionsTS3 plus ancienne ne connaît pas ces numéros : ne rouvre pas avec elle une sauvegarde qui contient une émotion ajoutée.

## Ajouter une émotion dans le code du mod
Pour une émotion au comportement inédit, il faut modifier EmotionsTS3. Son numéro doit être le suivant, 21, à la fin de l'énumération.

Obligatoire, sinon le mod plante ou affiche des clés brutes :

| Fichier | À faire |
|---|---|
| `src/EmotionCore.cs` | L'ajouter à la fin de `Emotion`, passer `Count` à 22, ajouter une ligne à `sConfused` |
| `src/EmotionStyle.cs` | Ajouter sa couleur à `sColors` |
| `strings/fr.txt`, `strings/en.txt` | `Name21`, `Effect21`, `Art21`, `Pie21` |
| `tools/make_icons.py` | Couleur dans `C`, dessin, et les deux nombres qui supposent 20 émotions |
| `tools/make_plates.py` | `range(21)` devient `range(22)` |
| `tests/banc/Bench.cs` | Les vérifications qui comptent 20 moodlets ou 21 émotions |

Attention : `Emotions.IsAdult` considère tout numéro à partir de `FirstAdult` (16) comme réservé aux adultes. Pour une émotion tout public, il faut d'abord changer cette méthode. Pour une émotion d'adulte, il faut l'ajouter à `EmotionResolver.Public`, qui protège les plus jeunes.

Facultatif, sans quoi l'émotion existe mais n'a pas d'effet particulier :

| Effet | Où |
|---|---|
| Moodlets qui la provoquent | `tools/make_map.py` |
| Influence des traits, compétences | `TraitFactor` et `ApplySkills` dans `src/EmotionEngine.cs` |
| Actions spontanées | `Choose` dans `src/Autonomy.cs` |
| Interactions propres, démarche | `src/Moves.cs`, et le texte `Move21` |
| Contagion, travail, valeur des œuvres | `Caught`, `WorkFactor`, `ArtBonus`, `Aura` dans `src/EmotionCore.cs` |
| Envies du moment | `Wishes.For` dans `src/Life.cs` |
| Action en solo réservée à l'émotion | `Solo` dans `src/ActionCore.cs`, `Gestures` dans `src/Actions.cs`, et les textes `Solo21`, `SoloDone21` |
| Activités qui la donnent ou l'apaisent | `sRules` dans `src/ActionCore.cs` |
| Ambiance du foyer | `HomeMood.Radiate` dans `src/Society.cs` |

Une sauvegarde faite avec cette émotion ne doit pas être rouverte avec une version du mod qui ne la connaît pas.

## Compiler, tester et publier
### Compiler
`./build.sh` (Mono et Python 3) produit `build/EmotionsTS3.package`. Au premier lancement, il télécharge dans `build/dll` les DLL du jeu depuis le dépôt public de [NRaas](https://github.com/Chain-Reaction/NRaas), où leurs membres privés ont été rendus publics, et vérifie leur empreinte. Pour utiliser les tiennes : `./build.sh <dossier>`. Celles extraites directement du jeu ne suffisent pas. Elles appartiennent à EA : ne les ajoute pas au dépôt.

GitHub compile aussi le package à chaque pull request et à chaque mise à jour de `main` : il se télécharge dans l'onglet Actions, en bas de la page de l'exécution « Package ».

### Où changer quoi

| Quoi | Où |
|---|---|
| Réglages par défaut | `xml/EmotionsTS3.Main.xml` |
| Textes | `strings/fr.txt` et `strings/en.txt`. L'anglais sert pour toutes les autres langues ; pour en ajouter une, voir `tools/make_package.py` |
| Classement des moodlets | `tools/make_map.py`, à relancer. Un moodlet d'un autre mod peut être ajouté par son identifiant `0x...` |
| Actions et activités | `src/ActionCore.cs`, puis les deux pages [ACTIONS.md](ACTIONS.md) et [ACTIONS.en.md](ACTIONS.en.md) |
| Icônes et plaques | `tools/make_icons.py`, puis `tools/make_plates.py` (avec Pillow) |
| Icônes des attirances | `tools/make_taste_icons.py` (avec Pillow et la police Noto Color Emoji, licence OFL) |

### Tester
Calcul des émotions, classements, actions, attirances, puis textes français et anglais :

```bash
mcs -out:t.exe tests/Tests.cs src/EmotionCore.cs && mono t.exe
mcs -out:t2.exe tests/TableTests.cs src/EmotionTable.cs src/EmotionCore.cs && mono t2.exe
mcs -out:t3.exe tests/ActionTests.cs src/ActionCore.cs src/EmotionCore.cs && mono t3.exe
mcs -out:t4.exe tests/TasteTests.cs src/TasteCore.cs src/EmotionCore.cs && mono t4.exe
python3 tools/check_strings.py
```

GitHub lance ces cinq contrôles à chaque pull request, et avant chaque release.

Banc d'essai : `tests/banc` exécute le mod avec le vrai code de moodlets du jeu (`Pub.cs` prépare une copie locale des DLL). Il se lance à la main.

### Publier une version
1. Change le numéro dans `src/Log.cs` et `src/AssemblyInfo.cs`.
2. Écris `notes/<version>.md`, en anglais.
3. Fusionne dans `main`. GitHub lance les tests, crée le tag et la release, et y joint le package.

Le texte d'une release se corrige dans `notes/`, pas sur GitHub, où il serait remplacé.
