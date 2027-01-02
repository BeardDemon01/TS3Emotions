# Étendre EmotionsTS3 : documentation pour développeurs

*[English version](DEVELOPERS.en.md) · [Retour au README](../README.fr.md)*

Pour seulement classer les moodlets de ton mod, le guide [MODDEURS.md](MODDEURS.md) suffit. Cette page explique comment le mod fonctionne, ce qu'un autre mod peut en faire, et ce qui n'est pas encore possible.

**État :** le chargement d'un classement fourni par un autre mod a été essayé en jeu. L'ajout d'une émotion par un autre mod aussi. Le retrait de ce mod n'est vérifié qu'au banc d'essai. Les souvenirs d'autres mods et `MemoryApi` n'ont pas encore été essayés en jeu, seulement au banc d'essai. L'ajout d'animations par un autre mod a été essayé en jeu. Les réglages et les attirances d'autres mods, `SettingApi` et `TasteApi` ne l'ont pas encore été, seulement au banc d'essai. Les exemples C# compilent avec les DLL du jeu.

## Ce qu'un autre mod peut faire

| Besoin | Possible ? | Comment |
|---|---|---|
| Choisir l'émotion de ses propres moodlets | Oui | Fichier XML, [MODDEURS.md](MODDEURS.md) |
| Changer l'émotion d'un moodlet du jeu | Oui | Même fichier, avec le nom du moodlet |
| Faire ignorer un moodlet | Oui | Même fichier, émotion `Fine` |
| Provoquer une émotion chez un Sim | Oui | Ajouter au Sim un moodlet classé |
| Savoir quelle émotion un Sim ressent | Oui | Chercher le moodlet d'émotion, voir plus bas |
| Connaître le niveau d'une émotion | Oui | `EmotionApi`, voir plus bas |
| Connaître la cause d'une émotion | Pas de façon stable | Classes internes, elles peuvent changer |
| **Ajouter un souvenir** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-un-souvenir), puis un moodlet ou `MemoryApi` |
| Lire les souvenirs d'un Sim, ou être prévenu d'un nouveau | Oui | `MemoryApi`, [voir plus bas](#se-brancher-sur-les-souvenirs) |
| **Ajouter une animation d'émotion** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-une-animation) |
| **Ajouter des attirances, ou changer leur calcul** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-une-attirance), puis [`TasteApi`](#se-brancher-sur-les-attirances) |
| **Ajouter des réglages à la fenêtre du mod** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-des-réglages), puis `If` ou `SettingApi` |
| Modifier ou effacer les souvenirs d'EmotionsTS3 | Non | |
| **Ajouter une nouvelle émotion** | **Oui** | Même fichier, [MODDEURS.md](MODDEURS.md#ajouter-une-émotion) |
| Donner à une nouvelle émotion un comportement inédit | Non | Elle suit son modèle ; il faut modifier EmotionsTS3 |
| Changer une des 27 émotions du mod | Non | Il faut modifier EmotionsTS3 |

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
    for (int i = 1; i <= 26; i++)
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
| 21 | Proud | 22 | Nostalgic | 23 | Curious |
| 24 | Relieved | 25 | Guilty | 26 | Lonely |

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

## Se brancher sur les souvenirs
Décris d'abord ton souvenir dans le [fichier XML](MODDEURS.md#ajouter-un-souvenir). Ensuite, `MemoryApi` s'appelle par réflexion, sans référencer EmotionsTS3 :

```csharp
// using System; using System.Reflection;
private static object Memory(string method, params object[] args)
{
    Type api = Type.GetType("EmotionsTS3.MemoryApi, EmotionsTS3");
    return api == null ? null : api.GetMethod(method).Invoke(null, args); // null: EmotionsTS3 absent
}

public static void Example(Sim sim, Sim winner)
{
    Memory("Add", sim, "MonPseudo_Bet", winner);
    Memory("Listen", new Action<object[]>(OnMemory)); // une fois par chargement de monde suffit
}

private static void OnMemory(object[] m)
{
    Sim sim = (Sim)m[0];
    string key = (string)m[1];      // "Fight", "MonPseudo_Bet"...
    ulong otherId = (ulong)m[2];    // SimDescriptionId, 0 = personne
    string otherName = (string)m[3];
}
```

| Méthode | Ce qu'elle fait |
|---|---|
| `bool Add(Sim sim, string key, Sim other)` | Donne ton souvenir à `sim`, à propos de `other` ou de personne (`null`). |
| `bool AddNamed(Sim sim, string key, string name)` | Pareil, à propos d'autre chose qu'un Sim, comme un lieu. `name` remplace `%1` dans le titre. |
| `string[] KeysOf(Sim sim)` | Tous ses souvenirs, du plus ancien au plus récent, ceux d'EmotionsTS3 compris. |
| `float StrengthOf(Sim sim, string key, Sim other)` | Force actuelle, de 0 (aucun) à 10. `key` ou `other` à `null` : n'importe lequel. |
| `int Forget(Sim sim, string key, Sim other)` | Efface des souvenirs ajoutés par un mod, et leur page du livre. Renvoie leur nombre. |
| `void Listen(Action<object[]> heard)` | Appelle `heard` à chaque nouveau souvenir, avec les quatre valeurs de l'exemple. |

- `Add` et `AddNamed` écrivent le souvenir à la minute de jeu suivante : tu peux les appeler au milieu d'une interaction.
- Elles renvoient faux si le souvenir est inconnu, trop récent (`Days`) ou interdit à cet âge, et si le Sim ne ressent pas d'émotions (animal, bambin...).
- Seuls les souvenirs décrits en XML peuvent être donnés, pas `Fight` ou `Marriage`.
- Un Sim garde au plus 20 souvenirs, et 8 s'il n'a jamais été joué : le tien peut s'effacer.
- Noms des souvenirs d'EmotionsTS3 : `Dispute`, `Fight`, `Betrayal`, `FirstKiss`, `FirstNight`, `Marriage`, `Birth`, `Death`, `FamilyGrudge`, `GrewUp`, `Graduated`, `Promoted`, `Fired`, `FamilyMarriage`, `FamilyBirth`, `FamilyGraduate`, `FamilyFired`.

Une version plus ancienne ne connaît pas ces souvenirs : ne rouvre pas avec elle une sauvegarde qui en contient.

## Se brancher sur les attirances
Décris d'abord ton attirance dans le [fichier XML](MODDEURS.md#ajouter-une-attirance), même sans condition. `TasteApi` s'appelle ensuite par réflexion :

```csharp
// using System; using Sims3.Gameplay.Actors;
public static void Start()
{
    Type api = Type.GetType("EmotionsTS3.TasteApi, EmotionsTS3");
    if (api == null) return; // EmotionsTS3 absent ou trop ancien
    api.GetMethod("Test").Invoke(null, new object[] { "MonPseudo_Vampires", new Predicate<Sim>(IsNightOwl) });
    api.GetMethod("Adjust").Invoke(null, new object[] { new Converter<Sim[], float>(SameHousehold) });
}

// s'ajoute aux conditions du XML
private static bool IsNightOwl(Sim sim) { return sim.TraitManager.HasElement(Sims3.Gameplay.ActorSystems.TraitNames.NightOwlTrait); }

// { celui qui regarde, l'autre } : des points en plus ou en moins
private static float SameHousehold(Sim[] pair) { return pair[0].Household == pair[1].Household ? 10f : 0f; }
```

| Méthode | Ce qu'elle fait |
|---|---|
| `bool Test(string key, Predicate<Sim> test)` | `test` dit si un Sim correspond à ton attirance. Un seul par attirance, le dernier compte ; `null` l'enlève. Faux si le nom est mal formé. |
| `void Adjust(Converter<Sim[], float> rule)` | Ajoute ou retire des points d'attirance entre deux Sims. Toutes les règles ensemble comptent pour 30 points au plus, dans un sens ou dans l'autre. |
| `float Attraction(Sim who, Sim other)` | Ce que `who` ressent pour `other`, de 0 à 100. À partir de 60, c'est du désir. L'inverse peut être très différent. |
| `string[] LikesOf(Sim sim)` | Ce qui lui plaît. |
| `string[] TurnOffsOf(Sim sim)` | Ce qui le refroidit. |
| `bool Matches(Sim sim, string key)` | Vrai si ce Sim correspond à cette attirance. |

- Adultes seulement : avec un Sim plus jeune, les listes sont vides, l'attirance est de 0, et tes règles ne sont pas appelées.
- Tes règles ne sont appelées que si l'âge, la famille et l'orientation le permettent déjà. Elles ne peuvent pas passer outre.
- L'attirance est gardée en mémoire une heure de jeu : un changement peut mettre ce temps à se voir.
- `Test` et `Adjust` sont souvent appelés : fais court. Une exception est notée dans un fichier `ScriptError_*.xml` et ne bloque rien.
- Appelle-les une fois, au démarrage de ton mod. Rien n'en est écrit dans la sauvegarde.
- Noms des attirances du mod : `Fit`, `Curvy`, `Slim`, `Funny`, `Smart`, `Artistic`, `BadStreak`, `Kind`, `Charismatic`, `GoodCook`, `Ambitious`, `Shy`, `Bold`, `BlondHair`, `BrownHair`, `BlackHair`, `RedHair`, `GrayHair`, `BrightHair`, `BlueEyes`, `GreenEyes`, `BrownEyes`, `GrayEyes`, `UnusualEyes`, `Beard`, `Glasses`, `Jewelry`, `Makeup`, `FormalWear`, `Musical`, `Nature`, `Neat`, `Famous`, `Rich`, `Successful`, `Supernatural`, `Sloppy`, `Grumpy`.

## Lire tes réglages
Décris d'abord tes réglages dans le [fichier XML](MODDEURS.md#ajouter-des-réglages). Un fichier qui ne contient que des réglages marche aussi. Ensuite, `SettingApi` s'appelle par réflexion, sans référencer EmotionsTS3 :

```csharp
// using System; using System.Reflection;
private static object Setting(string method, params object[] args)
{
    Type api = Type.GetType("EmotionsTS3.SettingApi, EmotionsTS3");
    return api == null ? null : api.GetMethod(method).Invoke(null, args); // null: EmotionsTS3 absent ou trop ancien
}

public static bool JazzIsOn()
{
    object on = Setting("IsOn", "MonPseudo_Jazz");
    return on == null || (bool)on; // sans EmotionsTS3, la valeur d'origine
}

public static void Start()
{
    Setting("Listen", new Action<object[]>(OnSetting)); // une fois suffit
}

private static void OnSetting(object[] s)
{
    string key = (string)s[0], value = (string)s[1]; // "MonPseudo_Price", "60"
}
```

| Méthode | Ce qu'elle fait |
|---|---|
| `string Get(string key)` | La valeur : `true` ou `false`, un des `Choices`, ou un nombre avec un point. `null` si le réglage n'existe pas. |
| `bool IsOn(string key)` | Vrai si la case est cochée. |
| `float Number(string key)` | Le nombre, ou 0 si ce n'en est pas un. |
| `bool Set(string key, string value)` | Change la valeur, comme le joueur. Faux si elle n'est pas permise. |
| `void Listen(Action<object[]> heard)` | Appelle `heard` à chaque changement, avec le nom du réglage et sa nouvelle valeur. |

- Lis les valeurs une fois la partie chargée : avant, tu n'as que celles d'origine. `Listen` ne t'appelle pas au chargement.
- Quand le joueur valide plusieurs choix, ils sont tous écrits avant le premier appel.
- Une exception dans `heard` est notée dans un fichier `ScriptError_*.xml` et ne bloque rien.

## Ce qui est stable
Tu peux compter sur ces éléments :
- le format du fichier XML, balises `CustomEmotion`, `CustomMemory`, `CustomAnimation`, `CustomTaste`, `CustomSetting` et `If` comprises, son type `0x0333406C` et son groupe `0x454D4F54` ;
- les noms anglais des émotions et leurs numéros ;
- les identifiants des moodlets d'émotion ;
- `EmotionApi.NameOf` et `EmotionApi.LevelOf` ;
- les méthodes de `MemoryApi` et les noms des souvenirs ;
- les méthodes de `SettingApi` ;
- les méthodes de `TasteApi` et les noms des attirances ;
- le numéro d'une émotion ajoutée, tiré de sa `Key` et de son `Like`.

Tout le reste est interne, même les classes marquées `public` (`Store`, `SimState`, `EmotionEngine`...).

## Comment marche une émotion ajoutée
Son numéro contient trois choses : un bit qui dit « ajoutée par un mod », 25 bits tirés de sa `Key`, et 5 bits pour son modèle. Conséquences :
1. **Le format des sauvegardes ne change pas.** Le numéro va dans les mêmes champs que les 27 autres, et les parties existantes restent lisibles.
2. **Le numéro est le même partout**, quel que soit l'ordre des mods. Si deux émotions tombaient sur le même, la seconde serait refusée et signalée par `kMapReport`.
3. **Le modèle survit au retrait du mod**, puisqu'il est dans le numéro.

Dans le code, `Emotions.Base(e)` donne le modèle. Utilise-le dans chaque `switch` ou tableau indexé par émotion, et `Emotions.IsAdult(e)` pour l'âge.

Une version d'EmotionsTS3 plus ancienne ne connaît pas ces numéros : ne rouvre pas avec elle une sauvegarde qui contient une émotion ajoutée.

## Ajouter une émotion dans le code du mod
Pour une émotion au comportement inédit, il faut modifier EmotionsTS3. Son numéro doit être le suivant, 27, à la fin de l'énumération.

Obligatoire, sinon le mod plante ou affiche des clés brutes :

| Fichier | À faire |
|---|---|
| `src/EmotionCore.cs` | L'ajouter à la fin de `Emotion`, passer `Count` à 28 (32 au plus), ajouter une ligne à `sConfused` |
| `src/EmotionStyle.cs` | Ajouter sa couleur à `sColors` |
| `strings/fr.txt`, `strings/en.txt`, `strings/sp.txt` | `Name27`, `Effect27`, `Art27`, `Pie27` |
| `tools/make_icons.py` | Couleur dans `C`, dessin dans `later` |
| `tools/make_plates.py` | Rien à changer, à relancer |
| `tests/banc/Bench.cs` | Les vérifications qui comptent 26 moodlets ou 27 émotions |

Attention : `Emotions.IsAdult` ne couvre que les numéros de `FirstAdult` (16) à `LastAdult` (20). Une nouvelle émotion est donc tout public. Pour une émotion d'adulte, il faut changer cette méthode et l'ajouter à `EmotionResolver.Public`, qui protège les plus jeunes.

Facultatif, sans quoi l'émotion existe mais n'a pas d'effet particulier :

| Effet | Où |
|---|---|
| Moodlets qui la provoquent | `tools/make_map.py` |
| Influence des traits (force, durée), compétences | `TraitFactor`, `LingerFactor` et `ApplySkills` dans `src/EmotionEngine.cs` |
| Météo et saisons | `src/ClimateCore.cs` (règles), `src/Climate.cs` |
| Conséquences d'une émotion négative | `IsHeavy` dans `src/EmotionCore.cs`, `src/Hardship.cs` |
| Actions spontanées | `Choose` dans `src/Autonomy.cs` |
| Attente debout, allure dans les escaliers | `src/Attitudes.cs`, `animations/outil/attitudes.py` |
| Interactions propres, démarche | `src/Moves.cs`, et le texte `Move27` |
| Contagion, travail, valeur des œuvres | `Caught`, `WorkFactor`, `ArtBonus`, `Aura` dans `src/EmotionCore.cs` |
| Envies du moment | `Wishes.For` dans `src/Life.cs` |
| Action en solo réservée à l'émotion | `Solo` dans `src/ActionCore.cs`, `Gestures` dans `src/Actions.cs`, et les textes `Solo27`, `SoloDone27` |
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
mcs -out:t.exe tests/Tests.cs src/EmotionCore.cs src/ClimateCore.cs && mono t.exe
mcs -out:t2.exe tests/TableTests.cs src/EmotionTable.cs src/EmotionCore.cs && mono t2.exe
mcs -out:t3.exe tests/ActionTests.cs src/ActionCore.cs src/MoveCore.cs src/AloneCore.cs src/PetCore.cs src/EmotionCore.cs && mono t3.exe
mcs -out:t4.exe tests/TasteTests.cs src/TasteCore.cs src/EmotionCore.cs && mono t4.exe
mcs -out:t7.exe tests/FeudTests.cs src/FeudCore.cs src/MoveCore.cs src/EmotionCore.cs && mono t7.exe
mcs -out:t8.exe tests/GriefTests.cs src/GriefCore.cs src/EmotionCore.cs && mono t8.exe
mcs -out:t9.exe tests/GroupTests.cs src/GroupCore.cs && mono t9.exe
mcs -out:t10.exe tests/LittleTests.cs src/LittleCore.cs src/EmotionCore.cs && mono t10.exe
python3 tools/check_strings.py
```

Fichiers du dépôt et package compilé :

```bash
python3 tools/check_sources.py                              # réglages, classements, textes, version, aucun fichier d'EA (sauf le cri étouffé, voir SCREAM dans check_package.py)
python3 tools/check_package.py build/EmotionsTS3.package    # après ./build.sh
```

Banc d'essai : `tests/banc` exécute le mod avec les vraies classes du jeu, sans le jeu. Il demande aussi le paquet `libmono-cecil-private-cil`.

```bash
tests/banc/lancer.sh regles                            # le comportement du mod
tests/banc/lancer.sh rivaux                            # les rivalités, de la dispute à la paix
tests/banc/lancer.sh sauvegardes                       # une partie de chaque release se recharge
BASE=origin/main tests/banc/lancer.sh extremes         # cas absurdes : temps et mémoire comparés à main
```

GitHub lance tout cela à chaque pull request. Avant chaque release, il relance tout sauf les cas extrêmes. Une fois par semaine, il essaie les cas extrêmes en plus grand (`extremes.yml`).

**Ce que GitHub ne voit pas :** l'affichage, les menus, les animations, le chargement du package par le jeu et une vraie sauvegarde. Les durées du banc comparent deux versions, elles ne prédisent pas le jeu.

**Données sauvegardées :** ne renomme pas un champ `[Persistable]` et ne change pas l'ordre de ses énumérations. Une liste ajoutée doit être recréée dans `SimState.Repair`. Le cas `sauvegardes` le vérifie.

### Publier une version
1. Change le numéro dans `src/Log.cs`. Laisse `0.0.0.0` dans `src/AssemblyInfo.cs` : sinon, un mod compilé avec une autre version d'EmotionsTS3 fait planter le jeu au démarrage.
2. Écris `notes/<version>.md`, en anglais.
3. Fusionne dans `main`. GitHub lance les tests, crée le tag et la release, et y joint le package.

Le texte d'une release se corrige dans `notes/`, pas sur GitHub, où il serait remplacé.
