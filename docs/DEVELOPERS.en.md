# Extending EmotionsTS3: developer documentation

*[Version française](DEVELOPPEURS.md) · [Back to the README](../README.md)*

If you only want to sort your mod's moodlets, the [MODDERS.en.md](MODDERS.en.md) guide is enough. This page explains how the mod works, what another mod can do with it, and what is not possible yet.

**Status:** loading a table supplied by another mod has been tried in game. So has an emotion added by another mod. Removing that mod has only been checked on the test bench. Memories from other mods and `MemoryApi` have not been tried in game yet, only on the test bench. Adding animations from another mod has been tried in game. Settings and attractions from other mods, `SettingApi` and `TasteApi` have not been yet, only on the test bench. The C# examples compile against the game's DLLs.

## What another mod can do

| Need | Possible? | How |
|---|---|---|
| Choose the emotion of its own moodlets | Yes | XML file, [MODDERS.en.md](MODDERS.en.md) |
| Change the emotion of a game moodlet | Yes | Same file, with the moodlet's name |
| Have a moodlet ignored | Yes | Same file, emotion `Fine` |
| Trigger an emotion in a Sim | Yes | Give the Sim a sorted moodlet |
| Know which emotion a Sim feels | Yes | Look for the emotion moodlet, see below |
| Know an emotion's level | Yes | `EmotionApi`, see below |
| Know an emotion's cause | Not in a stable way | Internal classes, they may change |
| **Add a memory** | **Yes** | Same file, [MODDERS.en.md](MODDERS.en.md#adding-a-memory), then a moodlet or `MemoryApi` |
| Read a Sim's memories, or be told about a new one | Yes | `MemoryApi`, [see below](#connecting-to-memories) |
| **Add an emotion animation** | **Yes** | Same file, [MODDERS.en.md](MODDERS.en.md#adding-an-animation) |
| **Add attractions, or change how they are worked out** | **Yes** | Same file, [MODDERS.en.md](MODDERS.en.md#adding-an-attraction), then [`TasteApi`](#connecting-to-attraction) |
| **Add settings to the mod's window** | **Yes** | Same file, [MODDERS.en.md](MODDERS.en.md#adding-settings), then `If` or `SettingApi` |
| Change or erase EmotionsTS3's own memories | No | |
| **Add a new emotion** | **Yes** | Same file, [MODDERS.en.md](MODDERS.en.md#adding-an-emotion) |
| Give a new emotion a brand new behaviour | No | It follows its model; EmotionsTS3 itself must be changed |
| Change one of the mod's 27 emotions | No | EmotionsTS3 itself must be changed |

## How an emotion is worked out
1. `EmotionMap` turns each of the Sim's moodlets into a `Contribution`: an emotion, a weight, and whether it is a small comfort.
2. Habituation lowers the weight of moodlets received too often.
3. The mod adds its own contributions: memories, contagion, rumours, home, works of art, desire, [actions and activities](ACTIONS.en.md).
4. For younger Sims, adult emotions become all-ages ones or disappear. Traits then change the weights.
5. `EmotionResolver` adds everything up and picks one emotion, with a level from 1 to 3. The current emotion has an advantage, to avoid constant switching.
6. `EmotionEngine` shows the emotion moodlet and applies the skill bonuses.

The active household and Sims on the same lot are updated every ten game minutes. The rest of the town takes turns, so an emotion may appear with a delay.

## Reading a Sim's emotion
Each displayed emotion is a real game moodlet. Its identifier is `0x7E3A51C0D4F20000` plus the emotion's number, so your mod does not need to reference EmotionsTS3:

```csharp
private const ulong kEmotionBase = 0x7E3A51C0D4F20000;

// 0 = fine, asleep, or EmotionsTS3 not installed.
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

| No. | Emotion | No. | Emotion | No. | Emotion |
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

These numbers are written in save files, so they will not change. Emotions 16 to 20 are reserved for young adults and older.

- An emotion added by a mod uses its model's moodlet, so this method returns the model's number.
- Never add or remove these moodlets yourself: the next update would replace them. To trigger an emotion, use a sorted moodlet.
- Do not use an identifier from this range for your own moodlets.

### With added emotions and the level
`EmotionApi` knows every emotion. `NameOf(sim)` returns its name, such as `Sad` or `MyName_Nostalgic`, and `LevelOf(sim)` the level from 0 to 3. Call it through reflection, without referencing EmotionsTS3:

```csharp
// using System; using System.Reflection;
public static string EmotionNameOf(Sim sim)
{
    Type api = Type.GetType("EmotionsTS3.EmotionApi, EmotionsTS3");
    if (api == null) return "Fine"; // EmotionsTS3 not installed
    return (string)api.GetMethod("NameOf").Invoke(null, new object[] { sim });
}
```

## Triggering an emotion
Sort your moodlet in the XML file, then give it to the Sim as usual:

```csharp
sim.BuffManager.AddElement((BuffNames)0x1234567890ABCDEF, Origin.None);
```

The emotion follows at the next update. It is not guaranteed: a stronger moodlet, a trait or habituation may win. Without EmotionsTS3, your moodlet keeps its normal effect.

## Connecting to memories
First describe your memory in the [XML file](MODDERS.en.md#adding-a-memory). Then call `MemoryApi` through reflection, without referencing EmotionsTS3:

```csharp
// using System; using System.Reflection;
private static object Memory(string method, params object[] args)
{
    Type api = Type.GetType("EmotionsTS3.MemoryApi, EmotionsTS3");
    return api == null ? null : api.GetMethod(method).Invoke(null, args); // null: EmotionsTS3 not installed
}

public static void Example(Sim sim, Sim winner)
{
    Memory("Add", sim, "MyName_Bet", winner);
    Memory("Listen", new Action<object[]>(OnMemory)); // once per world load is enough
}

private static void OnMemory(object[] m)
{
    Sim sim = (Sim)m[0];
    string key = (string)m[1];      // "Fight", "MyName_Bet"...
    ulong otherId = (ulong)m[2];    // SimDescriptionId, 0 = nobody
    string otherName = (string)m[3];
}
```

| Method | What it does |
|---|---|
| `bool Add(Sim sim, string key, Sim other)` | Gives your memory to `sim`, about `other` or nobody (`null`). |
| `bool AddNamed(Sim sim, string key, string name)` | The same, about something other than a Sim, such as a place. `name` replaces `%1` in the title. |
| `string[] KeysOf(Sim sim)` | All their memories, oldest first, including EmotionsTS3's own. |
| `float StrengthOf(Sim sim, string key, Sim other)` | Current strength, from 0 (none) to 10. `null` for `key` or `other`: any. |
| `int Forget(Sim sim, string key, Sim other)` | Erases memories added by a mod, and their page in the book. Returns how many. |
| `void Listen(Action<object[]> heard)` | Calls `heard` for every new memory, with the four values of the example. |

- `Add` and `AddNamed` write the memory at the next game minute, so you can call them in the middle of an interaction.
- They return false if the memory is unknown, too recent (`Days`) or not allowed at this age, and if the Sim has no emotions (pet, toddler...).
- Only memories described in XML can be given, not `Fight` or `Marriage`.
- A Sim keeps at most 20 memories, or 8 if never played, so yours may be dropped.
- Names of EmotionsTS3's own memories: `Dispute`, `Fight`, `Betrayal`, `FirstKiss`, `FirstNight`, `Marriage`, `Birth`, `Death`, `FamilyGrudge`, `GrewUp`, `Graduated`, `Promoted`, `Fired`, `FamilyMarriage`, `FamilyBirth`, `FamilyGraduate`, `FamilyFired`.

An older version does not know these memories: do not reopen with it a save that contains some.

## Connecting to attraction
First describe your attraction in the [XML file](MODDERS.en.md#adding-an-attraction), even without a condition. Then call `TasteApi` through reflection:

```csharp
// using System; using Sims3.Gameplay.Actors;
public static void Start()
{
    Type api = Type.GetType("EmotionsTS3.TasteApi, EmotionsTS3");
    if (api == null) return; // EmotionsTS3 missing or too old
    api.GetMethod("Test").Invoke(null, new object[] { "MyName_Vampires", new Predicate<Sim>(IsNightOwl) });
    api.GetMethod("Adjust").Invoke(null, new object[] { new Converter<Sim[], float>(SameHousehold) });
}

// adds to the XML conditions
private static bool IsNightOwl(Sim sim) { return sim.TraitManager.HasElement(Sims3.Gameplay.ActorSystems.TraitNames.NightOwlTrait); }

// { the one looking, the other }: points to add or remove
private static float SameHousehold(Sim[] pair) { return pair[0].Household == pair[1].Household ? 10f : 0f; }
```

| Method | What it does |
|---|---|
| `bool Test(string key, Predicate<Sim> test)` | `test` says whether a Sim matches your attraction. One per attraction, the last one counts; `null` removes it. False if the name is malformed. |
| `void Adjust(Converter<Sim[], float> rule)` | Adds or removes attraction points between two Sims. All rules together count for 30 points at most, either way. |
| `float Attraction(Sim who, Sim other)` | What `who` feels for `other`, from 0 to 100. From 60 on, it is desire. The reverse can be very different. |
| `string[] LikesOf(Sim sim)` | Their turn ons. |
| `string[] TurnOffsOf(Sim sim)` | Their turn offs. |
| `bool Matches(Sim sim, string key)` | True if this Sim matches that attraction. |

- Adults only: with a younger Sim, the lists are empty, attraction is 0, and your rules are not called.
- Your rules are only called when age, family and orientation already allow it. They cannot override them.
- Attraction is remembered for one in-game hour: a change can take that long to show.
- `Test` and `Adjust` are called often: keep them short. An exception is logged to a `ScriptError_*.xml` file and blocks nothing.
- Call them once, when your mod starts. Nothing about them is written to the save.
- Names of the mod's own attractions: `Fit`, `Curvy`, `Slim`, `Funny`, `Smart`, `Artistic`, `BadStreak`, `Kind`, `Charismatic`, `GoodCook`, `Ambitious`, `Shy`, `Bold`, `BlondHair`, `BrownHair`, `BlackHair`, `RedHair`, `GrayHair`, `BrightHair`, `BlueEyes`, `GreenEyes`, `BrownEyes`, `GrayEyes`, `UnusualEyes`, `Beard`, `Glasses`, `Jewelry`, `Makeup`, `FormalWear`, `Musical`, `Nature`, `Neat`, `Famous`, `Rich`, `Successful`, `Supernatural`, `Sloppy`, `Grumpy`.

## Reading your settings
First describe your settings in the [XML file](MODDERS.en.md#adding-settings). A file with nothing but settings works too. Then call `SettingApi` through reflection, without referencing EmotionsTS3:

```csharp
// using System; using System.Reflection;
private static object Setting(string method, params object[] args)
{
    Type api = Type.GetType("EmotionsTS3.SettingApi, EmotionsTS3");
    return api == null ? null : api.GetMethod(method).Invoke(null, args); // null: EmotionsTS3 missing or too old
}

public static bool JazzIsOn()
{
    object on = Setting("IsOn", "MyName_Jazz");
    return on == null || (bool)on; // without EmotionsTS3, the original value
}

public static void Start()
{
    Setting("Listen", new Action<object[]>(OnSetting)); // once is enough
}

private static void OnSetting(object[] s)
{
    string key = (string)s[0], value = (string)s[1]; // "MyName_Price", "60"
}
```

| Method | What it does |
|---|---|
| `string Get(string key)` | The value: `true` or `false`, one of the `Choices`, or a number with a decimal point. `null` if the setting does not exist. |
| `bool IsOn(string key)` | True if the box is checked. |
| `float Number(string key)` | The number, or 0 if it is not one. |
| `bool Set(string key, string value)` | Changes the value, as the player would. False if it is not allowed. |
| `void Listen(Action<object[]> heard)` | Calls `heard` on every change, with the setting's name and its new value. |

- Read values once the save has loaded: before that, you only get the original ones. `Listen` does not call you on loading.
- When the player accepts several choices, all of them are written before the first call.
- An exception in `heard` is logged to a `ScriptError_*.xml` file and blocks nothing.

## What is stable
You can rely on:
- the XML file format, including the `CustomEmotion`, `CustomMemory`, `CustomAnimation`, `CustomTaste`, `CustomSetting` and `If` tags, its type `0x0333406C` and its group `0x454D4F54`;
- the emotions' English names and numbers;
- the emotion moodlets' identifiers;
- `EmotionApi.NameOf` and `EmotionApi.LevelOf`;
- the methods of `MemoryApi` and the names of the memories;
- the methods of `SettingApi`;
- the methods of `TasteApi` and the names of the attractions;
- an added emotion's number, derived from its `Key` and `Like`.

Everything else is internal, even classes marked `public` (`Store`, `SimState`, `EmotionEngine`...).

## How an added emotion works
Its number holds three things: one bit meaning "added by a mod", 25 bits derived from its `Key`, and 5 bits for its model. As a result:
1. **The save format does not change.** The number goes in the same fields as the other 27, and existing saves stay readable.
2. **The number is the same everywhere**, whatever the order of the mods. If two emotions landed on the same one, the second would be refused and reported by `kMapReport`.
3. **The model survives the mod's removal**, since it is in the number.

In the code, `Emotions.Base(e)` gives the model. Use it in every `switch` or array indexed by emotion, and `Emotions.IsAdult(e)` for age.

An older version of EmotionsTS3 does not know these numbers: do not reopen with it a save that contains an added emotion.

## Adding an emotion in the mod's own code
An emotion with a brand new behaviour means changing EmotionsTS3. Its number must be the next one, 27, at the end of the enumeration.

Required, otherwise the mod crashes or shows raw keys:

| File | What to do |
|---|---|
| `src/EmotionCore.cs` | Add it at the end of `Emotion`, change `Count` to 28 (32 at most), add a row to `sConfused` |
| `src/EmotionStyle.cs` | Add its colour to `sColors` |
| `strings/fr.txt`, `strings/en.txt`, `strings/sp.txt`| `Name27`, `Effect27`, `Art27`, `Pie27` |
| `tools/make_icons.py` | Colour in `C`, drawing in `later` |
| `tools/make_plates.py` | Nothing to change, just run it again |
| `tests/banc/Bench.cs` | The checks that count 26 moodlets or 27 emotions |

Careful: `Emotions.IsAdult` only covers numbers `FirstAdult` (16) to `LastAdult` (20). A new emotion is therefore for all ages. For an adult emotion, change that method and add it to `EmotionResolver.Public`, which protects younger Sims.

Optional, without which the emotion exists but has no particular effect:

| Effect | Where |
|---|---|
| Moodlets that cause it | `tools/make_map.py` |
| Influence of traits (strength, duration), skills | `TraitFactor`, `LingerFactor` and `ApplySkills` in `src/EmotionEngine.cs` |
| Weather and seasons | `src/ClimateCore.cs` (rules), `src/Climate.cs` |
| Cost of a negative emotion | `IsHeavy` in `src/EmotionCore.cs`, `src/Hardship.cs` |
| Spontaneous actions | `Choose` in `src/Autonomy.cs` |
| Standing idle, posture on stairs | `src/Attitudes.cs`, `animations/outil/attitudes.py` |
| Own interactions, walk style | `src/Moves.cs`, and the `Move27` text |
| Contagion, work, value of works of art | `Caught`, `WorkFactor`, `ArtBonus`, `Aura` in `src/EmotionCore.cs` |
| Wishes | `Wishes.For` in `src/Life.cs` |
| Solo action reserved for the emotion | `Solo` in `src/ActionCore.cs`, `Gestures` in `src/Actions.cs`, and the texts `Solo27`, `SoloDone27` |
| Activities that give or soothe it | `sRules` in `src/ActionCore.cs` |
| Home mood | `HomeMood.Radiate` in `src/Society.cs` |

A save made with this emotion must not be opened again with a version of the mod that does not know it.

## Building, testing and releasing
### Building
`./build.sh` (Mono and Python 3) produces `build/EmotionsTS3.package`. The first time, it downloads the game's DLLs into `build/dll` from the public [NRaas](https://github.com/Chain-Reaction/NRaas) repository, where their private members were made public, and checks their hashes. To use your own: `./build.sh <folder>`. DLLs extracted straight from the game are not enough. They belong to EA: do not add them to the repository.

GitHub also builds the package for every pull request and every update of `main`: download it from the Actions tab, at the bottom of the "Package" run's page.

### Where to change what

| What | Where |
|---|---|
| Default settings | `xml/EmotionsTS3.Main.xml` |
| Texts | `strings/fr.txt`, `strings/en.txt` and `strings/sp.txt`. English is used for every other language; to add one, see `tools/make_package.py` |
| Moodlet table | `tools/make_map.py`, then run it again. Another mod's moodlet can be added by its `0x...` identifier |
| Actions and activities | `src/ActionCore.cs`, then both [ACTIONS.en.md](ACTIONS.en.md) and [ACTIONS.md](ACTIONS.md) |
| Icons and plates | `tools/make_icons.py`, then `tools/make_plates.py` (with Pillow) |
| Attraction icons | `tools/make_taste_icons.py` (with Pillow and the Noto Color Emoji font, OFL license) |

### Testing
Emotion calculation, tables, actions, attraction, then French and English texts:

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

Repository files and built package:

```bash
python3 tools/check_sources.py                              # settings, tables, texts, version, no EA files (except the muffled scream, see SCREAM in check_package.py)
python3 tools/check_package.py build/EmotionsTS3.package    # after ./build.sh
```

Test bench: `tests/banc` runs the mod with the game's real classes, without the game. It also needs the `libmono-cecil-private-cil` package.

```bash
tests/banc/lancer.sh regles                            # how the mod behaves
tests/banc/lancer.sh rivaux                            # rivalries, from argument to peace
tests/banc/lancer.sh sauvegardes                       # a game from every release loads again
BASE=origin/main tests/banc/lancer.sh extremes         # absurd cases: time and memory compared with main
```

GitHub runs all of this on every pull request. Before every release, it runs everything again except the extreme cases. Once a week, it tries the extreme cases at a larger size (`extremes.yml`).

**What GitHub cannot see:** the display, menus, animations, the game loading the package, and a real save. Bench timings compare two versions, they do not predict the game.

**Saved data:** do not rename a `[Persistable]` field or change the order of its enumerations. A list you add must be recreated in `SimState.Repair`. The `sauvegardes` case checks this.

### Releasing a version
1. Change the number in `src/Log.cs`. Leave `0.0.0.0` in `src/AssemblyInfo.cs`: otherwise, a mod compiled against another version of EmotionsTS3 crashes the game at startup.
2. Write `notes/<version>.md`, in English.
3. Merge into `main`. GitHub runs the tests, creates the tag and the release, and attaches the package.

Correct a release's text in `notes/`, not on GitHub, where it would be replaced.
