using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.CAS;
using Sims3.UI;

namespace EmotionsTS3
{
    // La fiche « identite » de Better CAS ne connait que hommes, femmes et les deux (sans choix, elle ecrit
    // « Les deux »). Quand elle est ouverte, sa ligne d'attirance est reecrite avec le choix d'Emotions,
    // suivie de la facon d'aimer. Rien n'est change dans Better CAS.
    public static class BetterCasSheet
    {
        private const uint kText = 0x0bca2201, kTitle = 3; // le texte et le titre de la fiche

        private static MethodInfo sText, sLine;
        private static bool sFailed;
        private static int sWait;

        // Appele a chaque image par GameMenus.
        public static void Refresh()
        {
            if (sFailed || !BetterCas.Present || ++sWait < 5) return; // chercher la fenetre quelques fois par seconde suffit
            sWait = 0;
            try
            {
                Text text = UIManager.GetMainWindow().GetChildByID(kText, true) as Text;
                if (text == null || text.Parent == null || text.Parent.Parent == null || string.IsNullOrEmpty(text.Caption)) return;
                Text title = text.Parent.Parent.GetChildByID(kTitle, true) as Text;
                if (title == null) return;
                if (sText == null && !Find()) { sFailed = true; return; }

                string label = Label("BetterCAS/Caption/Basics:Attraction", "Attracted to");
                string mine = EmotionText.Get("PickLove");
                string start = Line(label, "|").Split('|')[0], startLove = Line(mine, "|").Split('|')[0];
                List<string> lines = new List<string>(text.Caption.Split('\n'));
                int at = lines.FindIndex(delegate(string l) { return l.StartsWith(start); });
                if (at < 0) return; // une autre partie de la fiche

                SimDescription d = Named(title.Caption);
                if (d == null) return;
                BetterCas.Sync(d);
                SimState s = Tastes.StateOf(d);
                Attracted a = Orientation.Of(s);

                lines[at] = Line(label, EmotionText.Get("Attracted" + (int)a));
                if (at + 1 < lines.Count && lines[at + 1].StartsWith(startLove)) lines.RemoveAt(at + 1);
                if (a != Attracted.Nobody) lines.Insert(at + 1, Line(mine, EmotionText.Get("Love" + (int)Orientation.StyleOf(s))));

                string result = string.Join("\n", lines.ToArray());
                if (result != text.Caption) text.Caption = result;
            }
            catch (Exception ex)
            {
                sFailed = true;
                Main.Error(ex);
            }
        }

        // Les textes de Better CAS, pour ecrire la ligne exactement comme lui, dans la langue du jeu.
        private static bool Find()
        {
            BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type text = a.GetType("BetterCAS.BetterCASText"), data = a.GetType("BetterCAS.BetterCASSimProfileData");
                if (text == null || data == null) continue;
                sText = text.GetMethod("Get", any, null, new Type[] { typeof(string), typeof(string) }, null);
                sLine = data.GetMethod("Line", any);
                break;
            }
            return sText != null && sLine != null;
        }

        private static string Label(string key, string fallback) { return (string)sText.Invoke(null, new object[] { key, fallback }); }
        private static string Line(string label, string value) { return (string)sLine.Invoke(null, new object[] { label, value }); }

        // La fiche ne donne que le nom : deux adultes du meme nom, on ne devine pas.
        private static SimDescription Named(string name)
        {
            SimDescription found = null;
            foreach (SimDescription d in Household.EverySimDescription())
            {
                if (d == null || !d.IsHuman || !d.YoungAdultOrAbove || d.FullName != name) continue;
                if (found != null) return null;
                found = d;
            }
            return found;
        }
    }
}
