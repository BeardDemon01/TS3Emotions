# EmotionsTS3 (beta)

*[Version française](README.fr.md)*

Emotions, memories and autonomy for The Sims 3, patch 1.67. A pure script mod: it does not replace any of the game's methods.

**[Download the latest version](https://github.com/BeardDemon01/TS3Emotions/releases)**

**This is a beta, not a stable version:** not every feature has been tried in game yet. Use a new game or a copy of your save.

## What the mod adds
- **[26 emotions](#emotions)** with three levels each, which change how Sims learn and behave, and spread through a room.
- **[Memories](#memories)** in the game's own memory book, that come back on their own as in The Sims 2, and that Sims can talk about.
- **[Turn-ons, turn-offs and orientation](#turn-ons-turn-offs-and-orientation)** for adults, chosen from icons in CAS.
- **[Desire and jealousy](#desire-and-jealousy)** between adults.
- **[Rumors, the mood at home and hidden emotions](#society)**.
- **[Dreams, wishes, artwork, work, therapy and changing traits](#inner-life)**.
- **[Actions for each emotion](#actions-and-emotions)**, and everyday activities that affect emotions.
- **[Menus](#menus)**, and an [emotion plate](#interface) under the portrait.
- **[With BetterCAS](#turn-ons-turn-offs-and-orientation)**: that mod's Sim sheet and CAS attraction buttons follow this one's orientation, automatically.
- **[Emotions, memories, animations and moodlets from other mods](#for-modders)**, without code.

In English, French and Spanish; every other language shows English.

## Documentation

| For | English | Français |
|---|---|---|
| Playing: emotion actions and activities | [ACTIONS.en.md](docs/ACTIONS.en.md) | [ACTIONS.md](docs/ACTIONS.md) |
| Sims 4 animations for your Sims (optional tool) | [ANIMATIONS.en.md](docs/ANIMATIONS.en.md) | [ANIMATIONS.md](docs/ANIMATIONS.md) |
| Sorting your mod's moodlets, adding an emotion, a memory, an animation, an attraction or settings, without code | [MODDERS.en.md](docs/MODDERS.en.md) | [MODDEURS.md](docs/MODDEURS.md) |
| Writing a script mod, or changing, building and releasing EmotionsTS3 | [DEVELOPERS.en.md](docs/DEVELOPERS.en.md) | [DEVELOPPEURS.md](docs/DEVELOPPEURS.md) |
| What is new in each version | [Releases](https://github.com/BeardDemon01/TS3Emotions/releases) | |

## Installing
Download `EmotionsTS3.package` from the [releases](https://github.com/BeardDemon01/TS3Emotions/releases) and copy it into `Documents/Electronic Arts/The Sims 3/Mods/Packages`. To update, replace the old file.

Do not go back to version 0.11.0 or older with a save made with 0.12.0 or later. Going back to 0.12.1 with a save made with 0.13 has not been tested, so keep a copy. Do not go back to 0.14.5 or older with a save that contains a memory added by another mod, or to 0.7.0 or older with one that contains an emotion added by another mod. The Proud, Nostalgic, Curious, Relieved, Guilty and Lonely emotions are unknown to versions 0.16.1 and older: do not reopen a save that contains them with those.

## Checking that it works
1. Click the emotion plate under the portrait: a window opens with their state. For an adult, choose "...'s state" first.
2. Have one Sim insult another: an "Argument" memory should appear in the memory book of whoever is in your household. The book goes from oldest to newest, so look at the last page.
3. Save and restart: the memory should still be there.

## Error log
When something goes wrong, the mod writes a `ScriptError_*.xml` file in `Documents/Electronic Arts/The Sims 3`. Only real errors are logged, in English, once each per session (five files at most). The one exception is `kMapReport`, off by default, which also writes its report there. If the game itself crashes, it leaves an `xcpt*.txt` file in the same place.

## Uninstalling
Click the game's "..." button (the one with Save and Options) > "EmotionsTS3..." > "Prepare to uninstall EmotionsTS3", accept, confirm, save, quit, then remove the package.

## Emotions
- Twenty-one emotions for everyone: Happy, Confident, Energized, Flirty, Focused, Inspired, Playful, Angry, Bored, Dazed, Embarrassed, Sad, Scared, Tense, Uncomfortable, Proud, Nostalgic, Curious, Relieved, Guilty, Lonely. Five more for adults: Hot and Bothered, In Love, Jealous, Craving Touch, Satisfied.
- Three levels each, such as Angry, Very Angry and Furious. The emotion comes from the Sim's moodlets, memories and surroundings, and fades little by little (`kHalfLifeHours`). A second emotion can mix with the first.
- Each emotion nudges some skills up or down while it lasts (`kSkillBonusPerLevel`), and gives idle Sims ideas that match it (`kNudgeChancePerLevel`, `kNudgeActiveHousehold`).
- Joy is earned (`kComfortCap`): comfort alone, such as nice decor, a meal or a good bed, leaves a Sim calm. It only adds to real joy.
- Deep sorrow lasts: while its cause is still there, calming down only takes away one level.
- Grief unfolds in stages (`kGriefStages`, `kGriefLength`): denial, anger, sadness, then peace. About six and a half days for someone close, more or less depending on traits and age. Support helps it along. Details: [ACTIONS.en.md](docs/ACTIONS.en.md#grief).
- Every Sim reacts in their own way: traits change how strong an emotion is and how long it lingers. A hot-headed Sim stays angry longer, a carefree one relaxes sooner. Children's and teens' moods change faster than elders'.
- Negative emotions have a cost (`kHardship`, and a setting in game): from level 2, anger makes Sims hungry, sadness tires them and good feelings last less long. Boredom slows learning from level 1. These effects stop once the need is a little below half.
- Strong emotions spread within a room (`kContagion`).
- Heat-of-the-moment choices at level 3 for anger, sadness, tension and embarrassment (`kChoices`, `kChoiceCooldownHours`).
- Bottled-up feelings: holding things in fills a gauge, and above 80% the Sim may snap. Sport, meditation, painting, writing and talking with a friend bring it down.

## Memories
**In the game's memory book** (`kMemoryBook`)
- What the household lives through goes into it, with a text and the emotion felt: arguments, fights, outbursts, betrayals, losses, family grudges, first kisses, first nights, weddings, births, birthdays, graduations, promotions, job losses, creations, trait changes and very strong emotions (`kStrongMemoryDays`).
- No pictures, so the save stays light. When the game makes its own memory of the moment, the mod only adds the emotion to it.
- At most 40 mod memories per Sim (`kMaxBookMemories`). Past that, the least serious one goes first: an argument before a fight.

**In the spirit of The Sims 2**
- A memory can come back on its own: the Sim talks about it to someone in the room, or thinks it over alone (`kMemoryRecall`).
- Parents, children and siblings remember the family's weddings, births, graduations and job losses (`kFamilyNews`).
- Good and bad memories together give a light background mood (`kMemoryMood`).
- Places and people bring memories back, and strong ones have an anniversary (`kDaysPerYear`).
- The rest of the town remembers too: at most 8 memories for a Sim you have never played (`kMaxTownMemories`).

**Interactions tied to memories** (`kMemoryTalks`)
- Click another Sim > "Memories...": apologize for a fight, confront someone about a betrayal, open up about a loss, reminisce about a wedding, congratulate a graduate... At most three choices, the most serious first.
- An argument, a fight or a betrayal can be told to someone else. They take sides, and may spread the story.

Every memory and its interactions: [ACTIONS.en.md](docs/ACTIONS.en.md#interactions-tied-to-memories).

## Society
- Rumors (`kRumors`): witnesses talk, mostly while gossiping, and the story fades or gets worse.
- The mood at home (`kHomeMood`), from icy to radiant.
- Hidden emotions (`kHiddenEmotions`): hovering over a Sim shows "Marc seems angry" (`kHoverHints`). The better the relationship, the more accurate it is.
- Weather (`kWeather`, needs the Seasons expansion): rain that lasts more than six hours (`kLongRainHours`) weighs a little on Sims, the first snow of the year cheers them up for a day, and a clear summer night does good to those who are outside. Traits matter: Sims who love the cold enjoy the snow more, and rain does not bother a gardener.
- A living town (`kTownSimsPerTick`): the rest of the town is updated in turns.
- Rivalries (`kFeuds`): two Sims who keep arguing become rivals. They avoid each other, and it takes a [real gesture](docs/ACTIONS.en.md#rivalries-and-truces) to make up.

## Turn-ons, turn-offs and orientation
Only for young adults and older, and never between blood relatives.

**Turn on, turn off** (`kAttraction`): up to four things a Sim likes and two that put them off, from 38 criteria in five categories. Other mods can add more.

**Teens** also have an orientation and turn-ons, limited to character and talents (nothing physical). With no choice from you, they find out who they like through crushes between teens, shown in their state (`kTeenDiscovery`). Crushes create no desire and no romantic action.

| Category | Criteria |
|---|---|
| Hair | blond, brown, black, red, gray or white, brightly colored |
| Eyes | blue, green, brown, gray, unusual |
| Appearance | athletic, curvy or slender build, beard, glasses, jewelry, makeup, formal wear, supernatural |
| Personality | humor, bad streak, kindness, ambition, shyness, boldness in love, tidiness, sloppiness, grumpiness |
| Talents and life | brains, art, charisma, cooking, music, love of nature, fame, wealth, career success |

- Drawn at random for each Sim (three or four turn-ons, one or two turn-offs), or chosen by you. A square can stay empty, and the die draws random tastes again.
- Each matching taste counts a little less than the one before. A Sim is never randomly put off by someone's looks.

**Orientation**
- Attracted to men, women, both, nobody, or let the game decide. Desire and love, asexual or aromantic.
- It comes before tastes, your choice always wins, and autonomous Sims follow it. An advance outside a Sim's orientation never causes a hostile reaction from the mod.

**Where to choose**
- In CAS: the fourth tab of the Personality panel, the magnet (`kCasButton`, `kCasButtonOffsetX`, `kCasButtonOffsetY`). Click a square under Turn on, Turn off or Orientation, then an icon. The five categories are icons too, and every choice has its name under it.
- Also in CAS: the "..." button.
- In game: the emotion plate > "Attraction and Orientation" shows the choices, without changing them.

**"Attraction..." conversations** (`kTasteTalks`): ask what they like, admit a weakness, confess an attraction, talk about their orientation.

**With BetterCAS**: if [BetterCAS](https://github.com/SulSulJB/BetterCAS) is installed, this mod adapts to it by itself at startup (`BetterCas.cs`): its Sim sheet ("Sim Identity"), its CAS attraction buttons and the romantic drift follow your orientation, including nobody, asexual and aromantic. In CAS, two rows are added under BetterCAS's "Attraction" row for the choices its three buttons cannot show (nobody, let the game decide, and the way of loving), so everything is chosen in that one place. A click in its CAS writes into both mods, so removing either one keeps the choice. Without BetterCAS, nothing changes.

## Desire and jealousy
Between the same adults, for the emotions Hot and Bothered, In Love, Jealous, Craving Touch and Satisfied. Children and teens keep the all-ages emotions.
- Built-up desire (`kLibido`): it rises as the days go by, and the night can be steamy, pleasant or disappointing.
- Jealousy (`kJealousy`): a doubt, then a question, then a scene, justified or not.

## Inner life
- Emotional artwork (`kAuras`): a painting made at level 2 or above gets a title, changes in value and passes on its emotion.
- Portraits and paintings that bring someone back to mind (`kKeepsakes`): selling them is a relief or a regret.
- Work and school (`kWork`), passing wishes (`kWishes`, `kWishReward`), dreams (`kDreamChance`).
- An offer to change a trait after repeated events (`kEvolution`), and family grudges (`kGrudges`).
- Other Sims react according to their personality (`kNpcReactions`).
- A life timeline, several interactions between Sims based on their mood (`kMoves`), sitting or eating as a group when several Sims talk together (`kGroupActions`), private time under the covers for an adult without a partner (`kPrivateTime`), and therapy at the hospital (`kTherapy`, `kTherapyCost`).
- Parent-child bonds with mixed feelings, and a teen crisis (`kFamilyBonds`, `kTeenCrisis`, `kCrisisChance`).
- Simple emotions for babies and toddlers, which also affect their parents (`kLittleOnes`).
- Character of toddlers, children and teens in five values, and occasional questions for the parent (`kGrowth`, `kQuestionDays`).
- Dogs and cats comfort a sad Sim they love, and hide when someone shouts (`kPets`, needs Pets).
- Walk styles, posture on straight stairs and standing idles for nine emotions, from level 2 (`kWalkStyles`); pace of the sad walk (`kSadPace`: 0 shuffling, 1 normal, 2 fast), and emotional deaths, off by default (`kEmotionalDeaths`).

## Actions and emotions
- Actions reserved for an emotion (`kEmotionActions`): click your own Sim. The menu is named after the current emotion, such as "Sadness...", and only appears when an action is possible. Each emotion has its own, such as screaming it out, having a good cry, clowning around or breathing deeply. A letter written in anger may be [found by someone at home](docs/ACTIONS.en.md#the-letter-that-was-found) (`kLetterChance`).
- Activities that affect emotions (`kActionEffects`): sport, music, baths, fishing, hugs, compliments... An activity first soothes what it can soothe; otherwise, it gives its own emotion.

Full list: [ACTIONS.en.md](docs/ACTIONS.en.md).

## Menus
- On your own Sim: only the menu for the current emotion ("Sadness...", "Anger..."). If there is nothing to do with that emotion, there is no menu.
- On another Sim: the emotion's actions are in the game's own categories (Friendly, Funny, Romantic, Mean), with a corner in its color. There is also "Memories...", only if the two have a memory to talk about; "Attraction...", only between adults who have something to say about it.
- The Sim's state: click the emotion plate under the portrait to open a window with the emotion, its cause, rumours and the life timeline. For an adult, it also offers their turn-ons and orientation.
- Memories: in the game's memory book.
- The game's "..." button > "EmotionsTS3...": a window to choose the [pace of emotions](#settings), stop or resume the mod's memories in the book (you choose whether to erase the ones already written), turn off the cost of negative emotions, prepare to uninstall, or turn the mod back on. If other mods extend this one, the arrows at the bottom lead to their settings. Nothing changes until you click the check mark.
- In CAS, the same button opens the Sim's attraction and orientation.

## Interface
A plate built into the panel, under the portrait, which moves up along with the sun and moon. A glow behind the portrait (`kHalo`), the plumbob (`kTintPlumbBob`) and the background of the household portraits (`kTintHousehold`) in the color of each Sim's emotion. A corner of the same color on emotion actions in the interaction menu (`kActionCorners`). A mood bar in the same color, whose tooltip separates the emotion from well-being and needs (`kMoodTooltip`). Icons for each emotion and level. Notifications for the big moments (`kNotifications`, `kNotificationPortraits`). Settings: `kShowBanner`, `kLiftPortrait`, `kPlateWidth`, `kPlateHeight`, `kTintMoodBar`, `kBannerOffsetX`, `kBannerOffsetY`, `kHaloOffsetX`, `kHaloOffsetY`, `kCornerOffsetX`, `kCornerOffsetY`.

**With Tiny UI Fix**: if [Tiny UI Fix](https://github.com/just-harry/tiny-ui-fix-for-ts3) enlarges the interface, this mod's windows, plate, glow and corners follow its scale by themselves (`UiScale.cs`). Without it, nothing changes. Coming from version 0.19.0 or earlier with the EmotionsTS3 compatibility patch for Tiny UI Fix: run Tiny UI Fix again after updating, because its package holds an old copy of this mod that would replace the new one. That patch is no longer needed.

## Settings
**Pace of emotions**, in game: "..." button > "EmotionsTS3...". The choice is kept in the save and applies to the whole town.

| Pace | Back to happy once extreme hunger is cured |
|---|---|
| Slow | about 7 in-game hours |
| Normal (default) | about 3.5 in-game hours |
| Fast | a little over 1 in-game hour |
| Immediate | 10 in-game minutes at most |

Emotions change more slowly than in The Sims 4 on purpose: a feeling lingers after its cause is gone, whether the need was filled by a meal or by a cheat. The pace changes how long it lingers, and how much stronger another emotion must be to take over. The times given here are for a Sim who otherwise has a real reason to be happy, for an adult without a trait that changes how long emotions last.

**Everything else**, in the file: with S3PE, open the `EmotionsTS3.Main` resource in `EmotionsTS3.package`. Every `k...` setting named here is in it, most of them with a comment in French. The pace chosen in game combines with `kHalfLifeHours` and `kSwitchMargin`. Setting `kStacking` and `kSwitchMargin` to 1 brings the mod closer to The Sims 4.

To change the texts, the moodlet table or the images, see the [developer documentation](docs/DEVELOPERS.en.md#building-testing-and-releasing).

## For modders
Another mod can sort its own moodlets, add emotions, memories, animations and attractions, and put its settings in this mod's window, without code and without touching this one: see [MODDERS.en.md](docs/MODDERS.en.md). A script mod can also read a Sim's emotion and memories, or give them a memory: see [DEVELOPERS.en.md](docs/DEVELOPERS.en.md).

## Known limits
- Ordinary gifts carry no memory: the game does not say who gave them. Only paintings count.
- Attraction choices stay in the save: a Sim exported to another game loses them.
- Pronounced walk styles require the expansion pack that contains them. Standing idles and the posture on stairs work with the base game.
- Memories made while traveling should now come home with the Sim, but this has not been tried in game yet.

## Thanks
- [TS3Renderer](https://github.com/XSauroxPlayer/TS3Renderer) by XSauroxPlayer (MIT licence), an offline replica of The Sims 3's animation engine, checked against the game. It helped us read and check the Sim animations used by the mod.
- [Tiny UI Fix](https://github.com/just-harry/tiny-ui-fix-for-ts3) by Harry Gillanders (Boost Software License 1.0), for its way of giving its scale to other mods. None of its code is included.
