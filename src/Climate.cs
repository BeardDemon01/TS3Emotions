using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace.Enums;

namespace EmotionsTS3
{
    // Meteo et saisons (Saisons, EP8) : une longue pluie pese, la premiere neige et une nuit d'ete dehors font du bien.
    // Sans cette extension, en voyage ou avec kWeather eteint, rien n'est lu ni ajoute. Les regles sont dans ClimateCore.cs.
    public static class Climate
    {
        private static bool sActive, sSummerNight; // releves au dernier tour, jamais sauvegardes

        public static void Reset() { sActive = false; sSummerNight = false; }

        // Une fois par tour de dix minutes.
        public static void Tick()
        {
            sActive = false;
            if (!Main.kWeather || !SeasonsManager.Enabled) return;
            Season season = SeasonsManager.CurrentSeason;
            Note(season == Season.Summer, season == Season.Summer || season == Season.Spring, Read(SeasonsManager.CurrentWeather),
                SimClock.IsNightTime(), SeasonsManager.CurrentSnowLevel != SnowLevel.None, EmotionEngine.Now());
        }

        // Les pluies magiques ne rendent pas triste.
        private static Sky Read(Weather w)
        {
            switch (w)
            {
                case Weather.Rain:
                case Weather.Hail: return Sky.Rain;
                case Weather.Snow: return Sky.Snow;
                case Weather.Fog: return Sky.Fog;
            }
            return Sky.Clear;
        }

        public static void Note(bool summer, bool mild, Sky sky, bool night, bool snowOnGround, float now)
        {
            bool known = Store.sClimateHour > 0f;
            float gap = now - Store.sClimateHour;
            Store.sClimateHour = Math.Max(0.01f, now);
            if (known && gap > 0f && gap < 3f) Store.sWetHours = ClimateRules.Wet(Store.sWetHours, gap, sky, Main.kLongRainHours);

            // Mod installe alors que la neige est deja au sol : la premiere est passee.
            if (!known && snowOnGround) { Store.sSnowSeen = true; Store.sLastSnow = Store.sClimateHour; }
            if (sky == Sky.Snow)
            {
                if (!Store.sSnowSeen)
                {
                    Store.sSnowSeen = true;
                    Store.sFirstSnow = Store.sClimateHour;
                    Announce();
                }
                Store.sLastSnow = Store.sClimateHour;
            }
            else if (ClimateRules.NewYear(Math.Abs(now - Store.sLastSnow), mild)) Store.sSnowSeen = false;

            sSummerNight = summer && night && sky == Sky.Clear;
            sActive = true;
        }

        private static void Announce()
        {
            Sim sim = Sim.ActiveActor;
            if (EmotionEngine.CanFeel(sim)) Main.Notify(sim, EmotionText.Get("FirstSnow"), EmotionStyle.Icon(Emotion.Happy, 1));
        }

        public static void AddContributions(Sim sim, float now, List<Contribution> list)
        {
            if (sActive) Add(sim, now, list, sSummerNight && sim.IsOutside);
        }

        public static void Add(Sim sim, float now, List<Contribution> list, bool summerNight)
        {
            SimDescription d = sim.SimDescription;
            TraitManager t = sim.TraitManager;
            float rain = ClimateRules.RainWeight(Store.sWetHours, Main.kLongRainHours);
            if (rain > 0f) Put(list, "RainLabel", ClimateRules.RainEmotion(d.Child), rain * RainFactor(t));
            float snow = Store.sFirstSnow > 0f ? ClimateRules.SnowWeight(now - Store.sFirstSnow) : 0f;
            if (snow > 0f) Put(list, "SnowLabel", ClimateRules.SnowEmotion(d.Child, d.Teen, d.Elder), snow * OutFactor(t, TraitNames.LovesTheCold, TraitNames.LovesTheHeat));
            if (summerNight) Put(list, "SummerNightLabel", Emotion.Happy, ClimateRules.NightWeight * OutFactor(t, TraitNames.LovesTheHeat, TraitNames.LovesTheCold));
        }

        private static void Put(List<Contribution> list, string label, Emotion e, float weight)
        {
            if (weight > 0f) list.Add(new Contribution(EmotionText.Get(label), e, weight, false));
        }

        private static float RainFactor(TraitManager t)
        {
            if (t == null) return 1f;
            // La pluie arrose le jardin, et donne une bonne raison de rester chez soi.
            if (Tastes.Any(t, TraitNames.HatesOutdoors, TraitNames.GreenThumb, TraitNames.SuperGreenThumb)) return 0f;
            return t.HasElement(TraitNames.LovesTheOutdoors) ? 1.3f : 1f;
        }

        private static float OutFactor(TraitManager t, TraitNames loves, TraitNames dislikes)
        {
            if (t == null) return 1f;
            if (t.HasElement(TraitNames.HatesOutdoors)) return 0f;
            float f = t.HasElement(loves) ? 1.4f : t.HasElement(dislikes) ? 0.5f : 1f;
            return t.HasElement(TraitNames.LovesTheOutdoors) ? f * 1.2f : f;
        }
    }
}
