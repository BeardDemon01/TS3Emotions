// Regles des activites en solo liees a l'humeur. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    public enum AlonePlace { Anywhere = 0, Mirror, Fridge, Bed, Doors, Night, Rain, Counter }
    public enum AloneNeed { None = 0, Hunger, Energy, Hygiene, Fun, Bladder }

    // Textes : Alone + Id, AloneDone + Id, AloneOops + Id.
    public class AloneRule
    {
        public int Id;
        public Emotion Mood;
        public int MinLevel;
        public AlonePlace Place;
        public string[] Gestures;               // ReactionTypes du jeu ; les deux premiers que le Sim sait jouer
        public float Calm = 1f, Pressure;       // comme SoloRule
        public Emotion Gives = Emotion.Fine;    // si tout va bien
        public Emotion Hurts = Emotion.Fine;    // si ca tourne mal
        public int Risk;                        // en %
        public bool Shy;                        // tourne mal si quelqu'un est dans la piece, pas au hasard
        public Emotion Room = Emotion.Fine;     // ce qu'en gardent les personnes presentes, si tout va bien
        public float Doubt;                     // jalousie : en moins si tout va bien, en plus sinon
        public AloneNeed Need, Cost;
        public float NeedBy, CostBy;

        public AloneRule Soothe(float calm, float pressure) { Calm = calm; Pressure = pressure; return this; }
        public AloneRule Chance(int risk, Emotion hurts) { Risk = risk; Hurts = hurts; return this; }
        public AloneRule Seen() { Shy = true; Hurts = Emotion.Embarrassed; return this; }
        public AloneRule Fill(AloneNeed need, float by) { Need = need; NeedBy = by; return this; }
        public AloneRule Spend(AloneNeed need, float by) { Cost = need; CostBy = by; return this; }

        public bool GoesWrong(bool watched, float roll) { return Shy ? watched : roll < Risk; }
    }

    public static class AloneRules
    {
        public const float Cooldown = 24f;
        public const float Weight = 1.8f, Hours = 4f;

        private static readonly List<AloneRule> sAll = new List<AloneRule>();

        private static AloneRule Add(int id, Emotion mood, int level, AlonePlace place, Emotion gives, params string[] gestures)
        {
            AloneRule r = new AloneRule();
            r.Id = id; r.Mood = mood; r.MinLevel = level; r.Place = place; r.Gives = gives; r.Gestures = gestures;
            sAll.Add(r);
            return r;
        }

        static AloneRules()
        {
            const Emotion none = Emotion.Fine;
            Add(1, Emotion.Angry, 1, AlonePlace.Bed, none, "TantrumMild", "Angry", "Annoyed").Soothe(0.5f, -25f).Chance(20, Emotion.Dazed);
            Add(2, Emotion.Angry, 2, AlonePlace.Anywhere, none, "TraitGrumpy", "Think", "Annoyed").Soothe(0.4f, -30f).Chance(20, Emotion.Sad);
            Add(3, Emotion.Sad, 1, AlonePlace.Fridge, Emotion.Happy, "RubTummy", "SmellYummy", "Smile").Soothe(0.6f, 0f).Fill(AloneNeed.Hunger, 30f).Chance(30, Emotion.Uncomfortable);
            Add(4, Emotion.Sad, 1, AlonePlace.Rain, Emotion.Inspired, "Gloomy", "Pining", "Think").Soothe(0.6f, -10f).Chance(25, Emotion.Sad);
            Add(5, Emotion.Playful, 1, AlonePlace.Mirror, Emotion.Happy, "TraitChildish", "PointLaugh", "Giggle").Fill(AloneNeed.Fun, 15f).Seen();
            Add(6, Emotion.Playful, 2, AlonePlace.Anywhere, Emotion.Energized, "Groove", "TraitPartyAnimal", "Cheer").Fill(AloneNeed.Fun, 25f).Spend(AloneNeed.Energy, 10f).Seen();
            Add(7, Emotion.Inspired, 1, AlonePlace.Night, Emotion.Focused, "TraitGenius", "Think", "Fascinated").Spend(AloneNeed.Energy, 15f).Chance(30, Emotion.Dazed);
            Add(8, Emotion.Inspired, 2, AlonePlace.Anywhere, Emotion.Confident, "TraitGenius2", "Excited", "Think").Soothe(1f, -10f).Chance(25, Emotion.Tense);
            Add(9, Emotion.Embarrassed, 1, AlonePlace.Mirror, Emotion.Confident, "WhyMe", "Think", "Shrug").Soothe(0.5f, 0f).Chance(30, Emotion.Embarrassed);
            Add(10, Emotion.Embarrassed, 2, AlonePlace.Anywhere, Emotion.Playful, "ReactionWatch", "Shrug", "Giggle").Soothe(0.4f, 0f).Chance(25, Emotion.Tense);
            Add(11, Emotion.Scared, 1, AlonePlace.Doors, Emotion.Confident, "TraitCoward", "ReactionWatch", "WipeBrow").Soothe(0.4f, 0f).Chance(25, Emotion.Scared);
            Add(12, Emotion.Scared, 1, AlonePlace.Anywhere, Emotion.Playful, "Shiver", "Giggle", "Smile").Soothe(0.5f, -5f).Chance(30, Emotion.Tense);
            Add(13, Emotion.Happy, 1, AlonePlace.Anywhere, Emotion.Playful, "Sing", "Cheer", "Smile").Soothe(1f, -15f).Chance(25, Emotion.Embarrassed).Room = Emotion.Happy;
            Add(14, Emotion.Happy, 2, AlonePlace.Anywhere, Emotion.Happy, "Think", "Smile").Soothe(1f, -20f).Chance(10, Emotion.Sad);
            Add(15, Emotion.Confident, 1, AlonePlace.Mirror, Emotion.Energized, "PumpFist", "Bow", "Cheer").Seen();
            Add(16, Emotion.Confident, 2, AlonePlace.Anywhere, Emotion.Confident, "Think", "PumpFist", "Cheer").Fill(AloneNeed.Fun, 15f).Chance(40, Emotion.Tense);
            Add(17, Emotion.Energized, 1, AlonePlace.Anywhere, Emotion.Confident, "TraitAthletic", "Excited").Soothe(1f, -15f).Spend(AloneNeed.Energy, 10f).Seen();
            Add(18, Emotion.Energized, 2, AlonePlace.Anywhere, Emotion.Playful, "TraitAthletic", "TraitExcitable", "WipeBrow").Fill(AloneNeed.Fun, 20f).Spend(AloneNeed.Hygiene, 20f).Chance(35, Emotion.Uncomfortable);
            Add(19, Emotion.Focused, 1, AlonePlace.Anywhere, Emotion.Confident, "TraitNeat", "Think").Soothe(1f, -10f).Chance(30, Emotion.Tense);
            Add(20, Emotion.Focused, 2, AlonePlace.Anywhere, Emotion.Inspired, "TraitGenius", "Think", "Fascinated").Fill(AloneNeed.Fun, 20f).Chance(30, Emotion.Dazed);
            Add(21, Emotion.Bored, 1, AlonePlace.Anywhere, Emotion.Focused, "Bored", "Think", "Yawn").Soothe(0.5f, 0f).Chance(30, Emotion.Dazed);
            Add(22, Emotion.Bored, 1, AlonePlace.Counter, Emotion.Inspired, "Think", "RubTummy", "SmellYummy").Soothe(0.4f, 0f).Fill(AloneNeed.Hunger, 25f).Chance(35, Emotion.Uncomfortable);
            Add(23, Emotion.Dazed, 1, AlonePlace.Fridge, Emotion.Energized, "Shiver", "WipeBrow").Soothe(0.4f, 0f).Spend(AloneNeed.Bladder, 15f).Chance(25, Emotion.Uncomfortable);
            Add(24, Emotion.Dazed, 2, AlonePlace.Anywhere, Emotion.Playful, "TraitAbsentMinded", "HeadPain").Soothe(0.5f, 0f).Chance(35, Emotion.Embarrassed);
            Add(25, Emotion.Tense, 1, AlonePlace.Anywhere, none, "TraitNeurotic", "Giggle", "Smile").Soothe(0.5f, -15f).Fill(AloneNeed.Fun, 10f).Chance(20, Emotion.Bored);
            Add(26, Emotion.Tense, 2, AlonePlace.Anywhere, Emotion.Focused, "TraitNeat", "TraitNeurotic2", "Think").Soothe(0.5f, -10f).Chance(25, Emotion.Angry);
            Add(27, Emotion.Uncomfortable, 1, AlonePlace.Anywhere, Emotion.Happy, "Stretch", "Yawn").Soothe(0.5f, 0f).Fill(AloneNeed.Energy, 5f).Chance(20, Emotion.Tense);
            Add(28, Emotion.Uncomfortable, 2, AlonePlace.Anywhere, Emotion.Playful, "TraitGrumpy2", "Annoyed").Soothe(0.6f, -10f).Chance(20, Emotion.Angry);
            // Jeunes adultes et plus seulement : ces emotions, et toute seduction (AloneActs.Suits).
            Add(29, Emotion.Flirty, 1, AlonePlace.Mirror, Emotion.Confident, "CheckOut", "Mwah", "Smile").Seen();
            Add(30, Emotion.InLove, 1, AlonePlace.Anywhere, Emotion.Inspired, "TraitHopelessRomantic", "Pining", "Think").Chance(30, Emotion.Embarrassed);
            Add(31, Emotion.InLove, 2, AlonePlace.Anywhere, Emotion.Happy, "Groove", "Pining", "Smile").Fill(AloneNeed.Fun, 15f).Seen();
            Add(32, Emotion.Desire, 1, AlonePlace.Anywhere, none, "BurningUp", "WipeBrow").Soothe(0.3f, 0f).Fill(AloneNeed.Hygiene, 10f).Chance(20, Emotion.Uncomfortable);
            Add(33, Emotion.Jealous, 1, AlonePlace.Anywhere, none, "InspectPastObject", "ReactionWatch", "Think").Soothe(0.6f, 0f).Chance(40, Emotion.Tense).Doubt = 20f;
            Add(34, Emotion.Jealous, 2, AlonePlace.Anywhere, Emotion.Confident, "JealousMild", "Annoyed").Soothe(0.4f, -20f).Chance(30, Emotion.Sad);
            Add(35, Emotion.Craving, 1, AlonePlace.Fridge, Emotion.Happy, "RubTummy", "SmellYummy", "Smile").Soothe(0.5f, 0f).Fill(AloneNeed.Hunger, 20f).Chance(30, Emotion.Uncomfortable);
            Add(36, Emotion.Fulfilled, 1, AlonePlace.Anywhere, Emotion.Happy, "Talk", "Smile").Soothe(1f, -15f).Seen();
            // De nouveau pour tous.
            Add(37, Emotion.Proud, 1, AlonePlace.Fridge, Emotion.Happy, "PumpFist", "HonorClap", "Smile").Chance(25, Emotion.Embarrassed);
            Add(38, Emotion.Proud, 2, AlonePlace.Anywhere, Emotion.Inspired, "Think", "Bow", "PumpFist").Chance(30, Emotion.Dazed);
            Add(39, Emotion.Nostalgic, 1, AlonePlace.Anywhere, Emotion.Happy, "Sing", "Pining", "Smile").Soothe(1f, -10f).Chance(25, Emotion.Sad);
            Add(40, Emotion.Nostalgic, 1, AlonePlace.Fridge, Emotion.Happy, "SmellYummy", "RubTummy", "Smile").Fill(AloneNeed.Hunger, 25f).Chance(30, Emotion.Sad);
            Add(41, Emotion.Curious, 1, AlonePlace.Anywhere, Emotion.Focused, "InspectPastObject", "Fascinated", "Think").Fill(AloneNeed.Fun, 15f).Chance(30, Emotion.Scared);
            Add(42, Emotion.Curious, 1, AlonePlace.Fridge, Emotion.Playful, "WhatisThis", "SmellsBad", "InspectPastObject", "Think").Chance(35, Emotion.Uncomfortable);
            Add(43, Emotion.Relieved, 1, AlonePlace.Anywhere, Emotion.Playful, "Groove", "Cheer", "Smile").Soothe(1f, -10f).Fill(AloneNeed.Fun, 15f).Seen();
            Add(44, Emotion.Relieved, 2, AlonePlace.Anywhere, Emotion.Confident, "WipeBrow", "Giggle", "Smile").Soothe(1f, -20f).Chance(20, Emotion.Tense);
            Add(45, Emotion.Guilty, 1, AlonePlace.Mirror, Emotion.Confident, "WhyMe", "Think", "Shrug").Soothe(0.5f, -5f).Chance(30, Emotion.Tense);
            Add(46, Emotion.Guilty, 2, AlonePlace.Anywhere, Emotion.Focused, "Think", "Shrug", "WhyMe").Soothe(0.5f, -15f).Chance(35, Emotion.Sad);
            Add(47, Emotion.Lonely, 1, AlonePlace.Mirror, Emotion.Playful, "Talk", "Wave", "Smile").Soothe(0.6f, 0f).Seen();
            Add(48, Emotion.Lonely, 1, AlonePlace.Anywhere, Emotion.Happy, "Talk", "Giggle", "Think").Soothe(0.5f, 0f).Chance(30, Emotion.Sad);
        }

        public static IList<AloneRule> All { get { return sAll.AsReadOnly(); } }
        public static AloneRule Of(int id) { return sAll.Find(delegate(AloneRule r) { return r.Id == id; }); }
        public static List<AloneRule> For(Emotion mood, int level) { return sAll.FindAll(delegate(AloneRule r) { return r.Mood == mood && level >= r.MinLevel; }); }
    }
}
