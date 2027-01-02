# Emotion actions and activities

*[Version française](ACTIONS.md) · [Back to the README](../README.md)*

Two ways to act on emotions, added in 0.8.0. Emotions added by other mods follow the row of the emotion they are modeled on. Teens and children never have the five adult emotions (Desire, In Love, Jealous, Craving, Fulfilled).

## Actions reserved for an emotion
Click your own Sim. The menu is named after the current emotion, such as "Sadness...".

- The menu does not appear if the emotion is too weak, or if the action was used less than 12 hours ago.
- On another Sim, [what the emotion lets you do with them](#interactions-based-on-mood) is sorted into the game's own categories.
- A Sim with nobody to turn to may also do it on their own.
- Setting: `kEmotionActions`.

### Extra animations
By default the Sim plays one of the game's gestures. Another mod can add its own animations, for children too: see [MODDERS.en.md](MODDERS.en.md#adding-an-animation). The mod then has an even chance of playing one of them or one of the game's gestures, at random and without repeating the last one right away. With no added animation, nothing changes.

The [Sims 4 animation](ANIMATIONS.en.md) tool uses reserved names, recognised without an XML file:
- Clip name: `a_EmotionsTS3_<Emotion>_<number>_x`, for example `a_EmotionsTS3_Sad_1_x`. Numbers start at 1, follow each other, and go up to 9.
- For one gender only: `a_EmotionsTS3_Flirty_F_1_x` (women) or `a_EmotionsTS3_Flirty_M_1_x` (men).
- The emotion uses its name in the code (`Happy`, `Sad`, `Angry`...). Resource type `0x6B20C4F3`, group 0, instance: FNV64 of the name.
- Only teens and adults play these.

| Emotion | Action | Effect on the emotion |
|---|---|---|
| Happy | Savor the Moment | Prolongs it, releases some bottled-up feelings |
| Confident | Stand Tall | Prolongs it |
| Energized | Burn Off Energy | Prolongs it, energizes the room, releases bottled-up feelings |
| Flirty (young adults and older) | Strike a Pose | Gives confidence |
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
| Proud | Applaud Yourself Silently | Prolongs it |
| Nostalgic | Replay the Past | Prolongs it |
| Curious | Wonder Why | Gives inspiration |
| Relieved | Breathe Out at Last | Prolongs it, releases bottled-up feelings |
| Guilty | Promise to Do Better | Soothes it, releases some bottled-up feelings |
| Lonely | Keep Yourself Company | Soothes it |

### Solo activities
Each emotion also has one or two activities, each with its own effect and a small risk. The number is the minimum level. Each one can be used once a day (24 in-game hours), and only shows up if the Sim has what it takes nearby. Sims also do them on their own.

Activities with a clip in [`animations/`](../animations/README.md) play their own animation, made for this mod, with the game's sounds. In seventeen of them the Sim holds a real object, also made for this mod: letter, photo, notebook, ice cream tub, pillow, bubble wrap... The object disappears at the end. The sandwich is first made at a counter, with the cutting board and the game's cooking gestures. The others play the game's gestures. Children have their own animations, with child voices and objects sized for their hands.

| Emotion | Activity | Needs | If all goes well | The risk |
|---|---|---|---|---|
| Happy (1) | Sing at the Top of Your Lungs | - | Playful | 25%: Embarrassed |
| Happy (2) | List Life's Little Joys | - | Happy | 10%: Sad |
| Confident (1) | Give a Champion's Speech in the Mirror | a mirror | Energized | if someone is there: Embarrassed |
| Confident (2) | Bet Against Yourself | - | Confident | 40%: Tense |
| Energized (1) | Shadowbox an Invisible Opponent | - | Confident | if someone is there: Embarrassed |
| Energized (2) | Attempt an Absurd Record | - | Playful | 35%: Uncomfortable |
| Flirty (1) | Charm the Mirror | a mirror | Confident | if someone is there: Embarrassed |
| Focused (1) | Plan the Day to the Minute | - | Confident | 30%: Tense |
| Focused (2) | Play Chess in Your Head | - | Inspired | 30%: Dazed |
| Inspired (1) | Jot Down a Midnight Idea | night time | Focused | 30%: Dazed |
| Inspired (2) | Fix the World Out Loud | - | Confident | 25%: Tense |
| Playful (1) | Make Faces in the Mirror | a mirror | Happy | if someone is there: Embarrassed |
| Playful (2) | Dance Like Nobody's Watching | - | Energized | if someone is there: Embarrassed |
| Angry (1) | Scream Into a Pillow | a free bed, at home | soothes | 20%: Dazed |
| Angry (2) | Write a Letter That Will Never Be Sent | - | soothes, but [someone at home may find it](#the-letter-that-was-found) | 20%: Sad |
| Bored (1) | Count the Spots on the Ceiling | - | soothes, Focused | 30%: Dazed |
| Bored (1) | Invent an Impossible Sandwich | a free counter, at home (a fridge for a child) | soothes, Inspired | 35%: Uncomfortable |
| Dazed (1) | Drink a Big Glass of Ice Water | a fridge, at home | soothes, Energized | 25%: Uncomfortable |
| Dazed (2) | Walk an Imaginary Line | - | soothes, Playful | 35%: Embarrassed |
| Embarrassed (1) | Replay the Scene in the Mirror | a mirror | soothes, Confident | 30%: Embarrassed |
| Embarrassed (2) | Act Like Nothing Happened | - | soothes, Playful | 25%: Tense |
| Sad (1) | Eat Ice Cream From the Tub | a fridge, at home | soothes, Happy | 30%: Uncomfortable |
| Sad (1) | Listen to the Rain | rain (Seasons expansion) | soothes, Inspired | 25%: Sad |
| Scared (1) | Check All the Doors | a door, at home | soothes, Confident | 25%: Scared |
| Scared (1) | Tell Yourself a Funny Story | - | soothes, Playful | 30%: Tense |
| Tense (1) | Pop Bubble Wrap | - | soothes | 20%: Bored |
| Tense (2) | Sort Everything by Color | - | soothes, Focused | 25%: Angry |
| Uncomfortable (1) | Stretch Like a Cat | - | soothes, Happy | 20%: Tense |
| Uncomfortable (2) | Scold Your Shoes | - | soothes, Playful | 20%: Angry |
| Desire (1) | Splash Your Face With Cold Water | - | soothes | 20%: Uncomfortable |
| In love (1) | Write a Love Poem | - | Inspired | 30%: Embarrassed |
| In love (2) | Dance With an Imaginary Partner | - | Happy | if someone is there: Embarrassed |
| Jealous (1) | Run a Little Investigation | - | soothes | 40%: Tense |
| Jealous (2) | Tear Up an Old Photo | - | soothes, Confident | 30%: Sad |
| Craving (1) | Find Comfort in Chocolate | a fridge, at home | soothes, Happy | 30%: Uncomfortable |
| Fulfilled (1) | Share Your Bliss With the Plants | - | Happy | if someone is there: Embarrassed |
| Proud (1) | Put Achievements on the Fridge | a fridge, at home | Happy | 25%: Embarrassed |
| Proud (2) | Imagine Your Biography | - | Inspired | 30%: Dazed |
| Nostalgic (1) | Hum an Old Song | - | Happy | 25%: Sad |
| Nostalgic (1) | Make a Childhood Snack | a fridge, at home | Happy | 30%: Sad |
| Curious (1) | Watch a Bug Up Close | - | Focused | 30%: Scared |
| Curious (1) | Solve the Mystery at the Back of the Fridge | a fridge, at home | Playful | 35%: Uncomfortable |
| Relieved (1) | Do a Little Victory Dance | - | Playful | if someone is there: Embarrassed |
| Relieved (2) | Laugh at the Fright | - | Confident | 20%: Tense |
| Guilty (1) | Rehearse an Apology in the Mirror | a mirror | soothes, Confident | 30%: Tense |
| Guilty (2) | Search Your Conscience | - | soothes, Focused | 35%: Sad |
| Lonely (1) | Chat With Your Reflection | a mirror | soothes, Playful | if someone is there: Embarrassed |
| Lonely (1) | Make Up a Travel Companion | - | soothes, Happy | 30%: Sad |

- Some also change needs: ice cream fills the stomach, dancing is fun but tiring.
- If it goes wrong, the emotion is only half soothed.
- "Run a Little Investigation" calms jealousy, or feeds it.
- Flirty, Desire, In love, Jealous, Craving and Fulfilled: young adults and older only.

### The letter that was found
An angry Sim wrote a letter that will never be sent. It is meant for whoever they resent the most, or for no one. Even torn up, its pieces can be found by another Sim in the home, child or older.

- They find it at home, when they are free and the writer is not in the room, between 3 hours and 3 days later. A letter that was read again instead of soothing its writer is easier to find. An absent-minded or sloppy writer leaves it lying around, a neat or perfectionist one hides it better.
- A Sim you play asks you what to do (`kChoices`). The others follow their personality and their relationship with the writer.

| The letter is about | Choice | If the writer takes it well | If not |
|---|---|---|---|
| the one who finds it | Talk it over | both are relieved, the writer partly forgives, the relationship improves | one is sad, the other embarrassed |
| the one who finds it | Demand answers | the writer feels guilty | a real argument |
| the one who finds it | Say nothing | sad, and it all stays bottled up | - |
| someone else, or no one | Comfort the writer | the writer is relieved | the writer is embarrassed |
| someone else they know | Hand it over to that Sim | the writer resents it, and that Sim then makes their own choice | - |
| someone else, or no one | Keep the secret | a little tense | - |

- To talk, they wait until they are free and on the same lot as the other Sim, who must be awake too. After 24 hours without a chance, they keep it to themselves.
- Teens and older play an animation made for this mod: they hold the two halves together to read.
- Setting: `kLetterChance`, 4 by default. It is the chance, in percent, of finding it at each free moment (half if the letter was torn up right away). 0 so that nobody finds it.

### Extra actions for some Sims
- **Teens only:** "Daydream About a Crush", "Write in a Diary" and "Listen to Music to Calm Down", depending on the emotion.
- **Young adults and older only:** "Take Some Private Time", for a Sim with a craving (or feeling desire) and no partner. They must be at home, with a free bed in an empty room. They slip under the covers for 40 minutes, with the game's own WooHoo effect and voice, then get out of bed. The craving and the pressure drop, but if someone walks in, embarrassment follows (`kPrivateTime`).

## Proud, Nostalgic, Curious, Relieved, Guilty and Lonely
Six emotions for all ages. The choice is inspired by Lumpinou's Mood Pack (Sims 4). No text, image or code is taken from it.

| Emotion | Where it comes from |
|---|---|
| Proud | Graduating, a promotion, a relative's graduation, a skill level, a good day at work, a work of art made under a strong emotion |
| Nostalgic | A good memory at least ten days old that comes back, in thought, in a dream or where it happened. Five days are enough for an elder. Bad memories and love stories keep their own emotion |
| Curious | A fresh rumor, a discovery, an intriguing lecture, an adventure |
| Relieved | The cause of a painful emotion is gone. The Sim must have been at least "Very scared", "Very tense" or "Very guilty", or at level 3 of "Uncomfortable". Sadness brings no relief, except when [grief](#grief) reaches peace |
| Guilty | Having argued or fought with someone the Sim likes or lives with, or having cheated. It shows once the anger has passed. Mean-spirited and evil Sims feel none after an argument |
| Lonely | The game's own lack of company, or being ignored |

- "Ask for Forgiveness" only appears for a Sim who still remembers the wrong. An accepted apology, even the game's own, clears the guilt toward that Sim.
- Between a parent and their child, arguments do not give this emotion: the bond already has its own [guilt gauge](#parents-children-and-the-teen-crisis).

## Grief
When someone dies, each Sim who cared about them grieves at their own pace (`kGriefStages`, `kGriefLength`). It starts with the game's own "Mourning" moodlet, or "Heartbroken" for the partner, then goes on after that moodlet is gone.

| Stage | Emotion | For someone close |
|---|---|---|
| Denial | Dazed | 12 hours |
| Anger | Angry, with sadness underneath | 1 day |
| Sadness | Sad, lighter and lighter after the first day | 3 days |
| Peace | Relieved, then Nostalgic | 2 days |

- **Bond:** half as long for an acquaintance or a pet, a quarter longer and stronger for a partner. Close means a blood relative or a relationship of 60 or more.
- **Traits:** a hot-headed Sim stays angry twice as long and a good one half as long, a coward or a loner stays in denial longer, a neurotic or over-emotional one stays sad longer, a carefree or brave one moves on sooner. Others that count: Mean-Spirited, Evil, Grumpy, Good Sense of Humor, Family-Oriented.
- **Age:** children and teens go through it faster, elders slower.
- **What helps:** opening up about the loss or visiting the grave saves 12 hours of the current stage, a friendly hug or being cheered up saves 4, at most once every 6 hours. The game's own consoling saves 12 hours, once per loss. Peace is never cut short.
- If the Sim comes back to life, or as a ghost in a household, the grief ends with relief.
- A Sim already grieving in an older save goes on with sadness, then peace.

The exact rules are in [`src/GriefCore.cs`](../src/GriefCore.cs) and [`src/Grief.cs`](../src/Grief.cs).

## Doing things as a group
When several Sims talk together, click one of them, then **Friendly** (`kGroupActions`). Nothing is saved.

- **Sit as a Group**: everyone goes to free seats close to each other, in the same room, and keeps talking for up to two hours.
- **Eat as a Group**: everyone takes a portion from the dishes served nearby, then sits at the same table when there is room. Greyed out with no dish served.
- Not enough seats: the others stay standing nearby. Not enough portions: the others sit with the group without a plate. A message names them.
- A Sim who is asleep, on duty or busy with something urgent does not come. A Sim you do not control also refuses if they are your Sim's enemy or rival, or are furious.
- If you cancel before your Sim has settled, those still on their way stop too. After that, cancelling only concerns that Sim.

## Interactions based on mood
Click another Sim (`kMoves`). The idea comes from The Sims 4 and Lumpinou's Mood Pack. None of its text, images or code is used.

Each interaction sits in the game category that suits it, with a corner in the color of the emotion:

| Game category | What you find there |
|---|---|
| Mean | Anger (Let It All Out, Rant About Everything, Provoke) and jealous reproaches (Demand Answers, Make a Bitter Remark) |
| Funny | Whatever gets a laugh: Set Off a Laughing Fit, Tease Gently, Tell a Risky Joke, Talk Nonsense, Laugh About It Together |
| Romantic | Everything that comes from Flirty, Desire, In love, Craving and Fulfilled |
| Friendly | Everything else, including asking for forgiveness and comforting |

| Your Sim's emotion | Original (level 2) | From level 1 | Level 2 |
|---|---|---|---|
| Happy | Share the Joy | Thank for Being There | Share Good News |
| Confident | Boost Confidence | Recount Past Triumphs | Encourage to Go for It |
| Energized | Motivate | Issue a Challenge | Spread Enthusiasm |
| Flirty | Give a Smoldering Look | Pay a Charming Compliment | Joke with a Wink |
| Focused | - | Debate an Idea | Give Sound Advice |
| Inspired | Share a Wild Idea | Ask for Thoughts on an Idea | Improvise a Story |
| Playful | Set Off a Laughing Fit | Tease Gently | Tell a Risky Joke |
| Angry | Let It All Out | Rant About Everything | Provoke |
| Bored | - | Complain About Being Bored | Ask for the Latest Gossip |
| Dazed | - | Talk Nonsense | Ask What's Going On |
| Embarrassed | Admit Embarrassment | Laugh About It Together | Change the Subject |
| Sad | Cry on Their Shoulder | Talk About What's Wrong | Ask for a Hug |
| Scared | Seek Comfort | Admit Worries | Ask to Stay Close |
| Tense | Share the Stress | Complain About the Day | Ask for Advice |
| Uncomfortable | - | Complain About Discomfort | Ask for a Hand |
| Desire | Whisper Something Naughty | Admire Their Charm | Suggest Time Alone Together |
| In love | Declare Undying Love | Say "I Love You" | Dream of a Future Together |
| Jealous | Demand Answers | Ask for Reassurance | Make a Bitter Remark |
| Craving | Admit the Craving | Ask for Tenderness | Drop a Hint |
| Fulfilled | Snuggle Up | Give Tender Thanks | Share a Private Joke |
| Proud | Share the Pride | Share the Credit | Show Off an Achievement |
| Nostalgic | Talk About the Good Old Days | Ask if Paul Remembers | Admit What Is Missed From Before |
| Curious | Ask a Thousand Questions | Ask for Their Life Story | Ask a Nosy Question |
| Relieved | Fall Into Their Arms | Tell How It All Ended | Thank for the Support |
| Guilty | Admit What Weighs on the Mind | Ask About Hard Feelings. Also: Ask Paul for Forgiveness | - |
| Lonely | Ask for Some Company | Ask How Things Are Going | Suggest Spending Time Together |

If the other Sim is feeling bad and the two know each other, one interaction appears in the Friendly category:

| The other Sim's emotion | Interaction |
|---|---|
| Angry | Calm Paul Down |
| Bored | Entertain Paul |
| Dazed | Help Paul Snap Out of It |
| Embarrassed | Put Paul at Ease |
| Sad | Console Paul |
| Scared | Reassure Paul |
| Tense | Help Paul Unwind |
| Uncomfortable | Take Care of Paul |
| Guilty | Ease Paul's Conscience |
| Lonely | Keep Paul Company |

- The other Sim may take it well or badly, depending on your relationship, their mood and their personality. An angry Sim rarely enjoys a joke. Their reaction changes their emotions, your Sim's, and the relationship.
- The same interaction with the same Sim comes back after 4 hours.
- Romantic interactions stay between adults, and respect orientation and family ties. Those for jealousy target the partner.
- Sims also do this on their own, if free will allows it.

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

## Rivalries and truces
Settings: `kFeuds`, and `kPeaceGiftCost` for the price of the gift.

**Becoming rivals.** Arguments, fights and betrayals between two Sims add up, and fade when things stay calm. Several jabs in a row count as one argument. Two fights, or an argument a day for about six days, make them rivals, as long as their memories still hold a grudge. Good friends (relationship of 40 or more) get over it. A parent and their child or teen have [their own bond](#parents-children-and-the-teen-crisis) instead, and a couple never become rivals.

**Being rivals.** In the same room, both are tense, or angry if they are hot-headed, grumpy or mean-spirited. On their own, they go to another room, sometimes taunt each other, and no longer choose each other for the mod's friendly gestures. The game's own friendly chats can still happen. Click the Sim's plate to see their rivals.

**Making peace.** Click the rival. The gestures are in the game's own Friendly and Mean categories.

| Gesture | When | If it is accepted |
|---|---|---|
| Offer a truce | Rivals | Truce |
| Make a heartfelt apology | Rivals | Truce, and bad memories fade by half |
| Give a peace offering (§50) | Rivals, young adult or older | Truce. The best odds of the three, but the money is spent either way |
| Bury the hatchet | During a truce | The rivalry ends at once, and both are relieved |
| Taunt | Rivals, teen or older | Lets off some steam, and makes the other angry |

- A truce ends the rivalry after three days without an argument. One argument breaks it, and the next truce is harder to get.
- Waiting a few days, an ordinary apology, and the other Sim's good mood all help. Anger and fresh grudges hurt.
- After one gesture, the same Sim waits 12 hours before trying again with that rival.
- Kind Sims sometimes make the first move themselves. In the rest of the town, a rivalry can fade after ten quiet days. In your household, it needs a gesture.

The exact rules are in [`src/FeudCore.cs`](../src/FeudCore.cs).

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

## Babies and Toddlers
Setting: `kLittleOnes`. Their emotions show like everyone else's (plate, halo, hover), never go past level 2 and fade faster.

- **A baby** has four: happy, sad, scared, uncomfortable.
- **A toddler** has ten: the same ones, plus playful, curious, proud, angry, bored and lonely.

| What happens | What they feel |
|---|---|
| Hunger, tiredness, dirty diaper, loneliness (the game's moodlets) | Uncomfortable, sad or lonely |
| Cuddle, rocking chair | Happy |
| Toddler: tickles, tossing in the air, peekaboo | Playful |
| Toddler: chatting, toys | Curious |
| Toddler: progress in walking, talking, using the potty | Proud, and so are the parents |
| A fall | Sad |
| Shouting or a fight in the room, a big scare | Scared |
| Stolen candy | Angry, or uncomfortable for a baby |
| The mood at home and of the people around | They share a little of it |

- A moment with a grown-up clears sorrow, fear, loneliness and anger. It does not replace a bottle, a clean diaper or a nap.
- A parent in the same room shares their joy or worries about them. After three hours of distress, parents who are home and awake feel guilty.
- They have no menu, activity or animation tied to an emotion. A bottle or a diaper change only counts through the need it solves, because the game does not report it.

## Parents, Children and the Teen Crisis
The idea comes from The Sims 4 Parenthood. None of its text, images or code is used. Settings: `kFamilyBonds` for the bonds, `kTeenCrisis` and `kCrisisChance` for the crisis.

Click your parent, or your child or teen: the "Family..." menu only shows what makes sense at that moment. It also exists between a child and their parent's spouse.

**Each of them keeps their own version of the bond.** The child feels trust, resentment and guilt toward each parent. The parent feels trust, hurt, guilt and worry. These gauges mix: a Sim can love a parent and resent them, or blame them and feel guilty too. The feeling adds to their emotion when both are in the same room. Click the Sim's plate to see them.

| The parent can | The child or teen can |
|---|---|
| Encourage, say how proud they are | Confide, say thank you |
| Listen without judging, apologize | Apologize, say what hurts |
| Set a boundary, punish | Ask for attention |
| Teen: give space, give more freedom, talk about being a teen | Teen: talk back, lie, ask for more freedom |
| Make peace | Make peace, say "I love you anyway" |

- Both moods matter. An angry parent listens badly, a sad teen takes being left alone badly, and a rule goes down badly in the middle of a revolt.
- With Generations, "Punish" also applies the game's punishment. The game's own punishments and pardons affect the bonds, and so do arguments, homework done together and missed curfews.
- After three days without a good moment together, a played child feels neglected.
- Sims do some of this on their own, depending on their personality. Punishing and giving more freedom stay your choice.

**The teen crisis** lasts about eight days if nobody does anything. The lower the trust and the higher the resentment, the more likely it is to start.

| Stage | What happens | What helps |
|---|---|---|
| Brewing | Tense, bored | Listening: the crisis can still be avoided |
| Revolt | Talks back, lies, slams doors, mood swings | Giving space, listening |
| Withdrawal | Sulks, dreams of leaving | Giving space |
| Ready to ease | Wants to reach out, but doesn't dare | Making peace |

Making peace ends the crisis and strengthens the bond. If nobody makes the first move, the crisis passes, but trust drops. A new crisis waits at least a week.

**As an adult**, the way the Sim was raised (gentle, strict, attentive with boundaries, absent) leaves a light, lasting mark on some emotions, and a line in their life timeline.

### Character, point by point
Setting: `kGrowth`. A toddler, child or teen builds five values, from -100 to +100.

**The character panel** shows a gauge and an icon for each value, and the traits already earned. To open it:
- Click the young Sim, then "See Character". This works for a toddler too.
- Or click the emotion plate of an adult in the household, and pick the young Sim in the list.

The gauge starts at the bottom: it rises in green on the right, in orange on the left. Hover over it to see what moves it. Past the white mark (50), it gives a trait:

| Value | Good trait | Bad trait |
|---|---|---|
| Manners | Polished | No Filter |
| Responsibility | Dependable | Scatterbrain |
| Empathy | Big Heart | Closed Heart |
| Self-control | Cool Head | Hot Temper |
| Conflict resolution | Peacemaker | Stubborn Streak |

These traits belong to the mod. They take no slot among the game's traits. Those that hold until adulthood stay, and the adult's panel still shows them.

| Value | Goes up with | Goes down with | What it changes |
|---|---|---|---|
| Manners | Saying thanks, tidying up | Talking back, pranks | How well their words are received, confidence |
| Responsibility | Homework, chores, freedom used well | Copied homework, missed curfew, lies | Freedom is easier to get, more focus, less boredom |
| Empathy | Confiding, apologizing, making peace | Hurting others, fighting | Guilt, and the effect of other Sims' emotions |
| Self-control | Taking a breather, being listened to | Bursting out, slamming doors | Less anger and tension, fewer crises |
| Conflict resolution | Making peace, apologizing | Fighting, sulking | Talks go better, less tension, fewer crises |

- A toddler also progresses by learning to walk, talk and use the potty, and with cuddles, tickles and chats.
- The further a value is from zero, the slower it moves. It can always come back down.
- As an adult, only values at 50 or more (good or bad) keep having an effect. The strongest, from 65, can become a game trait: you accept it or not (`kEvolution`).

### Questions for the parent
Setting: `kQuestionDays`, 2 by default: about one question every two days for the whole household, 0 to turn them off. Between 7 am and 10 pm, a child or teen of the played household comes to ask their parent something. A teen can call if no parent is around. A toddler doesn't ask yet: the situation does (tantrum, sharing, drawing on the wall, bedtime...).

- There are 26 situations, with three answers each. Every answer changes points, the bond and the emotion, and counts toward the parent's style.
- No answer is simply right or wrong: saying yes makes them happy, but doesn't always teach something.
- Depending on trust, both moods and the tone you pick, an answer can be badly received. It then teaches half as much, and hurts a little.
- Some questions come from a specific moment: in the middle of a revolt, during withdrawal, or when the parent is feeling down.

There is no romance and no physical violence in these interactions. The exact rules are in [`src/FamilyCore.cs`](../src/FamilyCore.cs) and [`src/GrowthCore.cs`](../src/GrowthCore.cs).

## Dogs and cats
Setting: `kPets`. Needs the Pets expansion; without it, nothing changes. Adult dogs and cats react on their own, with the game's own gestures. There is nothing to click.

- **Comforting**: when a Sim is sad, lonely or scared at level 2 or above, a free dog or cat on the same lot can come over, if their relationship is at least 20. The emotion eases, and the two get a little closer. A teen or adult with nothing to do talks to the pet; otherwise, it stays close for a while. At most once every 4 hours per Sim and per pet.
- **Hiding**: when a Sim argues, fights or bursts out, pets in the room can run under the nearest bed or sofa. If there is none, or if the pet is outside, it is startled and runs off. At most once every 3 hours per pet.
- **Personality**: friendly, loyal or gentle pets comfort more often; independent, mean or clueless ones less. Skittish, shy or nervous pets scare more easily. Aggressive or brave ones scare less, and growl or hiss instead of hiding.
- A pet busy with something you asked for is never interrupted. With free will off for pets, they don't come to comfort or hide; they can still be startled.

The exact rules are in [`src/PetCore.cs`](../src/PetCore.cs).

## Activities that affect emotions
An activity first soothes the current emotion, if it can. Otherwise, it gives its own emotion. While the emotion's cause is still there, soothing only takes away one level.

- When a minimum time is shown, a shorter session does nothing.
- The same activity works at most once every 6 hours.
- Setting: `kActionEffects`.

| Activity | Minimum | Soothes | Otherwise gives |
|---|---|---|---|
| Working out | 30 min | Angry, Tense, Jealous, Craving | Energized |
| Meditating | 30 min | Angry, Tense, Scared, Sad, Jealous, Dazed, Guilty | Focused |
| Swimming | 20 min | Tense, Angry, Bored | Energized |
| Dancing | 20 min | Sad, Bored, Tense | Playful |
| Slow dancing | - | Sad, Tense, Lonely | Happy |
| Bath or shower | 8 min | Uncomfortable, Dazed, Tense, Desire | - |
| Reading | - | Bored, Tense | Focused |
| Painting | 45 min | Sad, Bored | Inspired |
| Playing an instrument | 30 min | Sad, Angry, Bored, Craving | Inspired |
| Gardening | - | Tense, Angry, Sad, Guilty | Happy |
| Fishing | 45 min | Tense, Angry, Scared | Focused |
| Winning a game | - | Embarrassed, Bored | Confident |
| Losing a game | - | - | Tense |
| Burning a meal | - | - | Embarrassed |
| Repairing an object | - | Bored | Confident |
| Video or computer games | 45 min | Bored, Sad | Playful |
| Watching TV | 60 min | Bored, Tense | - |
| Stargazing | - | Tense, Scared, Bored | Inspired |
| Cleaning | - | Angry, Tense, Guilty | - |
| Gaining a skill level | - | Bored, Embarrassed | Proud |
| Exploring or finding something: a rock, metal, bug or shell, a star, a tomb, a cave... | - | Bored | Curious |
| Practicing a speech | - | Embarrassed, Scared | Confident |
| Playing with a toy | 20 min | Bored, Sad, Scared | Playful |
| Mourning a Sim | - | Sad | - |
| Receiving a friendly hug | - | Sad, Scared, Tense, Embarrassed, Guilty, Lonely | Happy |
| Being cheered up | - | Sad, Tense, Bored, Scared, Guilty, Lonely | Happy |
| Receiving a compliment | - | Embarrassed | Confident |
| Hearing a joke | - | Bored, Tense, Lonely | Playful |

The exact strengths and durations are in [`src/ActionCore.cs`](../src/ActionCore.cs). To change them, see the [developer documentation](DEVELOPERS.en.md).
