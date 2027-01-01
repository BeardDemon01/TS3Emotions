#!/usr/bin/env python3
"""Genere xml/EmotionsTS3_Map.xml. Format : Moodlet[:poids], * = petit confort plafonne."""
M = {
 'Happy': 'BeautifullyDecorated:1* NicelyDecorated:0.7* Decorated:0.5* Comfy:0.5* WellRested:0.7* Meal* CleanSheets* SqueakyClean* FreshClothing* VeryFreshClothing* EnjoyingMusic* BeautifulVista:1* BeautifulView:0.7* MintyBreath* Tasty* NewHouse:2 JustMarried:5 NewlyEngaged:4 WeddingDay:4 ItsABoy:5 ItsAGirl:5 ItsTwins:5 ItsTriplets:5 NewFriend:1.5 AmongFriends:1.5 CelebratedBirthday:2 HolidayCheer:2 DreamComeTrue:4 CuddleTime:2 DivineMeal:3 Pampered:2 HappilyEverAfter:4 SpreadTheHappiness:2',
 'Confident': 'IAmTheGreatest:4 Impressed:1 Victory:3 Winner:3 WonTheBrawl:4 IAmBeautiful:3 BoostedCourage:3 GotzSkillz:2 FeelingImportant:2 NailedIt:3 Celebrity:2 Flattered:2 HeroOfTheCity:5 GreatKisser:2 Praise:2 Stylin:1',
 'Energized': 'Energized:3 Pumped:4 AdrenalineRush:4 FitAtmosphere:1.5 Exhilarated:3 ExhilaratingShower:2 Buzzed:2 SugarRush:2 FullOfLife:3 WideAwake:2 GreatAdventure:3 CarbedUp:2 LiquidEnergy:3',
 'Flirty': 'Attractive:2 FirstKiss:5 GreatDate:4 WishForLove:2 RomanceUnderTheStars:3 ReceivedFlowers:3 MistletoeKiss:2 SnakeKiss:2 SecretlyAdmired:2 KissedUnderFullMoon:3',
 # Adultes seulement : chez les plus jeunes, le mod revient a Flirty.
 'Desire': 'AttractiveCompany:3 EyeCandy:2 InTheMood:4',
 'InLove': 'LoveIsInTheAir:3 FirstRomance:4 MyLove:3 ExudingLove:3',
 'Focused': 'MeditativeFocus:5 LearningQuickly:2 Educated:2 PowerStudy:3 IncreasedUnderstanding:2 StudiousStudier:3 GeniusIQ:3 Zen:2 Tranquil:2',
 'Inspired': 'Inspired:4 Eureka:4 ReadAMasterpiece:2 SawGreatPlay:2 SawGreatSymphony:2 SawGreatOpera:2 SawWonderfulBallet:2 BoundlessCreativeEnergy:4 FairyAuraEffectCreative:3 Enlightened:3 UrbanMasterpiece:3 WonderousCollection:2 WondrousView:2',
 'Playful': 'HilariousConversation:3 Amused:2 GiggleFits:4 AwesomeParty:4 DuckTimeFun:2 SuccessfulPrank:3 FeelingFestive:2 GreatBrawl:2 SummerFun:2 GentlyFloating:1.5 RaisingTheRoof:2 TheLifeOfTheParty:3 Giddy:3 SawGreatFireworksShow:2',
 'Angry': 'Offended:2 Betrayed:6 Upset:2 Cheated:3 StuffTaken:4 RudeGuest:2 RudeAwakening:2 FistsofFury:4 TrickedByAFairy:2 GotRippedOff:3 Enemy:2 PrankedNegative:2 LifesNotFair:2 DroppedIt:1 Ditched:3 DumpedByText:4 WitnessedBetrayal:4',
 'Bored': 'Bored:2 StirCrazy:3 Restless:2 AntiTV:1 PoorQualityVideo:1 ThrewLameParty:2 LaidbackLemon=Fine SawAwfulShow:1.5 SawAwfulFilm:1.5',
 'Dazed': 'Dizzy:2 BrainFreeze:2 Dazed:3 WhackedOut:3 KnockedOut:4 SuckedIntoThe4thDimension:4 Abducted:5 JuiceBuddies:1.5 BadLanding:2 FoodPoisoning:2 Fatigued:1 Exhausted:3 Sleepy:1 Tired:1',
 'Embarrassed': 'Embarrassed:3 Humiliated:5 EmbarrassedClothesHidden:2 RejectedFirstKiss:4 RejectedProposal:6 Rejected:3 RejectedByEx:3 PubliclyDisgraced:5 WalkOfShame:3 FeelingNakedOnTheInside:3 ShreddedDignity:4 FootInMouth:2 MessedUpThePunchline:2 Awkward:2 FailedToGroove:2',
 'Sad': 'HeartBroken:6 Mourning:6 LostAFriend:3 Disappointed:2 WitnessedDivorce:4 Downtrodden:3 BadDate:2 Fired:4 Failing:2 Misunderstood:2 FeelingBlue:2 MissedWedding:3 ItsJustSoTragic:3 HavingAMidlifeCrisis:2 LostTheBrawl:2 Defeat:2 WishForWorldPeace=Fine',
 'Scared': 'Scared:3 Terrified:6 Panicked:5 Fear:4 Horrified:5 Spooked:2 CreepedOut:2 CreepyGraveyard:2 Haunted:3 AfraidOfTheDark:2 Gnightmare:3 MonstersUnderTheBed:3 OnFire:8 Drowning:8 NearDeathExperience:6 ItsTheEndOfTheWorld:4 FeelingAnxious:2 SnakeBite:3',
 'Tense': 'Stressed:3 Strained:2 PentUp:2 Overworked:3 MissingWork:2 MissingAppointment:2 TooManyPeople:2 AnxiousToAdvance:1.5 Frustrated:3 StageFright:3 BabyIsComing:4 CryingBaby:2 GradesSlipping:2 FailingUniversity:3 Obsessed:2 PhoneWithdrawals:2 HungerStrike:2 Detention:2 GotInTrouble:2 Grounded:2',
 'Proud': 'ProudParent:3 ProudSibling:3 ProudGrandparent:3 Proud:3 IGraduated:4 HonorStudent:3 Valedictorian:4 WithFlyingColors:3 SchoolPride:2',
 'Nostalgic': 'GoodMemories:2 Remembering:1.5',
 'Curious': 'Intrigued:2 Fascinated:2 IntriguedByGreatLecture:2 Adventuring:2',
 'Guilty': 'CaughtCheating:3',
 'Lonely': 'Lonely:3 Desolate:4 BeingIgnored:2',
 'Uncomfortable': 'Hungry:1.5 VeryHungry:3 Starving:6 HasToPee:1 ReallyHasToPee:3 Smelly:2 Grungy:1.5 Disgusted:2 Nauseous:3 DirtySurroundings:1 FilthySurroundings:2 VileSurroundings:3 Backache:2 Sore:1.5 Soaked:1.5 Sunburnt:2 GettingChilly:1 Chilly:0.7 FoulFood:2 BadNightSleep:1.5 Singed:2 ColdShower:1.5 HeatingUp:1.5 SweatingProfusely:2 TeethChattering:2 FreezerBurn:3 Itchy:2 BeeSting:2 ToothAche:2 Pregnant:0.7',
}
T = ('  <Entry>\n    <Moodlet>%s</Moodlet>\n    <Emotion>%s</Emotion>\n    <Weight>%s</Weight>\n    <Comfort>%s</Comfort>\n  </Entry>\n')
out, seen = '<?xml version="1.0"?>\n<EmotionsTS3_Map>\n' + T % ('', '', '', ''), {}
for emo, items in M.items():
    for it in items.split():
        e = emo
        if '=' in it: it, e = it.split('=')
        comfort = it.endswith('*'); it = it.rstrip('*')
        n, _, w = it.partition(':')
        assert n not in seen, 'doublon ' + n
        seen[n] = e; out += T % (n, e, w or '0.5', 'true' if comfort else 'false')
open('xml/EmotionsTS3_Map.xml', 'w', encoding='utf-8').write(out + '</EmotionsTS3_Map>\n')
print(len(seen), 'moodlets classes')
