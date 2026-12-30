# Étendre EmotionsTS3 : documentation pour développeurs

*[English version](DEVELOPERS.en.md)*

Pour seulement classer les moodlets de ton mod, le guide [MODDEURS.md](MODDEURS.md) suffit. Cette page explique comment le mod fonctionne, ce qu'un autre mod peut en faire, et ce qui n'est pas encore possible.

**État :** le chargement d'un classement fourni par un autre mod a été essayé en jeu. Les exemples C# ci-dessous compilent avec les DLL du jeu, mais n'ont pas encore été essayés en jeu.

## Ce qu'un autre mod peut faire

| Besoin | Possible ? | Comment |
|---|---|---|
| Choisir l'émotion de ses propres moodlets | Oui | Fichier XML, [MODDEURS.md](MODDEURS.md) |
| Changer l'émotion d'un moodlet du jeu | Oui | Même fichier, avec le nom du moodlet |
| Faire ignorer un moodlet | Oui | Même fichier, émotion `Fine` |
| Provoquer une émotion chez un Sim | Oui | Ajouter au Sim un moodlet classé |
| Savoir quelle émotion un Sim ressent | Oui | Chercher le moodlet d'émotion, voir plus bas |
| Connaître le niveau, la cause ou les souvenirs | Pas de façon stable | Classes internes, elles peuvent changer |
| **Ajouter une nouvelle émotion** | **Non** | Il faut modifier EmotionsTS3, voir plus bas |
| Changer le nom, l'icône, la couleur ou les effets d'une émotion | Non | Il faut modifier EmotionsTS3 |

## Comment une émotion est calculée
1. `EmotionMap` transforme chaque moodlet du Sim en `Contribution` : une émotion, un poids, et « petit confort » ou non.
2. L'accoutumance réduit le poids des moodlets reçus trop souvent.
3. Le mod ajoute ses propres contributions : souvenirs, contagion, rumeurs, foyer, œuvres, désir.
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

- N'ajoute et ne retire jamais ces moodlets toi-même : le prochain calcul les remplacerait. Pour provoquer une émotion, passe par un moodlet classé.
- N'utilise pas d'identifiant de cette plage pour tes moodlets.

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
- les identifiants des moodlets d'émotion.

Tout le reste est interne, même les classes marquées `public` (`Store`, `SimState`, `EmotionEngine`...).

## Pourquoi on ne peut pas encore ajouter d'émotion
Les 21 émotions, `Fine` comprise, sont une énumération fixe, et leur numéro sert partout : sauvegardes, identifiants, textes et images. Il manque trois choses pour qu'un autre mod en ajoute une :
1. **Une identité stable.** Deux mods prendraient sinon le même numéro 21. Il faudrait un identifiant unique, sauvegardé à la place du numéro.
2. **Une description fournie par le mod** : nom et effet par langue, couleur, icônes, âge minimum, compétences et comportement.
3. **Un repli.** Si le mod est retiré, la sauvegarde contient une émotion inconnue : il faut une émotion de remplacement parmi les 21.

## Ajouter une émotion dans le code du mod
En attendant, une nouvelle émotion passe par une modification d'EmotionsTS3. Son numéro doit être le suivant, 21, à la fin de l'énumération.

Obligatoire, sinon le mod plante ou affiche des clés brutes :

| Fichier | À faire |
|---|---|
| `src/EmotionCore.cs` | L'ajouter à la fin de `Emotion`, passer `Count` à 22, ajouter une ligne à `sConfused` |
| `src/EmotionStyle.cs` | Ajouter sa couleur à `sColors` |
| `strings/fr.txt`, `strings/en.txt` | `Name21`, `Effect21`, `Art21` |
| `tools/make_icons.py` | Couleur dans `C`, dessin, et les deux nombres qui supposent 20 émotions |
| `tools/make_plates.py` | `range(21)` devient `range(22)` |
| `tests/banc/Bench.cs` | Les vérifications qui comptent 20 moodlets ou 21 émotions |

Attention : le mod considère tout numéro à partir de `FirstAdult` (16) comme réservé aux adultes, dans `Insight.cs` et `Moves.cs`. Pour une émotion tout public, il faut d'abord remplacer ces deux comparaisons. Pour une émotion d'adulte, il faut l'ajouter à `EmotionResolver.Public`, qui protège les plus jeunes.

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
