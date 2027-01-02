# Sorting your moodlets, adding emotions, memories, animations, attractions and settings

*[Version française](MODDEURS.md) · [Back to the README](../README.md)*

EmotionsTS3 turns moodlets into emotions. With no other information, an unknown moodlet is sorted by its mood: positive becomes Happy (a bonus under +18 only counts as comfort), negative becomes Sad, Angry, Tense or Uncomfortable. With a small XML file, your mod picks the emotion and its strength. There is nothing to compile, and your mod does not depend on EmotionsTS3: without it, the game ignores the file.

The same file can also [add new emotions](#adding-an-emotion), [new memories](#adding-a-memory), [new animations](#adding-an-animation), [new attractions](#adding-an-attraction) and [settings for the player](#adding-settings). To read a Sim's emotion from a script mod, see [DEVELOPERS.en.md](DEVELOPERS.en.md).

## In short
1. Copy [`exemple/Exemple_Moodlets.xml`](exemple/Exemple_Moodlets.xml) and give the copy a unique name, for example `MyName_MyMod.xml`.
2. Replace the two examples with your moodlets.
3. From the repository folder, run `python3 tools/make_addon.py MyName_MyMod.xml`. The tool lists any errors (in French), then creates `MyName_MyMod.package`.
4. Ship this package with your mod, or import its resource into yours.

## The file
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
The first, empty `<Entry>` is the column template: keep it first. The game swallows the first `<Entry>`, so without it your first moodlet would be lost. Do not write short tags such as `<Weight/>` either: the game would reject the whole file. The Python tool fixes both for you.

| Tag | Content |
|---|---|
| `Moodlet` | Your moodlet's identifier, `0x...`: the value after the `=` in the `Hex` column of your moodlet file (`Name=0x...` works too). For a game moodlet, its name: `Amused`. |
| `Emotion` | One of the names below, with the same capital letter. |
| `Weight` | The strength, from 0 to 10, with a decimal point: `1.5`. Empty or 0: worked out from the moodlet's mood value. |
| `Comfort` | `true` for a small comfort (decor, meals...). Comfort alone never makes a Sim happy: it adds to a joy that has another cause. |

With a single moodlet, a strength of 1 gives level 1, 3 gives level 2 and 6 gives level 3. Traits, habituation and other moodlets then change the result.

## The emotions
- Pleasant: `Happy`, `Confident`, `Energized`, `Flirty`, `Focused`, `Inspired`, `Playful`, `Proud`, `Curious`, `Relieved`
- Unpleasant: `Angry`, `Bored`, `Dazed`, `Embarrassed`, `Sad`, `Scared`, `Tense`, `Uncomfortable`, `Guilty`, `Lonely`
- Bittersweet: `Nostalgic`
- Adults only: `Desire`, `InLove`, `Jealous`, `Craving`, `Fulfilled`. For younger Sims, the mod replaces them with an all-ages emotion, or ignores them.
- `Fine`: ignore this moodlet.

## Adding an emotion
Full example: [`exemple/Exemple_Emotion.xml`](exemple/Exemple_Emotion.xml). `tools/make_addon.py` turns it into a package, just as for a simple table.

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomEmotion>
    <Key>MyName_Nostalgic</Key>
    <Like>Sad</Like>
    <Color>C08A5B</Color>
    <Name>Nostalgic|Very nostalgic|Lost in the past</Name>
    <Name_fr>Nostalgique|Très nostalgique|Perdu dans le passé|Nostalgique|Très nostalgique|Perdue dans le passé</Name_fr>
    <Effect>Everything was sweeter back then.</Effect>
    <SkillsUp>Writing, Painting</SkillsUp>
  </CustomEmotion>
  <Entry>
    <Moodlet>Remembering</Moodlet>
    <Emotion>MyName_Nostalgic</Emotion>
    <Weight>3</Weight>
  </Entry>
</EmotionsTS3_Map>
```

The mod now has its own `Nostalgic` emotion. The one in this example stays separate, with its own key: both can exist side by side.

| Tag | Content |
|---|---|
| `Key` | Its unique name, with your nickname and a `_`. **Do not change it once published**: save files depend on it. |
| `Like` | Its model: one of the 26 emotions above (not `Fine`). Do not change it either. |
| `Color` | Its colour, `RRGGBB`. Empty: the model's. |
| `Name` | Levels 1, 2 and 3 separated by `|`. You can give six names: three masculine, then three feminine. The first one is also the name of the Sim's action menu. |
| `Effect` | The tooltip text. Empty: the model's. |
| `Art` | The subject of paintings made under this emotion. Empty: the model's. |
| `SkillsUp`, `SkillsDown` | The skills learned faster or slower, separated by commas: `Writing, Painting`. Both empty: the model's. `None`: no skill. |
| `Icon` | Leave it empty with the Python tool. Otherwise, the start of your images' names. |

**Translations.** `Name`, `Effect` and `Art` are used for every language, so write them in English. Add `_fr`, `_de`, `_pt_br`... for a given language: `<Name_fr>`.

**The model.** The new emotion has its own name, colour, icons and skills. For everything else, it behaves like its model: traits, contagion, work, wishes, interactions, [actions and activities](ACTIONS.en.md), walk style. An adult model (`Desire`, `InLove`, `Jealous`, `Craving`, `Fulfilled`) makes it adults only.

**Images.** Without images, the tool draws them from the model's, in your colour (this needs [Pillow](https://pypi.org/project/pillow/)). To supply your own, put `MyName_Nostalgic_1.png` to `_3.png` (54 × 54) and `MyName_Nostalgic_plate_1.png` to `_plate_3.png` (96 × 30) next to the XML. You can supply only some of them.

**If your mod is removed**, the save stays readable: the emotion is replaced by its model.

**Between mods.** A mod can sort its moodlets into another mod's emotion by giving its `Key`. If that other mod is missing, the entry is ignored.

## Adding a memory
Full example: [`exemple/Exemple_Souvenir.xml`](exemple/Exemple_Souvenir.xml). `tools/make_addon.py` turns it into a package.

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomMemory>
    <Key>MyName_Bet</Key>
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

| Tag | Content |
|---|---|
| `Key` | Its unique name, with your nickname and a `_`. Do not change it once published. |
| `Emotion` | The emotion it brings back: one of the 26, or an added emotion. |
| `Strength` | Its strength, from 1 to 10. Empty: 5. It fades with time. From 6 up, it has an anniversary and a line in the life timeline. The weakest go first when room runs out. |
| `Nature` | `Good`: a good memory (the default). `Painful`: a bad memory. `Grudge`: a wrong done by the other Sim, which feeds resentment. |
| `Days` | Days before the same one can happen again. Empty: 1. |
| `Moodlet` | The moodlets that leave this memory when the Sim gets them, separated by commas: a game name or `0x...`. Empty: only a script mod can give it. |
| `Title` | Its title. `%1`: the other Sim's name. |
| `Text` | Its text in the memory book. `%1`: the Sim who remembers. `%2`: the other one. |
| `TalkWith` | The choice in the "Memories..." menu to talk about it with the other Sim. `%1`: their name. Empty: no conversation. |
| `TalkAbout` | The same, to talk about it with someone close. |

**Without code.** With `Moodlet`, the memory comes by itself. It then involves no other Sim: do not use `%1` in the title, `%2` in the text, or `TalkWith`.

**With a script mod.** `MemoryApi` gives the memory at the right moment, with the other Sim. It can also read memories: see [DEVELOPERS.en.md](DEVELOPERS.en.md#connecting-to-memories).

**What the mod does next.** The memory lives like the others: the game's book, places, people and paintings that bring it back, dreams, therapy, conversations. Sims reminisce about a good memory, open up about a bad one, and confront the other Sim about a `Grudge`. It never becomes a rumour.

**Translations.** `Title`, `Text`, `TalkWith` and `TalkAbout` accept `_fr`, `_de`, `_pt_br`... as for emotions.

**Ages.** A memory carrying an adult emotion is for adults only. One carrying `Flirty` is refused for children, and between a teen and an adult.

**If your mod is removed**, the memory keeps its title and emotion, and fades with time. The conversations disappear.

## Adding an animation
When a Sim expresses their emotion with the [action reserved for it](ACTIONS.en.md), from the menu or on their own, they play a Sims 3 gesture. You can add yours, under your own names and with no limit on their number: those of several mods add up. Full example: [`exemple/Exemple_Animation.xml`](exemple/Exemple_Animation.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomAnimation>
    <Clip>a_MyName_Sigh_x</Clip>
    <Emotion>Sad, Lonely</Emotion>
  </CustomAnimation>
  <CustomAnimation>
    <Clip>c_trait_virtuoso_x</Clip>
    <Emotion>Inspired</Emotion>
    <Gender>Female</Gender>
  </CustomAnimation>
</EmotionsTS3_Map>
```

| Tag | Content |
|---|---|
| `Clip` | The animation's name. It starts with `a_` (teens and older) or `c_` (children), ends with `_x`, and only has unaccented letters, digits and `_`. Put your name in it. |
| `Emotion` | One or more emotions, separated by commas: one of the 26, or an added emotion, yours or another mod's. |
| `Gender` | `Female` or `Male` to keep it for one gender. Empty: both. |

**Your file.** Put `a_MyName_Sigh_x.clip` next to the XML: `tools/make_addon.py` adds it to the package, with the right identifier. It is the CLIP resource (`0x6B20C4F3`) as S3PE exports it, renamed. The animation plays once, standing, with a single Sim.

**A base game animation** works too, by its name and without a file, like `c_trait_virtuoso_x` above. Do not put an animation extracted from the game in your package: it belongs to EA. Animations from expansions are not found by name.

**What the mod does next.** Half of the time, it picks an added animation at random, including the ones [from The Sims 4](ANIMATIONS.en.md). Otherwise it plays a game gesture. It avoids playing the same one twice in a row. An added emotion with its own animations only plays those and its model's gestures; without any, it also uses the model's animations.

**Ages.** Children have a different skeleton, hence a separate file. A child never plays `Flirty` or an adult emotion.

**If the animation is missing or your mod is removed**, the Sim plays the game's gestures. Nothing is written to the save.

**What is not possible:** changing the animation of a [solo activity](ACTIONS.en.md), such as screaming into a pillow. The hand-held objects there are timed to the mod's own animation. Names starting with `a_EmotionsTS3_` are reserved for the mod and the Sims 4 animation tool.

## Adding an attraction
Players can pick it in CAS, as a turn on or a turn off. It then counts like the mod's own: attraction, flirting, compliments and conversations. Full example: [`exemple/Exemple_Attirances.xml`](exemple/Exemple_Attirances.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomTaste>
    <Key>MyName_Vampires</Key>
    <Category>Creatures of the night</Category>
    <Category_fr>Créatures de la nuit</Category_fr>
    <Name>vampires</Name>
    <Name_fr>les vampires</Name_fr>
    <Short>Vampires</Short>
    <Occults>Vampire</Occults>
  </CustomTaste>
  <CustomTaste>
    <Key>MyName_Handy</Key>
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

| Tag | Content |
|---|---|
| `Key` | Its unique name, with your name and a `_`. Do not change it after release: players' choices are kept under this name. |
| `Category` | One of the mod's categories: `Hair`, `Eyes`, `Look` (appearance), `Character` (personality) or `Life` (talents and life). Any other text creates your own category. |
| `Name` | Its name inside a sentence, like "vampires". |
| `Short` | Its name under the icon, about twelve letters at most. Empty: `Name`. |
| `Traits` | The game's traits, separated by commas. |
| `Skills`, `SkillLevel` | Skills, and the level needed, from 1 to 10. Empty: 5. |
| `Careers` | Jobs, like `Medical` or `Firefighter`. |
| `Occults` | `Vampire`, `Werewolf`, `Fairy`, `Witch`, `Genie`, `Mermaid`, `PlantSim`, `Ghost`, `Mummy`, `Robot`... |
| `Moodlets` | Moodlets the other Sim has right now. |
| `Random` | `Like`: can also be drawn at random as a turn on. `Off`: as a turn off. Empty: only if the player picks it. |
| `If` | Optional: a [setting](#adding-settings). |

**One condition is enough.** A Sim with the `Handy` trait, or with level 6 in `Handiness`, is a match. For something from another mod, use its `0x...` identifier instead of a name.

**A freer rule.** A script mod can decide by itself who matches, or change the attraction between two Sims: see [DEVELOPERS.en.md](DEVELOPERS.en.md#connecting-to-attraction).

**The picture.** Put `MyName_Vampires.png` (32x32) next to your XML file, and the tool adds it to the package. Without a picture, it is a heart.

**What the mod keeps to itself.**
- Teens: they get attractions added to `Character` or `Life` that rely on `Traits`, `Skills` or `Careers`, like the mod's own. These feed crushes between teens. Everything else (looks, `Occults`, new categories, flirting traits, script rules) is for adults.
- Age, family and orientation come first.
- Chance only fills empty slots, and a player's choice is never replaced.
- `Random` cannot be `Off` for looks (`Hair`, `Eyes`, `Look`) or occults (`Occults`).
- Skin color is deliberately not one of the mod's criteria. Please do not add one.

**If your mod is removed.** The slot looks empty and nothing else changes. The choice comes back with your mod, unless the player has filled the slot in the meantime.

**Versions.** EmotionsTS3 0.19.1 and older versions ignore `<CustomTaste>`.

## Adding settings
Players find them in the EmotionsTS3 window: the game's "..." button > "EmotionsTS3...", then the arrows at the bottom. Each mod has its own page, or several if it has many settings. Your mod does not need its own menu. Full example: [`exemple/Exemple_Reglages.xml`](exemple/Exemple_Reglages.xml).

```xml
<?xml version="1.0"?>
<EmotionsTS3_Map>
  <CustomSetting>
    <Key>MyName_Jazz</Key>
    <Mod>My Jazz Mod</Mod>
    <Type>Check</Type>
    <Name>Jazz makes Sims nostalgic</Name>
    <Name_fr>Le jazz rend les Sims nostalgiques</Name_fr>
    <Info>Otherwise it keeps its usual emotion.</Info>
    <Default>true</Default>
  </CustomSetting>
  <CustomSetting>
    <Key>MyName_Frequency</Key>
    <Mod>My Jazz Mod</Mod>
    <Type>Choice</Type>
    <Name>Concerts</Name>
    <Choices>Rare|Normal|Often</Choices>
    <ChoiceNames_fr>Rares|Normaux|Fréquents</ChoiceNames_fr>
    <Default>Normal</Default>
  </CustomSetting>
  <CustomSetting>
    <Key>MyName_Price</Key>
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
    <If>MyName_Jazz</If>
  </Entry>
</EmotionsTS3_Map>
```

| Tag | Content |
|---|---|
| `Key` | Its unique name, with your name and a `_`. Do not change it after release: the player's choice is kept under this name. |
| `Mod` | Your mod's name, used as the page title. Write exactly the same one in all your settings: it is what groups them. |
| `Type` | `Check`: a check box (default). `Choice`: one choice from a list. `Number`: a number, with − and + buttons. |
| `Name` | The setting's name. |
| `Info` | An explanation under the name. Optional. |
| `Default` | The original value: `true` or `false`, one of the `Choices`, or a number. Empty: `false`, the first choice, or `Min`. |
| `Choices` | For `Choice`: 2 to 8 values, separated by `|`. Do not change them after release. |
| `ChoiceNames` | The names shown, in the same order. Empty: those in `Choices`. |
| `Min`, `Max`, `Step` | For `Number`: the limits, between -100000 and 100000, and the step of the buttons. Empty `Step`: 1. |

**Without code: `If`.** Add `<If>` to an `Entry`, a `CustomMemory`, a `CustomAnimation` or a `CustomTaste`, and it only counts when the setting has that value: `MyName_Jazz` (box checked), `MyName_Jazz=false` or `MyName_Frequency=Often`. You can sort the same moodlet twice with two different `If`s. An added emotion has no `If`, because saves depend on it.

**With a script mod.** `SettingApi` reads the value and tells you when it changes: see [DEVELOPERS.en.md](DEVELOPERS.en.md#reading-your-settings).

**When the choice applies.** As soon as the player accepts. An ongoing emotion follows at the next update.

**What is kept.** Choices are in the save: each game has its own. Only those that differ from `Default` are written. If your mod is removed, its page disappears and nothing else changes; if it comes back, so do the choices. A value your mod no longer allows goes back to the original one. "Prepare to uninstall" erases them.

**Translations.** `Mod`, `Name`, `Info` and `ChoiceNames` accept `_fr`, `_de`, `_pt_br`... Put `Mod_fr` at least in your first setting.

**Limits.** 60 settings per mod. EmotionsTS3 0.18.0 and older versions ignore settings and `If`s: they then read every row, and the last one wins for a given moodlet. State the required version on your download page.

## If two tables list the same moodlet
A table from another mod overrides the EmotionsTS3 one. Between two other mods, the one whose resource has the highest instance wins, and the report below mentions it.

## Checking in game
In `EmotionsTS3.package`, open the `EmotionsTS3.Main` resource with S3PE and set `kMapReport` to `True`. When a save loads, a notification gives the number of tables read and the rejected entries. The same report, with every rejected entry, is written to a `ScriptError_*.xml` file in the `Documents/Electronic Arts/The Sims 3` folder. Set it back to `False` afterwards.

- "Tables from other mods: 0": the resource has the wrong type or group.
- `unknown moodlet`: the name does not exist in the game, or the identifier is badly written.
- `unknown emotion`: the emotion's name is misspelled, or the mod that adds it is missing.
- `emotion ... refused`, `memory ... refused`, `animation ... refused`, `attraction ... refused` or `setting ... refused`: the rest of the message says what is wrong.
- `unknown setting`: the setting named in an `<If>` does not exist, or its mod is missing. The row is ignored.
- `attraction ...: unknown name in ...`: that trait, skill or job does not exist. The other conditions still count.
- `animation ...: no such clip`: the game cannot find this animation. Check its name and identifier.

## Without the Python tool
With S3PE, import the XML into your package as a resource:

| Field | Value |
|---|---|
| Type | `0x0333406C` (_XML) |
| Group | `0x454D4F54` |
| Instance | the FNV64 of a unique name, for example `MyName_MyMod` |

For a new emotion, memory, animation, attraction or setting, also start with an empty `<CustomEmotion>`, `<CustomMemory>`, `<CustomAnimation>`, `<CustomTaste>` or `<CustomSetting>` holding the same tags, for the same reason as the first `<Entry>`. Add your images as `0x2F7D0004` resources, group 0, with the FNV64 of their name without `.png` as instance, and put your `Key` in `Icon`.

An animation is a `0x6B20C4F3` resource, group 0. Its instance is the FNV64 of its name, with the top bit set to 0. For a child, take the FNV64 of the name written with `a_` instead of `c_`, set the top bit to 0, then XOR with `0x8300000000000000`. S3PE's "FNV64 CLIP" should give the same value.

The group is how EmotionsTS3 finds your file. Two mods with the same instance would overwrite each other, hence the unique name.
