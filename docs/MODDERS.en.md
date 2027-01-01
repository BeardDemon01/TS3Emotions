# Sorting your moodlets, adding emotions and memories

*[Version française](MODDEURS.md) · [Back to the README](../README.md)*

EmotionsTS3 turns moodlets into emotions. With no other information, an unknown moodlet is sorted by its mood: positive becomes Happy (a bonus under +18 only counts as comfort), negative becomes Sad, Angry, Tense or Uncomfortable. With a small XML file, your mod picks the emotion and its strength. There is nothing to compile, and your mod does not depend on EmotionsTS3: without it, the game ignores the file.

The same file can also [add new emotions](#adding-an-emotion) and [new memories](#adding-a-memory). To read a Sim's emotion from a script mod, see [DEVELOPERS.en.md](DEVELOPERS.en.md).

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
| `Emotion` | The emotion it brings back: one of the 20, or an added emotion. |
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

## If two tables list the same moodlet
A table from another mod overrides the EmotionsTS3 one. Between two other mods, the one whose resource has the highest instance wins, and the report below mentions it.

## Checking in game
In `EmotionsTS3.package`, open the `EmotionsTS3.Main` resource with S3PE and set `kMapReport` to `True`. When a save loads, a notification gives the number of tables read and the rejected entries. The same report, with every rejected entry, is written to a `ScriptError_*.xml` file in the `Documents/Electronic Arts/The Sims 3` folder. Set it back to `False` afterwards.

- "Tables from other mods: 0": the resource has the wrong type or group.
- `unknown moodlet`: the name does not exist in the game, or the identifier is badly written.
- `unknown emotion`: the emotion's name is misspelled, or the mod that adds it is missing.
- `emotion ... refused` or `memory ... refused`: the rest of the message says what is wrong.

## Without the Python tool
With S3PE, import the XML into your package as a resource:

| Field | Value |
|---|---|
| Type | `0x0333406C` (_XML) |
| Group | `0x454D4F54` |
| Instance | the FNV64 of a unique name, for example `MyName_MyMod` |

For a new emotion or memory, also start with an empty `<CustomEmotion>` or `<CustomMemory>` holding the same tags, for the same reason as the first `<Entry>`. Add your images as `0x2F7D0004` resources, group 0, with the FNV64 of their name without `.png` as instance, and put your `Key` in `Icon`.

The group is how EmotionsTS3 finds your file. Two mods with the same instance would overwrite each other, hence the unique name.
