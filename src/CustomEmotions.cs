using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Lit les emotions decrites par d'autres mods : balises <CustomEmotion> de leur fichier XML.
    public static class CustomEmotions
    {
        public static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = EmotionMap.Rows(data, "CustomEmotion");
            if (rows == null) return false;
            string locale = StringTable.GetLocale();
            foreach (XmlDbRow row in rows.Rows)
            {
                string key = row.GetString("Key");
                if (string.IsNullOrEmpty(key)) continue;
                CustomEmotion c = new CustomEmotion();
                c.Key = key;
                if (!ParserFunctions.TryParseEnum<Emotion>(row.GetString("Like"), out c.Like, Emotion.Fine)) c.Like = Emotion.Fine;
                c.Names = CustomEmotion.ParseNames(Text(row, "Name", locale));
                c.Effect = Text(row, "Effect", locale);
                c.Art = Text(row, "Art", locale);
                c.Icon = Text(row, "Icon", null);
                string color = Text(row, "Color", null);
                ulong rgb;
                if (color != null)
                {
                    c.HasColor = EmotionTable.TryParseHex("0x" + color, out rgb) && rgb <= 0xFFFFFF;
                    if (c.HasColor) c.Color = 0xFF000000 | (uint)rgb;
                    else table.Problem(key + ": Color must look like C08A5B");
                }
                string up = Text(row, "SkillsUp", null), down = Text(row, "SkillsDown", null);
                if (up != null || down != null)
                {
                    c.SkillsUp = Skills(table, key, up);
                    c.SkillsDown = Skills(table, key, down);
                }
                string problem = Emotions.Register(c);
                if (problem != null) table.Problem("emotion " + key + " refused: " + problem);
            }
            return true;
        }

        // Name_pt_br, puis Name_pt, puis Name. null si rien n'est rempli.
        private static string Text(XmlDbRow row, string column, string locale)
        {
            string text = null;
            if (!string.IsNullOrEmpty(locale))
            {
                locale = locale.ToLowerInvariant().Replace('-', '_');
                text = row.GetString(column + "_" + locale);
                if (string.IsNullOrEmpty(text) && locale.Length > 2) text = row.GetString(column + "_" + locale.Substring(0, 2));
            }
            if (string.IsNullOrEmpty(text)) text = row.GetString(column);
            return string.IsNullOrEmpty(text) ? null : text;
        }

        // "None" = aucune competence, au lieu de celles du modele.
        private static ulong[] Skills(EmotionTable table, string key, string text)
        {
            List<ulong> list = new List<ulong>();
            if (text != null)
            {
                foreach (string part in text.Split(','))
                {
                    string name = part.Trim();
                    if (name.Length == 0 || name == "None") continue;
                    SkillNames skill;
                    if (!ParserFunctions.TryParseEnum<SkillNames>(name, out skill, SkillNames.None)) table.Problem(key + ": unknown skill " + name);
                    else if (!list.Contains((ulong)skill)) list.Add((ulong)skill);
                }
            }
            return list.ToArray();
        }
    }

    // Contrat public pour les autres mods, decrit dans docs/DEVELOPPEURS.md : ne plus changer ces deux methodes.
    public static class EmotionApi
    {
        // "Sad", "MonPseudo_Nostalgique"... ou "Fine" : serein, endormi, ou Sim sans emotion.
        public static string NameOf(Sim sim)
        {
            if (LevelOf(sim) == 0) return Emotion.Fine.ToString();
            Emotion e = (Emotion)Store.Find(sim.SimDescription.SimDescriptionId).Emotion;
            CustomEmotion c = Emotions.Find(e);
            return c != null ? c.Key : Emotions.Base(e).ToString();
        }

        // 0 a 3.
        public static int LevelOf(Sim sim)
        {
            if (Store.sDisabled || sim == null || sim.SimDescription == null) return 0;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            return state == null ? 0 : state.Level;
        }
    }
}
