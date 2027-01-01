using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Animations fournies par un package optionnel, reconnues a leur nom : a_EmotionsTS3_Sad_1_x, puis _2_x...
    // Reservees a un genre : a_EmotionsTS3_Flirty_F_1_x ou a_EmotionsTS3_Flirty_M_1_x. Sans elles, le mod garde les gestes du jeu.
    public static class Clips
    {
        private const int kMax = 9;
        // Le banc d'essai le remplace : il n'a pas le moteur d'animation du jeu.
        public static Predicate<string> Exists = delegate(string name) { return Animation.ClipExists(name, ProductVersion.BaseGame); };
        private static readonly Dictionary<string, List<string>> sFound = new Dictionary<string, List<string>>();

        // Les numeros se suivent : on s'arrete au premier qui manque.
        private static List<string> Named(string kind)
        {
            List<string> found;
            if (sFound.TryGetValue(kind, out found)) return found;
            found = new List<string>();
            for (int i = 1; i <= kMax; i++)
            {
                string name = "a_EmotionsTS3_" + kind + "_" + i + "_x";
                if (!Exists(name)) break;
                found.Add(name);
            }
            sFound[kind] = found;
            return found;
        }

        public static List<string> For(Emotion e, bool female)
        {
            List<string> all = new List<string>(Named(e.ToString()));
            all.AddRange(Named(e + (female ? "_F" : "_M")));
            return all;
        }

        // Faux si rien ne convient : le mod joue alors un geste du jeu. Le squelette des enfants est different.
        public static bool Play(Sim sim, Emotion e)
        {
            if (!sim.SimDescription.TeenOrAbove) return false;
            List<string> all = For(e, sim.IsFemale);
            if (all.Count == 0) return false;
            sim.LoopIdle();
            sim.PlaySoloAnimation(RandomUtil.GetRandomObjectFromList(all), true, ProductVersion.BaseGame, true);
            return true;
        }
    }
}
