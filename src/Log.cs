using System;
using System.Collections.Generic;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Uniquement les vraies erreurs, en anglais, et une seule fois chacune par session.
    // Le jeu impose le nom : ScriptError_*.xml, dans Documents/Electronic Arts/Les Sims 3.
    public static class Log
    {
        public const string Version = "0.17.3";
        private const int kMaxFiles = 5;
        private static readonly List<string> sSeen = new List<string>();

        // La meme panne au meme endroit, meme si son message change un peu.
        public static bool IsNew(Exception ex)
        {
            string key = ex.GetType().FullName + "\n" + ex.StackTrace;
            if (sSeen.Contains(key) || sSeen.Count >= kMaxFiles) return false;
            sSeen.Add(key);
            return true;
        }

        public static void Error(Exception ex)
        {
            if (IsNew(ex)) Write("Unhandled error in EmotionsTS3. This error is logged only once per session.", ex.ToString());
        }

        public static void Write(string title, string body)
        {
            try
            {
                uint handle = 0;
                Simulator.CreateScriptErrorFile(ref handle);
                if (handle == 0) return;
                CustomXmlWriter writer = new CustomXmlWriter(handle);
                body = body.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
                writer.WriteToBuffer("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<EmotionsTS3 version=\"" + Version
                    + "\">\n" + title + "\n\n" + body + "\n</EmotionsTS3>");
                writer.WriteEndDocument();
            }
            catch (Exception) { }
        }
    }
}
