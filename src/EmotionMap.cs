using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Utilities;

namespace EmotionsTS3
{
    public class MapEntry
    {
        public Emotion Emotion;
        public float Weight;
        public bool Comfort;
    }

    // Lit la ressource XML EmotionsTS3_Map : aucun recompilage pour classer un moodlet.
    public static class EmotionMap
    {
        private static Dictionary<ulong, MapEntry> sMap;

        public static int Load()
        {
            sMap = new Dictionary<ulong, MapEntry>();
            XmlDbData data = XmlDbData.ReadData("EmotionsTS3_Map");
            if (data == null || data.Tables == null) return 0;
            XmlDbTable table;
            if (!data.Tables.TryGetValue("Entry", out table) || table == null) return 0;

            foreach (XmlDbRow row in table.Rows)
            {
                string moodlet = row.GetString("Moodlet");
                if (string.IsNullOrEmpty(moodlet)) continue;

                ulong guid = 0;
                if (moodlet.StartsWith("0x"))
                {
                    guid = BuffManager.GetGuid(moodlet, true);
                }
                else
                {
                    BuffNames name;
                    if (ParserFunctions.TryParseEnum<BuffNames>(moodlet, out name, BuffNames.Undefined)) guid = (ulong)name;
                }
                Emotion emotion;
                if (guid == 0 || !ParserFunctions.TryParseEnum<Emotion>(row.GetString("Emotion"), out emotion, Emotion.Fine)) continue;

                MapEntry entry = new MapEntry();
                entry.Emotion = emotion;
                entry.Weight = ParserFunctions.ParseFloat(row.GetString("Weight"), 0f);
                entry.Comfort = row.GetString("Comfort") == "true";
                sMap[guid] = entry;
            }
            return sMap.Count;
        }

        // Renvoie null si le moodlet n'a pas de portee emotionnelle.
        public static Contribution Classify(Sims3.Gameplay.Actors.Sim sim, BuffInstance buff)
        {
            int value = buff.EffectValue;
            float auto = Math.Min(4f, Math.Max(0.5f, Math.Abs(value) / 12f));

            MapEntry entry;
            if (sMap != null && sMap.TryGetValue(buff.BuffGuid, out entry))
            {
                if (entry.Emotion == Emotion.Fine) return null; // "Fine" = ignorer ce moodlet
                return new Contribution(EmotionText.Moodlet(sim, buff), entry.Emotion, entry.Weight > 0f ? entry.Weight : auto, entry.Comfort);
            }
            if (value == 0) return null;

            // Moodlet inconnu (autre mod...) : on se rabat sur l'axe d'humeur du jeu.
            if (value > 0) return new Contribution(EmotionText.Moodlet(sim, buff), Emotion.Happy, auto, true);
            Emotion bad = Emotion.Sad;
            switch (buff.mAxisEffected)
            {
                case MoodAxis.Angry: bad = Emotion.Angry; break;
                case MoodAxis.Stressed: bad = Emotion.Tense; break;
                case MoodAxis.Uncomfortable: bad = Emotion.Uncomfortable; break;
            }
            return new Contribution(EmotionText.Moodlet(sim, buff), bad, auto, false);
        }
    }
}
