using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace EmotionsTS3
{
    // Lit la ressource XML EmotionsTS3_Map, puis celles des autres mods : aucun recompilage pour classer un moodlet.
    public static class EmotionMap
    {
        // Contrat public, decrit dans docs/MODDEURS.md : ne plus changer ces deux valeurs.
        public const uint kXmlType = 0x0333406C;
        public const uint kExtensionGroup = 0x454D4F54; // "EMOT"

        private static Dictionary<ulong, MapEntry> sMap;

        // Renvoie le nombre de moodlets du classement de base (0 = ressource introuvable).
        public static int Load()
        {
            EmotionTable table = new EmotionTable();
            sMap = table.Entries;
            Read(table, XmlDbData.ReadData("EmotionsTS3_Map"));
            int count = table.Entries.Count;
            try
            {
                ReadExtensions(table);
                if (Main.kMapReport) Report(table);
            }
            catch (Exception ex) { Log.Error(ex); } // le classement de base reste utilisable
            return count;
        }

        private static void ReadExtensions(EmotionTable table)
        {
            List<ResourceKey> keys = new List<ResourceKey>();
            foreach (ResourceKey key in new KeySearch(kXmlType))
            {
                if (key.GroupId == kExtensionGroup) keys.Add(key);
            }
            keys.Sort(ByInstance); // meme resultat a chaque lancement, quel que soit l'ordre des packages
            foreach (ResourceKey key in keys)
            {
                table.Begin("0x" + key.InstanceId.ToString("X16"));
                try
                {
                    if (!Read(table, XmlDbData.ReadData(key, false))) table.Problem("no <Entry> found");
                }
                catch (Exception ex)
                {
                    table.Problem("unreadable");
                    Log.Error(ex);
                }
            }
        }

        private static int ByInstance(ResourceKey a, ResourceKey b) { return a.InstanceId.CompareTo(b.InstanceId); }

        private static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows;
            if (data == null || data.Tables == null || !data.Tables.TryGetValue("Entry", out rows) || rows == null) return false;
            foreach (XmlDbRow row in rows.Rows)
            {
                string moodlet = row.GetString("Moodlet");
                if (string.IsNullOrEmpty(moodlet)) continue;

                ulong guid = 0;
                if (EmotionTable.IsHex(moodlet))
                {
                    EmotionTable.TryParseHex(moodlet, out guid);
                }
                else
                {
                    BuffNames name;
                    if (ParserFunctions.TryParseEnum<BuffNames>(moodlet, out name, BuffNames.Undefined)) guid = (ulong)name;
                }
                if (guid == 0) { table.Problem("unknown moodlet " + moodlet); continue; }
                Emotion emotion;
                if (!ParserFunctions.TryParseEnum<Emotion>(row.GetString("Emotion"), out emotion, Emotion.Fine))
                {
                    table.Problem("unknown emotion for " + moodlet);
                    continue;
                }
                table.Add(moodlet, guid, emotion, ParserFunctions.ParseFloat(row.GetString("Weight"), 0f), row.GetString("Comfort") == "true");
            }
            return true;
        }

        // Pour les moddeurs (kMapReport) : une notification avec les cinq premiers problemes, et un fichier avec tous.
        private static void Report(EmotionTable table)
        {
            string all = "", first = "";
            for (int i = 0; i < table.Problems.Count; i++)
            {
                all += "\n" + table.Problems[i];
                if (i == 4 || i == table.Problems.Count - 1 && i < 4) first = all;
            }
            if (table.Problems.Count > 5) first += "\n(+" + (table.Problems.Count - 5) + ")";
            Log.Write("Not an error: moodlet table report, asked by kMapReport.", table.Entries.Count + " moodlets, "
                + table.Extensions + " tables from other mods, " + table.ExtensionEntries + " entries read from them." + all);
            Main.Notify(null, EmotionText.Get("MapReport", table.Entries.Count.ToString(), table.Extensions.ToString(),
                table.ExtensionEntries.ToString(), first));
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
