# EmotionsTS3 (prototype)

*[Version française](README.fr.md)*

Emotions, memories and autonomy for The Sims 3, patch 1.67. A pure script mod: it does not replace any of the game's methods.

**[Download the latest version](https://github.com/BeardDemon01/TS3Emotions/releases)**

**This is a prototype:** not every feature has been tried in game yet. Use a new game or a copy of your save.

## Documentation

| For | English | Français |
|---|---|---|
| Playing: emotion actions and activities | [ACTIONS.en.md](docs/ACTIONS.en.md) | [ACTIONS.md](docs/ACTIONS.md) |
| Sorting your mod's moodlets or adding an emotion, without code | [MODDERS.en.md](docs/MODDERS.en.md) | [MODDEURS.md](docs/MODDEURS.md) |
| Writing a script mod, or changing, building and releasing EmotionsTS3 | [DEVELOPERS.en.md](docs/DEVELOPERS.en.md) | [DEVELOPPEURS.md](docs/DEVELOPPEURS.md) |
| What is new in each version | [Releases](https://github.com/BeardDemon01/TS3Emotions/releases) | |

## Installing
Download `EmotionsTS3.package` from the [releases](https://github.com/BeardDemon01/TS3Emotions/releases) and copy it into `Documents/Electronic Arts/The Sims 3/Mods/Packages`. To update, replace the old file.

Do not go back to version 0.7.0 or older with a save that contains an emotion added by another mod.

## Checking that it works
1. Click the emotion plate under the portrait: a window opens with their state. For an adult, choose "...'s state" first.
2. Have one Sim insult another: an "Argument" memory should appear in the memory book of whoever is in your household. The book goes from oldest to newest, so look at the last page.
3. Save and restart: the memory should still be there.

## Error log
When something goes wrong, the mod writes a `ScriptError_*.xml` file in `Documents/Electronic Arts/The Sims 3`. Only real errors are logged, in English, once each per session (five files at most). The one exception is `kMapReport`, off by default, which also writes its report there. If the game itself crashes, it leaves an `xcpt*.txt` file in the same place.

## Uninstalling
Click the game's "..." button (the one with Save and Options) > "EmotionsTS3: Prepare to Uninstall", save, quit, then remove the package.

## Drama
- Strong emotions spread within a room (`kContagion`).
- Heat-of-the-moment choices at level 3 for anger, sadness, tension and embarrassment (`kChoices`, `kChoiceCooldownHours`).
- Bottled-up feelings: holding things in fills a gauge, and above 80% the Sim may snap. Sport, meditation, painting, writing and talking with a friend bring it down.
- The game's memory book: the household's arguments, fights, betrayals, losses, grudges, first nights, creations, trait changes and very strong emotions go into it with a text and the emotion felt, without a picture so the save stays light. Memories made by the game also receive the emotion of the moment. At most 40 mod memories per Sim; past that, the least serious one goes first, an argument before a fight (`kMemoryBook`, `kMaxBookMemories`, `kStrongMemoryDays`).
- Apologies, places that bring back memories, and memory anniversaries (`kDaysPerYear`).
- In the spirit of The Sims 2: a memory can come back on its own, and the Sim talks about it to someone or thinks it over alone (`kMemoryRecall`). Growing up, graduating, being promoted or fired leaves a memory. Parents, children and siblings remember the family's weddings, births, graduations and job losses (`kFamilyNews`). Good and bad memories together give a light background mood (`kMemoryMood`). An unplayed Sim keeps at most 8 memories (`kMaxTownMemories`).

## Society
- Rumors (`kRumors`): witnesses talk, mostly while gossiping, and the story fades or gets worse.
- The mood at home (`kHomeMood`), from icy to radiant.
- Hidden emotions (`kHiddenEmotions`): hovering over a Sim shows "Marc seems angry" (`kHoverHints`). The better the relationship, the more accurate it is.
- A living town (`kTownSimsPerTick`): the rest of the town is updated in turns.

## Between adults
Only for young adults and older, in both directions, and never between blood relatives. Children and teens keep the all-ages emotions.
- Five emotions: Desire, In Love, Jealous, Craving, Fulfilled.
- Turn-ons and turn-offs (`kAttraction`): up to four things a Sim likes and two that put them off, from 38 criteria. Hair and eye color, build, beard, glasses, jewelry, outfit, personality, talents, success... Drawn at random for each Sim (three or four turn-ons, one or two turn-offs), or chosen by you; a square can stay empty. Each matching taste counts a little less than the one before. A Sim is never randomly put off by someone's looks.
- Orientation: men, women, both, nobody, or let the game decide; and desire and love, asexual or aromantic. It comes before tastes, and your choice always wins. An advance outside a Sim's orientation never causes a hostile reaction from the mod.
- Where to choose: in CAS, the fourth tab of the Personality panel, the magnet (`kCasButton`, `kCasButtonOffsetX`, `kCasButtonOffsetY`): click a square at the top, then an icon in one of the seven categories (hair, eyes, body, style, personality, talents, lifestyle). Also through the CAS "..." button; in game, the emotion plate > "Attraction and Orientation".
- "Attraction..." conversations (`kTasteTalks`): ask what they like, admit a weakness, confess an attraction, talk about their orientation.
- Built-up desire (`kLibido`): it rises as the days go by, and the night can be steamy, pleasant or disappointing.
- Jealousy (`kJealousy`): a doubt, then a question, then a scene, justified or not.

## Inner life
- Emotional artwork (`kAuras`): a painting made at level 2 or above gets a title, changes in value and passes on its emotion.
- Portraits and paintings that bring someone back to mind (`kKeepsakes`): selling them is a relief or a regret.
- Work and school (`kWork`), passing wishes (`kWishes`, `kWishReward`), dreams (`kDreamChance`).
- An offer to change a trait after repeated events (`kEvolution`), and family grudges (`kGrudges`).
- Other Sims react according to their personality (`kNpcReactions`).
- A life timeline, interactions specific to each emotion (`kMoves`) and each memory (`kMemoryTalks`), and therapy at the hospital (`kTherapy`, `kTherapyCost`).
- Walk styles (`kWalkStyles`), and emotional deaths, off by default (`kEmotionalDeaths`).

## Actions and emotions
- Actions reserved for an emotion (`kEmotionActions`): click your own Sim. The menu is named after the current emotion, such as "Sadness...", and only appears when an action is possible. Each emotion has its own, such as screaming it out, having a good cry, clowning around or breathing deeply.
- Activities that affect emotions (`kActionEffects`): sport, music, baths, fishing, hugs, compliments... An activity first soothes what it can soothe; otherwise, it gives its own emotion.

Full list: [ACTIONS.en.md](docs/ACTIONS.en.md).

## Menus
- On a Sim: only the menu for the current emotion ("Sadness...", "Anger..."). If there is nothing to do with that emotion, there is no menu.
- On another Sim: "Memories...", only if the two have a memory to talk about; "Attraction...", only between adults who have something to say about it.
- The Sim's state: click the emotion plate under the portrait to open a window with the emotion, its cause, rumours and the life timeline. For an adult, it also offers their turn-ons and orientation.
- Memories: in the game's memory book.
- The game's "..." button: stop or resume the mod's memories in the book, prepare to uninstall, or turn the mod back on.

## Interface
A plate built into the panel, under the portrait, which moves up along with the sun and moon. A mood bar in the emotion's color, whose tooltip separates the emotion from well-being and needs (`kMoodTooltip`). Icons for each emotion and level. Settings: `kShowBanner`, `kLiftPortrait`, `kPlateWidth`, `kPlateHeight`, `kTintMoodBar`, `kBannerOffsetX`, `kBannerOffsetY`.

## Settings
With S3PE, open the `EmotionsTS3.Main` resource in `EmotionsTS3.package`. Every `k...` setting named here is in it, most of them with a comment in French. Setting `kStacking` and `kSwitchMargin` to 1 brings the mod closer to The Sims 4.

To change the texts, the moodlet table or the images, see the [developer documentation](docs/DEVELOPERS.en.md#building-testing-and-releasing).

## For modders
Another mod can sort its own moodlets and add emotions, without code and without touching this one: see [MODDERS.en.md](docs/MODDERS.en.md).

## Known limits
- Ordinary gifts carry no memory: the game does not say who gave them. Only paintings count.
- Attraction choices stay in the save: a Sim exported to another game loses them.
- Pronounced walk styles require the expansion pack that contains them.
- Memories made while traveling may be lost on the way back.
