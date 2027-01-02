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
        public static int Load() { return Load(Main.kMapReport); }

        public static int Load(bool report)
        {
            EmotionTable table = new EmotionTable();
            sMap = table.Entries;
            Emotions.Clear();
            CustomMemories.Clear();
            CustomAnimations.Clear();
            CustomTastes.Clear();
            CustomSettings.Clear();
            Read(table, XmlDbData.ReadData("EmotionsTS3_Map"));
            int count = table.Entries.Count;
            try
            {
                ReadExtensions(table);
                if (report) Report(table);
            }
            catch (Exception ex) { Log.Error(ex); } // le classement de base reste utilisable
            return count;
        }

        // Les reglages seuls, pour un mod qui les demande avant le chargement du monde.
        public static void ReadSettings()
        {
            CustomSettings.Clear();
            foreach (ResourceKey key in Extensions())
            {
                try { CustomSettings.Read(new EmotionTable(), XmlDbData.ReadData(key, false)); }
                catch (Exception ex) { Log.Error(ex); }
            }
            CustomSettings.Done();
        }

        private static List<ResourceKey> Extensions()
        {
            List<ResourceKey> keys = new List<ResourceKey>();
            foreach (ResourceKey key in new KeySearch(kXmlType))
            {
                if (key.GroupId == kExtensionGroup) keys.Add(key);
            }
            keys.Sort(ByInstance); // meme resultat a chaque lancement, quel que soit l'ordre des packages
            return keys;
        }

        private static void ReadExtensions(EmotionTable table)
        {
            // Tous les reglages et toutes les emotions d'abord : un mod peut se servir de ceux d'un autre.
            List<string> names = new List<string>();
            List<XmlDbData> files = new List<XmlDbData>();
            foreach (ResourceKey key in Extensions())
            {
                string name = "0x" + key.InstanceId.ToString("X16");
                table.Begin(name);
                try
                {
                    XmlDbData data = XmlDbData.ReadData(key, false);
                    bool found = CustomSettings.Read(table, data);
                    found |= CustomEmotions.Read(table, data);
                    if (!found && Rows(data, "Entry") == null && Rows(data, "CustomMemory") == null && Rows(data, "CustomAnimation") == null && Rows(data, "CustomTaste") == null) table.Problem("no <Entry>, <CustomEmotion>, <CustomMemory>, <CustomAnimation>, <CustomTaste> or <CustomSetting> found");
                    names.Add(name);
                    files.Add(data);
                }
                catch (Exception ex)
                {
                    table.Problem("unreadable");
                    Log.Error(ex);
                }
            }
            CustomSettings.Done();
            for (int i = 0; i < files.Count; i++)
            {
                table.Resume(names[i]);
                try { CustomMemories.Read(table, files[i]); }
                catch (Exception ex) { table.Problem("unreadable memories"); Log.Error(ex); }
                try { CustomAnimations.Read(table, files[i]); }
                catch (Exception ex) { table.Problem("unreadable animations"); Log.Error(ex); }
                try { CustomTastes.Read(table, files[i]); }
                catch (Exception ex) { table.Problem("unreadable attractions"); Log.Error(ex); }
                Read(table, files[i]);
            }
        }

        public static XmlDbTable Rows(XmlDbData data, string name)
        {
            XmlDbTable rows;
            return data != null && data.Tables != null && data.Tables.TryGetValue(name, out rows) ? rows : null;
        }

        public static bool TryParseEmotion(string text, out Emotion emotion)
        {
            if (Emotions.TryFind(text, out emotion)) return true;
            return ParserFunctions.TryParseEnum<Emotion>(text, out emotion, Emotion.Fine) && (int)emotion >= 0 && (int)emotion < EmotionResolver.Count;
        }

        // Nom d'un moodlet du jeu, ou 0x... ; 0 = inconnu.
        public static ulong ParseMoodlet(string text)
        {
            ulong guid = 0;
            BuffNames name;
            if (EmotionTable.IsHex(text)) EmotionTable.TryParseHex(text, out guid);
            else if (ParserFunctions.TryParseEnum<BuffNames>(text, out name, BuffNames.Undefined)) guid = (ulong)name;
            return guid;
        }

        private static int ByInstance(ResourceKey a, ResourceKey b) { return a.InstanceId.CompareTo(b.InstanceId); }

        private static void Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = Rows(data, "Entry");
            if (rows == null) return;
            foreach (XmlDbRow row in rows.Rows)
            {
                string moodlet = row.GetString("Moodlet");
                if (string.IsNullOrEmpty(moodlet)) continue;
                if (!CustomSettings.Allows(table, row, moodlet)) continue;

                ulong guid = ParseMoodlet(moodlet);
                if (guid == 0) { table.Problem("unknown moodlet " + moodlet); continue; }
                Emotion emotion;
                if (!TryParseEmotion(row.GetString("Emotion"), out emotion))
                {
                    table.Problem("unknown emotion for " + moodlet);
                    continue;
                }
                table.Add(moodlet, guid, emotion, ParserFunctions.ParseFloat(row.GetString("Weight"), 0f), row.GetString("Comfort") == "true");
            }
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
                + table.Extensions + " tables from other mods, " + table.ExtensionEntries + " entries read from them, " + Emotions.CustomCount + " emotions added, " + CustomMemories.Count + " memories added, " + CustomAnimations.Count + " animations added, " + CustomSettings.Count + " settings added, " + CustomTastes.Count + " attractions added." + all);
            Main.Notify(null, EmotionText.Get("MapReport", table.Entries.Count.ToString(), table.Extensions.ToString(),
                table.ExtensionEntries.ToString(), first, Emotions.CustomCount.ToString(), CustomMemories.Count.ToString(), CustomAnimations.Count.ToString(), CustomSettings.Count.ToString(), CustomTastes.Count.ToString()));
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

            // Moodlet inconnu (autre mod...) : on se rabat sur l'axe d'humeur du jeu. Un petit bonus n'est que du confort.
            if (value > 0) return new Contribution(EmotionText.Moodlet(sim, buff), Emotion.Happy, auto, auto < 1.5f);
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
