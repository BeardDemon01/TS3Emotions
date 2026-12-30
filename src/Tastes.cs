using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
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
            Apply(d, s);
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
            s.LikeOne = from.LikeOne; s.LikeTwo = from.LikeTwo; s.TurnOff = from.TurnOff;
            s.LoveStyle = from.LoveStyle;
            Orientation.Choose(d, s, Orientation.Of(from));
            return s;
        }

        // -1 : rien.
        public static void Of(SimDescription d, out int one, out int two, out int off)
        {
            SimState s = StateOf(d);
            if (s == null || !s.TastesSet) { TasteRules.Draw(d.SimDescriptionId, out one, out two, out off); return; }
            one = Valid(s.LikeOne); two = Valid(s.LikeTwo); off = Valid(s.TurnOff);
        }

        private static int Valid(int saved) { return saved > 0 && saved <= TasteRules.Count ? saved - 1 : -1; }

        // Le choix du joueur. Ce qui refroidit ne peut pas plaire en meme temps : le dernier choix gagne.
        public static void Set(SimDescription d, int one, int two, int off, bool likesLast)
        {
            if (off >= 0 && (off == one || off == two))
            {
                if (likesLast) off = -1;
                else { if (one == off) one = -1; if (two == off) two = -1; }
            }
            SimState s = Store.Get(d.SimDescriptionId);
            s.TastesRead = s.TastesSet = true;
            s.LikeOne = one + 1; s.LikeTwo = two == one ? 0 : two + 1; s.TurnOff = off + 1;
            Intimacy.Reset();
        }

        public static void Forget(SimDescription d)
        {
            SimState s = Store.Get(d.SimDescriptionId);
            s.TastesRead = true;
            s.TastesSet = false;
            s.LikeOne = s.LikeTwo = s.TurnOff = 0;
            Intimacy.Reset();
        }

        public static string Name(int taste) { return EmotionText.Get(taste < 0 ? "TasteNone" : "Taste" + taste); }

        public static string LikesText(SimDescription d)
        {
            int one, two, off;
            Of(d, out one, out two, out off);
            return one < 0 ? Name(two) : two < 0 ? Name(one) : Name(one) + ", " + Name(two);
        }

        public static string OffText(SimDescription d)
        {
            int one, two, off;
            Of(d, out one, out two, out off);
            return Name(off);
        }

        // La premiere chose qui plait a a chez b, -1 s'il n'y en a pas.
        public static int Charm(Sim a, Sim b)
        {
            int one, two, off;
            Of(a.SimDescription, out one, out two, out off);
            return one >= 0 && Has(b, one) ? one : two >= 0 && Has(b, two) ? two : -1;
        }

        public static void Compare(Sim a, Sim b, out int likes, out int dislikes)
        {
            int one, two, off;
            Of(a.SimDescription, out one, out two, out off);
            likes = (one >= 0 && Has(b, one) ? 1 : 0) + (two >= 0 && Has(b, two) ? 1 : 0);
            dislikes = off >= 0 && Has(b, off) ? 1 : 0;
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
                    case BodyTypes.EyeColor: if (look.Eyes < 0) look.Eyes = EyesOf(outfit.GetPartPreset(part.Key)); break;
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

        public static string LookText(Sim sim)
        {
            Look l = LookOf(sim);
            return (l.Hair < 0 ? "?" : Name(l.Hair)) + ", " + (l.Eyes < 0 ? "?" : Name(l.Eyes));
        }
    }
}
