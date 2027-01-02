using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Animations fournies par un package optionnel, reconnues a leur nom : a_EmotionsTS3_Sad_1_x, puis _2_x...
    // Reservees a un genre : a_EmotionsTS3_Flirty_F_1_x ou a_EmotionsTS3_Flirty_M_1_x. Elles alternent au hasard avec les gestes du jeu.
    // L'outil des animations des Sims 4 utilise ces noms. Les autres mods declarent les leurs : voir CustomAnimations.
    public static class Clips
    {
        private const int kMax = 9;
        // Le banc d'essai le remplace : il n'a pas le moteur d'animation du jeu.
        public static Predicate<string> Exists = delegate(string name) { return Animation.ClipExists(name, ProductVersion.BaseGame); };
        // Un son ajoute par le package du mod : sa description, pour la premiere des six voix.
        public static Predicate<string> Heard = delegate(string name)
        {
            return World.ResourceExists(new ResourceKey(ResourceUtils.HashString64(name + "_fa"), 0x8070223D, 0x001407EC));
        };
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

        // Vide si rien ne convient : le mod joue alors un geste du jeu. Le squelette des enfants est different.
        public static List<string> For(Sim sim, Emotion e) { return For(e, !sim.SimDescription.TeenOrAbove, sim.IsFemale); }

        // Une emotion ajoutee joue ses propres animations ; si elle n'en a pas, celles de son modele.
        public static List<string> For(Emotion e, bool child, bool female)
        {
            List<string> all = CustomAnimations.For(e, child, female);
            Emotion like = Emotions.Base(e);
            if (like != e) return all.Count > 0 ? all : For(like, child, female);
            if (!child) all.InsertRange(0, For(e, female));
            return all;
        }

        // Au hasard, mais ce que le Sim vient de jouer passe en dernier.
        public static List<T> Shuffle<T>(IEnumerable<T> items, string last)
        {
            List<T> left = new List<T>(items), all = new List<T>();
            while (left.Count > 0)
            {
                T item = RandomUtil.GetRandomObjectFromList(left);
                left.Remove(item);
                all.Add(item);
            }
            int i = all.FindIndex(delegate(T x) { return x.ToString() == last; });
            if (i >= 0) { T item = all[i]; all.RemoveAt(i); all.Add(item); }
            return all;
        }

        // L'animation propre a une activite en solo, ou null : le mod joue alors des gestes du jeu.
        public static string Alone(Sim sim, int id)
        {
            // Le squelette des enfants est different : la meme activite a son propre clip. Les bambins n'en ont pas.
            bool child = sim.SimDescription.Child;
            string name = (child ? "c" : "a") + "_EmotionsTS3_Alone" + id + "_x";
            if (!child && !sim.SimDescription.TeenOrAbove || !Exists(name)) return null;
            // Le meme geste, avec le cri etouffe de animations/cri.package. Sans lui, ce clip serait muet.
            const string pillow = "a_EmotionsTS3_Alone1_pillow_x";
            return id == 1 && !child && Exists(pillow) && Heard("vo_EmotionsTS3_pillowA") ? pillow : name;
        }

        // La derniere animation lancee par le mod, pour les outils de diagnostic.
        public static string Last = "";

        public static void Play(Sim sim, string clip)
        {
            Last = clip;
            Idles.Leave(sim);
            sim.LoopIdle();
            sim.PlaySoloAnimation(clip, true, ProductVersion.BaseGame, true);
        }
    }
}
