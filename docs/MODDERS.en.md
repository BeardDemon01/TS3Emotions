# Sorting your moodlets and adding emotions

*[Version française](MODDEURS.md) · [Back to the README](../README.md)*

EmotionsTS3 turns moodlets into emotions. With no other information, an unknown moodlet is sorted by its mood: positive becomes Happy, negative becomes Sad, Angry, Tense or Uncomfortable. With a small XML file, your mod picks the emotion and its strength. There is nothing to compile, and your mod does not depend on EmotionsTS3: without it, the game ignores the file.

The same file can also [add new emotions](#adding-an-emotion). To read a Sim's emotion from a script mod, see [DEVELOPERS.en.md](DEVELOPERS.en.md).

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
| `Comfort` | `true` for a small comfort (decor, meals...). Comfort alone never goes above level 1. |

With a single moodlet, a strength of 1 gives level 1, 3 gives level 2 and 6 gives level 3. Traits, habituation and other moodlets then change the result.

## The emotions
- Pleasant: `Happy`, `Confident`, `Energized`, `Flirty`, `Focused`, `Inspired`, `Playful`
- Unpleasant: `Angry`, `Bored`, `Dazed`, `Embarrassed`, `Sad`, `Scared`, `Tense`, `Uncomfortable`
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

| Tag | Content |
|---|---|
| `Key` | Its unique name, with your nickname and a `_`. **Do not change it once published**: save files depend on it. |
| `Like` | Its model: one of the 20 emotions above (not `Fine`). Do not change it either. |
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

## If two tables list the same moodlet
A table from another mod overrides the EmotionsTS3 one. Between two other mods, the one whose resource has the highest instance wins, and the report below mentions it.

## Checking in game
In `EmotionsTS3.package`, open the `EmotionsTS3.Main` resource with S3PE and set `kMapReport` to `True`. When a save loads, a notification gives the number of tables read and the rejected entries. The same report, with every rejected entry, is written to a `ScriptError_*.xml` file in the `Documents/Electronic Arts/The Sims 3` folder. Set it back to `False` afterwards.

- "Tables from other mods: 0": the resource has the wrong type or group.
- `unknown moodlet`: the name does not exist in the game, or the identifier is badly written.
- `unknown emotion`: the emotion's name is misspelled, or the mod that adds it is missing.
- `emotion ... refused`: the rest of the message says what is wrong.

## Without the Python tool
With S3PE, import the XML into your package as a resource:

| Field | Value |
|---|---|
| Type | `0x0333406C` (_XML) |
| Group | `0x454D4F54` |
| Instance | the FNV64 of a unique name, for example `MyName_MyMod` |

For a new emotion, also start with an empty `<CustomEmotion>` holding the same tags, for the same reason as the first `<Entry>`. Add your images as `0x2F7D0004` resources, group 0, with the FNV64 of their name without `.png` as instance, and put your `Key` in `Icon`.

The group is how EmotionsTS3 finds your file. Two mods with the same instance would overwrite each other, hence the unique name.
