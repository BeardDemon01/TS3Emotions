# Emotion actions and activities

*[Version française](ACTIONS.md) · [Back to the README](../README.md)*

Two ways to act on emotions, added in 0.8.0. Emotions added by other mods follow the row of the emotion they are modeled on. Teens and children never have the five adult emotions (Desire, In Love, Jealous, Craving, Fulfilled).

## Actions reserved for an emotion
Click your own Sim. The menu is named after the current emotion, such as "Sadness...".

- The menu does not appear if the emotion is too weak, or if the action was used less than 12 hours ago.
- On another Sim, from level 2, the same menu offers what the emotion lets you do with them (`kMoves`).
- A Sim with nobody to turn to may also do it on their own.
- Setting: `kEmotionActions`.

### Extra animations
By default the Sim plays one of the game's gestures. A separate package can supply other animations, which the mod recognises by name. It then has an even chance of playing one of them or one of the game's gestures, at random and without repeating the last one right away. Without that package, nothing changes.

- Clip name: `a_EmotionsTS3_<Emotion>_<number>_x`, for example `a_EmotionsTS3_Sad_1_x`. Numbers start at 1, follow each other, and go up to 9.
- For one gender only: `a_EmotionsTS3_Flirty_F_1_x` (women) or `a_EmotionsTS3_Flirty_M_1_x` (men).
- The emotion uses its name in the code (`Happy`, `Sad`, `Angry`...). Resource type `0x6B20C4F3`, group 0, instance: FNV64 of the name.
- Only teens and adults play them.

| Emotion | Action | Effect on the emotion |
|---|---|---|
| Happy | Savor the Moment | Prolongs it, releases some bottled-up feelings |
| Confident | Stand Tall | Prolongs it |
| Energized | Burn Off Energy | Prolongs it, energizes the room, releases bottled-up feelings |
| Flirty | Strike a Pose | Gives confidence |
| Focused | Focus Hard | Prolongs it |
| Inspired | Chase an Idea | Prolongs it |
| Playful | Clown Around | Prolongs it, makes the room playful |
| Angry (level 2 or 3) | Scream It Out | Soothes it and releases a lot of bottled-up feelings, but makes the room tense and hurts the mood at home |
| Bored | Daydream | Soothes it and gives inspiration |
| Dazed | Come to Your Senses | Soothes it |
| Embarrassed | Laugh at Yourself | Soothes it and gives playfulness |
| Sad (level 2 or 3) | Have a Good Cry | Soothes it and releases a lot of bottled-up feelings |
| Scared | Pluck Up Courage | Soothes it and gives confidence |
| Tense | Breathe Deeply | Soothes it, releases bottled-up feelings |
| Uncomfortable | Loosen Up | Soothes it |
| Desire | Cool Off | Soothes it, but bottles up some feelings |
| In Love | Sigh with Love | Prolongs it |
| Jealous | Talk Yourself Down | Soothes it and eases the doubt, but bottles up some feelings |
| Craving | Think of Something Else | Soothes it, but bottles up some feelings |
| Fulfilled | Bask in the Glow | Prolongs it and warms the mood at home |

## Interactions tied to memories
Click another Sim. The "Memories..." menu only appears if your Sim has a memory to share with them, and shows at most three interactions, the most serious first (`kMemoryTalks`, 0 to turn them off).

| Memory | With the Sim involved | With someone close |
|---|---|---|
| Loss | - | Open Up About Losing... |
| Betrayal | Confront About the Betrayal | Open Up About the Betrayal |
| Wedding | Reminisce About the Wedding | - |
| Birth | - | Reminisce About the Birth |
| Fight | Apologize for the Fight | - |
| First night (adults) | Bring Up the First Night | - |
| First kiss | Bring Up the First Kiss | - |
| Outburst | Apologize for Snapping | - |
| Family grudge | Stand Up for the Family | - |
| Trait change | - | Share How Life Changed Them |
| Creation | - | Talk About Their Creation |
| Very strong emotion | - | Share an Intense Moment |
| Argument received | Talk the Argument Over | - |
| Argument started | Apologize for the Argument | - |
| Growing up | - | Talk About Growing Older |
| Graduation | - | Talk About Graduating |
| Promotion | - | Talk About the Promotion |
| Job loss | - | Open Up About Losing Their Job |
| A relative's wedding, birth or graduation | Congratulate them | Talk about it |
| A relative's job loss | Offer support | Share Worries About... |

- An argument, a fight or a betrayal can also be told to another Sim yours knows a little (relationship of at least 10, or same household). They side with whoever they like more. If they believe your Sim, they think less of the absent one and may repeat the story. At most once every 4 hours, three times per memory, and never twice to the same Sim. A rumor stops after four tellings (`kRumors`).
- Sims also start these conversations on their own, played or not, if free will allows it: at most once every 10 hours per Sim (`kMemoryRecall`, 0 to turn it off).
- Someone close is a Sim of the same household, or a relationship of at least 30.
- The other Sim may react badly: friendship raises the odds, and a grudge lowers those of an apology.
- The same memory can be brought up at most once a day and three times in all. Good memories, every three days with no other limit.

## Interactions about attraction
Click another Sim. The "Attraction..." menu only appears between young adults and older, and only when there is something to say (`kTasteTalks`).

| Interaction | When | Effect |
|---|---|---|
| Ask what they like | Relationship of at least 10, not family | Their tastes become known and show when you hover over them |
| Admit a weakness ("green eyes"...) | The other Sim has something yours likes | The other Sim gains confidence |
| Confess an attraction | Strong attraction, not yet a couple | Shared: love on both sides. Otherwise: slight embarrassment, no relationship loss |
| Talk about their orientation | You chose an orientation, and relationship of at least 20 or same household | Always well received; your Sim is relieved and confident |

- The two interactions in the middle respect both Sims' orientation.
- The game's ordinary flirting counts too: it works better coming from someone with a turn-on, and worse from someone with the turn-off.

## Activities that affect emotions
An activity first soothes the current emotion, if it can. Otherwise, it gives its own emotion. While the emotion's cause is still there, soothing only takes away one level.

- When a minimum time is shown, a shorter session does nothing.
- The same activity works at most once every 6 hours.
- Setting: `kActionEffects`.

| Activity | Minimum | Soothes | Otherwise gives |
|---|---|---|---|
| Working out | 30 min | Angry, Tense, Jealous, Craving | Energized |
| Meditating | 30 min | Angry, Tense, Scared, Sad, Jealous, Dazed | Focused |
| Swimming | 20 min | Tense, Angry, Bored | Energized |
| Dancing | 20 min | Sad, Bored, Tense | Playful |
| Slow dancing | - | Sad, Tense | Happy |
| Bath or shower | 8 min | Uncomfortable, Dazed, Tense, Desire | - |
| Reading | - | Bored, Tense | Focused |
| Painting | 45 min | Sad, Bored | Inspired |
| Playing an instrument | 30 min | Sad, Angry, Bored, Craving | Inspired |
| Gardening | - | Tense, Angry, Sad | Happy |
| Fishing | 45 min | Tense, Angry, Scared | Focused |
| Winning a game | - | Embarrassed, Bored | Confident |
| Losing a game | - | - | Tense |
| Burning a meal | - | - | Embarrassed |
| Repairing an object | - | Bored | Confident |
| Video or computer games | 45 min | Bored, Sad | Playful |
| Watching TV | 60 min | Bored, Tense | - |
| Stargazing | - | Tense, Scared, Bored | Inspired |
| Cleaning | - | Angry, Tense | - |
| Gaining a skill level | - | Bored, Embarrassed | Confident |
| Practicing a speech | - | Embarrassed, Scared | Confident |
| Playing with a toy | 20 min | Bored, Sad, Scared | Playful |
| Mourning a Sim | - | Sad | - |
| Receiving a friendly hug | - | Sad, Scared, Tense, Embarrassed | Happy |
| Being cheered up | - | Sad, Tense, Bored, Scared | Happy |
| Receiving a compliment | - | Embarrassed | Confident |
| Hearing a joke | - | Bored, Tense | Playful |

The exact strengths and durations are in [`src/ActionCore.cs`](../src/ActionCore.cs). To change them, see the [developer documentation](DEVELOPERS.en.md).
