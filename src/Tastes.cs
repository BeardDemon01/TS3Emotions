using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace EmotionsTS3
{
    // L'orientation passe avant tout le reste. Le choix du joueur l'emporte toujours sur ce que le jeu devine.
    public static class Orientation
    {
        private const int kFirm = 10; // le jeu ajoute 2 ou retire 1 a chaque geste romantique

        public static Attracted Of(SimState s) { return s == null ? Attracted.Auto : (Attracted)s.Attracted; }
        public static LoveStyle StyleOf(SimState s) { return s == null ? LoveStyle.Full : (LoveStyle)s.LoveStyle; }
        public static bool Chosen(SimState s) { return s != null && (s.Attracted != 0 || s.LoveStyle != 0); }
        public static bool Desires(SimState s) { return TasteRules.Desires(Of(s), StyleOf(s)); }
        public static bool FallsInLove(SimState s) { return TasteRules.FallsInLove(Of(s), StyleOf(s)); }

        // sim peut-il etre attire par quelqu'un du genre de other ?
        public static bool Wants(SimDescription sim, SimDescription other)
        {
            Attracted a = Of(Tastes.StateOf(sim));
            if (a != Attracted.Auto) return TasteRules.Includes(a, other.IsMale);
            return TasteRules.GameWants(other.IsMale ? sim.mGenderPreferenceMale : sim.mGenderPreferenceFemale,
                sim.IsMale == other.IsMale, SimDescription.AllowSameSexGenderPreferences);
        }

        public static void Choose(SimDescription d, SimState s, Attracted a)
        {
            if (s.Attracted == 0 && a != Attracted.Auto) { s.OldMale = d.mGenderPreferenceMale; s.OldFemale = d.mGenderPreferenceFemale; }
            if (s.Attracted != 0 && a == Attracted.Auto) { d.mGenderPreferenceMale = s.OldMale; d.mGenderPreferenceFemale = s.OldFemale; }
            s.Attracted = (int)a;
            s.TastesRead = true; // un choix fait ici : ne plus reprendre ceux de l'original
            Apply(d, s);
            BetterCas.Push(d, a);   // Better CAS, s'il est la, tient son magasin a jour de ce clic
        }

        // Le mod s'en va : rendre au jeu la preference d'avant. Si Better CAS garde aussi un choix, c'est le sien qui reste.
        public static void Release(SimDescription d, SimState s)
        {
            if (Of(s) == Attracted.Auto || BetterCas.Present && BetterCas.ApplyAttraction(d)) return;
            d.mGenderPreferenceMale = s.OldMale;
            d.mGenderPreferenceFemale = s.OldFemale;
        }

        // La preference du jeu suit le choix : ses propres Sims autonomes le respectent aussi.
        public static void Apply(SimDescription d, SimState s)
        {
            Attracted a = Of(s);
            if (a == Attracted.Auto) return;
            d.mGenderPreferenceMale = TasteRules.Includes(a, true) ? kFirm : -kFirm;
            d.mGenderPreferenceFemale = TasteRules.Includes(a, false) ? kFirm : -kFirm;
        }

        public static void KeepSuitable(SimState s, List<Contribution> list)
        {
            bool desires = Desires(s), loves = FallsInLove(s);
            if (desires && loves) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i].Emotion = TasteRules.Suit(list[i].Emotion, desires, loves);
                if (list[i].Emotion == Emotion.Fine) list.RemoveAt(i);
            }
        }

        // Ce que la fenetre montre : notre choix, sinon celui fait dans Better CAS, sinon rien.
        public static Attracted Shown(SimDescription d, SimState s)
        {
            Attracted a = Of(s);
            return a != Attracted.Auto || !BetterCas.Present ? a : (Attracted)BetterCas.FromCounters(d);
        }

        public static string Describe(SimDescription d, SimState s)
        {
            if (!Tastes.Young(d)) return Describe(s);
            return EmotionText.Get("TeenAttracted" + (int)Shown(d, s));
        }

        public static string Describe(SimState s)
        {
            string text = EmotionText.Get("Attracted" + (int)Of(s));
            return StyleOf(s) == LoveStyle.Full || Of(s) == Attracted.Nobody ? text : text + ", " + EmotionText.Get("Love" + (int)StyleOf(s)).ToLower();
        }
    }

    // Deux choses qui plaisent, une qui refroidit : tirees au sort pour chaque Sim, ou choisies par le joueur.
    public static class Tastes
    {
        // Place dans un foyer depuis la bibliotheque, un Sim cree dans le CAS change de numero : retrouver ses choix.
        public static SimState StateOf(SimDescription d)
        {
            SimState s = Store.Find(d.SimDescriptionId);
            ulong old = d.OldSimDescriptionId;
            if (old == 0 || old == d.SimDescriptionId || s != null && s.TastesRead) return s;
            SimState from = Store.Find(old);
            if (from == null || !from.TastesSet && !Orientation.Chosen(from)) return s;
            s = Store.Get(d.SimDescriptionId);
            s.TastesRead = true;
            s.TastesSet = from.TastesSet;
            Save(s, Raw(from));
            s.LoveStyle = from.LoveStyle;
            Orientation.Choose(d, s, Orientation.Of(from));
            if (from.Attracted != 0) { s.OldMale = from.OldMale; s.OldFemale = from.OldFemale; } // la copie arrive avec la preference deja forcee
            return s;
        }

        // Tel qu'ecrit, avec les attirances dont le mod est absent : elles reviennent avec lui.
        private static int[] Raw(SimState s)
        {
            int[] t = new int[] { s.LikeOne, s.LikeTwo, s.LikeThree, s.LikeFour, s.TurnOff, s.TurnOffTwo };
            for (int i = 0; i < t.Length; i++) t[i] = t[i] > 0 && t[i] <= TasteRules.Count || TasteRules.IsCustom(t[i] - 1) ? t[i] - 1 : -1;
            return t;
        }

        private static int[] Saved(SimState s)
        {
            int[] t = Raw(s);
            for (int i = 0; i < t.Length; i++) if (TasteRules.IsCustom(t[i]) && CustomTastes.Find(t[i]) == null) t[i] = -1;
            return t;
        }

        private static void Save(SimState s, int[] t)
        {
            s.LikeOne = t[0] + 1; s.LikeTwo = t[1] + 1; s.LikeThree = t[2] + 1; s.LikeFour = t[3] + 1;
            s.TurnOff = t[4] + 1; s.TurnOffTwo = t[5] + 1;
        }

        // Ado ? Dans le CAS, c'est l'age affiche qui compte pour le Sim en cours.
        public static bool Young(SimDescription d) { return TastePanel.InCas ? YoungInCas(d) : d.Teen; }

        // A part : les champs du CAS ne sont touches que lorsqu'il est ouvert.
        private static bool YoungInCas(SimDescription d)
        {
            CASLogic cas = CASLogic.Instance;
            if (cas != null && (d == cas.mSimDescEditExisting || (object)d == (object)cas.CurrentSimDescription)) return cas.Age == CASAgeGenderFlags.Teen;
            return d.Teen;
        }

        // Une case par gout, dans l'ordre de TasteRules ; -1 : rien.
        public static int[] Of(SimDescription d)
        {
            SimState s = StateOf(d);
            return s == null || !s.TastesSet ? Drawn(d, d.SimDescriptionId) : Young(d) ? Teen(Saved(s)) : Saved(s);
        }

        private static int[] Drawn(SimDescription d, ulong seed)
        {
            int[] t = CustomTastes.Fill(TasteRules.Draw(seed), seed);
            return Young(d) ? Teen(t) : t;
        }

        public static bool ForTeen(int taste) { return TasteRules.IsCustom(taste) ? CustomTastes.ForTeen(taste) : TasteRules.ForTeen(taste); }

        // Vide ce qui ne convient pas a un ado. Une attirance dont le mod est absent reste ecrite, sans effet.
        private static int[] Teen(int[] t)
        {
            for (int i = 0; i < t.Length; i++)
                if (t[i] >= 0 && !ForTeen(t[i]) && !(TasteRules.IsCustom(t[i]) && CustomTastes.Find(t[i]) == null)) t[i] = -1;
            return t;
        }

        // Le choix du joueur. Un critere ne compte qu'une fois : pris dans une autre case, il change de place.
        public static void Choose(SimDescription d, int slot, int taste)
        {
            SimState s = StateOf(d);
            int[] t = s == null || !s.TastesSet ? Of(d) : Young(d) ? Teen(Raw(s)) : Raw(s);
            for (int i = 0; i < t.Length; i++) if (t[i] == taste) t[i] = -1;
            t[slot] = taste;
            s = Store.Get(d.SimDescriptionId);
            s.TastesRead = s.TastesSet = true;
            Save(s, t);
            Intimacy.Reset();
        }

        // Le de : un nouveau tirage, garde comme un choix. Draw(numero du Sim) donne toujours le meme.
        public static void Shuffle(SimDescription d)
        {
            string before = LikesText(d) + OffText(d);
            SimState s = Store.Get(d.SimDescriptionId);
            s.TastesRead = s.TastesSet = true;
            for (int i = 0; i < 5; i++)
            {
                ulong seed = ((ulong)(uint)RandomUtil.GetInt(int.MaxValue - 1) << 32) | (uint)RandomUtil.GetInt(int.MaxValue - 1);
                Save(s, Drawn(d, seed));
                if (LikesText(d) + OffText(d) != before) break;
            }
            Intimacy.Reset();
        }

        public static string Name(int taste)
        {
            if (!TasteRules.IsCustom(taste)) return EmotionText.Get(taste < 0 ? "TasteNone" : "Taste" + taste);
            CustomTaste c = CustomTastes.Find(taste);
            return c == null ? EmotionText.Get("TasteNone") : c.Name;
        }

        public static string LikesText(SimDescription d) { return Names(Of(d), 0, TasteRules.Likes); }
        public static string OffText(SimDescription d) { return Names(Of(d), TasteRules.Likes, TasteRules.Slots); }

        private static string Names(int[] t, int from, int to)
        {
            string text = "";
            for (int i = from; i < to; i++) if (t[i] >= 0) text += (text.Length == 0 ? "" : ", ") + Name(t[i]);
            return text.Length == 0 ? Name(-1) : text;
        }

        // La premiere chose qui plait a a chez b, -1 s'il n'y en a pas.
        public static int Charm(Sim a, Sim b) { return First(Of(a.SimDescription), 0, TasteRules.Likes, b); }

        // De meme pour ce qui le refroidit.
        public static int Chill(Sim a, Sim b) { return First(Of(a.SimDescription), TasteRules.Likes, TasteRules.Slots, b); }

        private static int First(int[] t, int from, int to, Sim b)
        {
            for (int i = from; i < to; i++) if (t[i] >= 0 && Has(b, t[i])) return t[i];
            return -1;
        }

        public static void Compare(Sim a, Sim b, out int likes, out int dislikes)
        {
            int[] t = Of(a.SimDescription);
            likes = dislikes = 0;
            for (int i = 0; i < t.Length; i++) if (t[i] >= 0 && Has(b, t[i])) { if (i < TasteRules.Likes) likes++; else dislikes++; }
        }

        // ----- Ce Sim correspond-il ? -----

        public static bool Any(TraitManager t, params TraitNames[] names)
        {
            if (t == null) return false;
            foreach (TraitNames n in names) if (t.HasElement(n)) return true;
            return false;
        }

        private static bool Skilled(Sim sim, params SkillNames[] names)
        {
            if (sim.SkillManager == null) return false;
            foreach (SkillNames n in names) if (sim.SkillManager.GetSkillLevel(n) >= 5) return true;
            return false;
        }

        public static bool Has(Sim sim, int taste)
        {
            if (TasteRules.IsCustom(taste)) return CustomTastes.Has(sim, taste);
            TraitManager t = sim.TraitManager;
            SimDescription d = sim.SimDescription;
            if (taste >= TasteRules.Hair && taste < TasteRules.Eyes) return LookOf(sim).Hair == taste;
            if (taste >= TasteRules.Eyes && taste < TasteRules.Beard) return LookOf(sim).Eyes == taste;
            switch (taste)
            {
                case 0: return Any(t, TraitNames.Athletic) || Skilled(sim, SkillNames.Athletic);
                case 1: return d.Weight >= 0.3f;
                case 2: return d.Weight <= -0.3f;
                case 3: return Any(t, TraitNames.GoodSenseOfHumor, TraitNames.PartyAnimal, TraitNames.Childish);
                case 4: return Any(t, TraitNames.Genius, TraitNames.BookWorm) || Skilled(sim, SkillNames.Logic);
                case 5: return Any(t, TraitNames.Artistic) || Skilled(sim, SkillNames.Painting, SkillNames.Guitar, SkillNames.Writing);
                case 6: return Any(t, TraitNames.MeanSpirited, TraitNames.HotHeaded, TraitNames.Rebellious, TraitNames.Daredevil);
                case 7: return Any(t, TraitNames.Good, TraitNames.Friendly, TraitNames.Nurturing);
                case 8: return Any(t, TraitNames.Charismatic) || Skilled(sim, SkillNames.Charisma);
                case 9: return Any(t, TraitNames.NaturalCook) || Skilled(sim, SkillNames.Cooking);
                case 10: return Any(t, TraitNames.Ambitious, TraitNames.Workaholic, TraitNames.Perfectionist);
                case 11: return Any(t, TraitNames.Shy, TraitNames.Loner);
                case 12: return Any(t, TraitNames.Flirty, TraitNames.GreatKisser, TraitNames.HopelessRomantic);
                case TasteRules.Beard: return LookOf(sim).Beard;
                case TasteRules.Glasses: return LookOf(sim).Glasses;
                case TasteRules.Jewels: return LookOf(sim).Jewels;
                case TasteRules.Makeup: return LookOf(sim).Makeup;
                case TasteRules.Dressy: return sim.CurrentOutfitCategory == OutfitCategories.Formalwear;
                case 29: return Any(t, TraitNames.Virtuoso, TraitNames.Rocker) || Skilled(sim, SkillNames.Guitar, SkillNames.Piano, SkillNames.BassGuitar, SkillNames.Drums);
                case 30: return Any(t, TraitNames.LovesTheOutdoors, TraitNames.GreenThumb, TraitNames.Angler, TraitNames.Adventurous) || Skilled(sim, SkillNames.Gardening, SkillNames.Fishing);
                case 31: return Any(t, TraitNames.Neat);
                case 32: return sim.CelebrityManager != null && sim.CelebrityManager.Level >= 2;
                case 33: return sim.Household != null && sim.Household.FamilyFunds >= 100000;
                case 34: return sim.Occupation != null && sim.Occupation.CareerLevel >= 6;
                case 35: return d.IsGhost || d.OccultManager != null && d.OccultManager.HasAnyOccultType();
                case 36: return Any(t, TraitNames.Slob);
                case 37: return Any(t, TraitNames.Grumpy, TraitNames.NoSenseOfHumor);
            }
            return false;
        }

        // ----- L'apparence, lue une fois par heure de jeu -----

        public class Look
        {
            public int Hair = -1, Eyes = -1; // -1 : illisible
            public bool Beard, Glasses, Jewels, Makeup;
            public float Hour;
        }

        private static readonly Dictionary<ulong, Look> sLooks = new Dictionary<ulong, Look>();
        private static MethodInfo sEyeColors;

        public static void Reset() { sLooks.Clear(); }

        public static Look LookOf(Sim sim)
        {
            ulong id = sim.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            Look look;
            if (sLooks.TryGetValue(id, out look) && now >= look.Hour && now - look.Hour < 1f) return look;
            look = new Look();
            look.Hour = now;
            sLooks[id] = look; // avant la lecture : une tenue illisible n'est pas relue a chaque instant
            try { Read(sim, look); }
            catch (Exception ex) { Log.Error(ex); }
            return look;
        }

        private static void Read(Sim sim, Look look)
        {
            GeneticColor[] hair = sim.SimDescription.HairColors;
            if (hair != null && hair.Length > 0 && hair[0] != null)
            {
                Color c = hair[0].ActiveColor;
                look.Hair = c.ARGB == 0 ? -1 : TasteRules.HairOf(c.Red, c.Green, c.Blue);
            }
            SimOutfit outfit = sim.CurrentOutfit;
            if (outfit == null || !outfit.IsValid) return;
            foreach (CASPart part in outfit.Parts)
            {
                switch (part.BodyType)
                {
                    case BodyTypes.Beard: look.Beard = true; break;
                    case BodyTypes.Glasses: look.Glasses = true; break;
                    case BodyTypes.Necklace:
                    case BodyTypes.NoseRing:
                    case BodyTypes.Earrings:
                    case BodyTypes.LeftEarring:
                    case BodyTypes.RightEarring:
                    case BodyTypes.Bracelet:
                    case BodyTypes.Ring: look.Jewels = true; break;
                    case BodyTypes.Lipstick:
                    case BodyTypes.EyeShadow:
                    case BodyTypes.EyeLiner:
                    case BodyTypes.Blush: look.Makeup = true; break;
                    case BodyTypes.EyeColor:
                        if (look.Eyes >= 0) break;
                        // Une couleur d'origine n'est pas toujours ecrite dans la tenue : prendre alors celle de la piece.
                        string preset = outfit.GetPartPreset(part.Key);
                        if (string.IsNullOrEmpty(preset)) preset = CASUtils.PartDataGetDefaultPreset(part.Key);
                        look.Eyes = EyesOf(preset);
                        break;
                }
            }
        }

        // Meme lecture que le nuancier du CAS. Par reflexion : son type de donnees est dans une DLL dont le mod se passe.
        private static int EyesOf(string preset)
        {
            if (string.IsNullOrEmpty(preset)) return -1;
            object entry = SimBuilder.GetPresetEntryFromPresetString(preset);
            if (entry == null) return -1;
            if (sEyeColors == null) sEyeColors = typeof(Sims3.UI.CAS.CAP.CAPEyeUtils).GetMethod("ExtractColorsFromPreset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Color[] colors = sEyeColors == null ? null : sEyeColors.Invoke(null, new object[] { entry }) as Color[];
            if (colors == null) return -1;
            int r = 0, g = 0, b = 0, n = 0;
            foreach (Color c in colors)
            {
                if (c.ARGB == 0) continue; // nuance inutilisee
                r += c.Red; g += c.Green; b += c.Blue; n++;
            }
            return n == 0 ? -1 : TasteRules.EyesOf(r / n, g / n, b / n);
        }

        // Ce qui se lit sur ce Sim, et seulement cela : vide si rien n'est lisible.
        public static string LookText(Sim sim)
        {
            Look l = LookOf(sim);
            string hair = l.Hair < 0 ? "" : Name(l.Hair), eyes = l.Eyes < 0 ? "" : Name(l.Eyes);
            return hair.Length > 0 && eyes.Length > 0 ? hair + ", " + eyes : hair + eyes;
        }
    }
}
