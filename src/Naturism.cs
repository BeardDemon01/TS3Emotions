using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Mods de naturisme. GetNaked, de cmarNYC, met le Sim dans sa tenue nue jusqu'a ce qu'il se change ; d'autres laissent
    // porter le corps nu comme une tenue ordinaire. Sans eux, rien ne change : ils ne sont que reconnus, jamais appeles.
    // Jeunes adultes et plus ages seulement, et jamais devant un plus jeune.
    public static class Naturism
    {
        public const float Weight = 1.2f; // niveau 1, seul

        // Douche, bain de minuit, massage... : des tenues du jeu, pas un choix de vie.
        private const OutfitCategories kOrdinary = OutfitCategories.Everyday | OutfitCategories.Formalwear | OutfitCategories.Sleepwear
            | OutfitCategories.Swimwear | OutfitCategories.Athletic | OutfitCategories.Outerwear;

        public static bool Ordinary(OutfitCategories c) { return c != OutfitCategories.None && (c & kOrdinary) == c; }

        // Torse nu ne suffit pas : c'est le maillot de bain habituel des hommes.
        public static bool Bare(IEnumerable<CASPart> parts)
        {
            bool below = false;
            foreach (CASPart p in parts)
            {
                if (p.BodyType != BodyTypes.FullBody && p.BodyType != BodyTypes.UpperBody && p.BodyType != BodyTypes.LowerBody) continue;
                if ((p.CategoryFlags & (uint)OutfitCategories.Naked) == 0) return false; // un vrai vetement
                if (p.BodyType != BodyTypes.UpperBody) below = true;
            }
            return below;
        }

        private static bool sGetNaked; // le mod est installe

        // A chaque monde charge : les mods sont alors tous la.
        public static void Detect()
        {
            sGetNaked = false;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.GetType("cmarXmods.AddNaked", false) != null) { sGetNaked = true; return; }
            }
        }

        // Se laver, nager ou dormir nu n'a rien de particulier.
        public static bool Usual(object place)
        {
            if (place == null) return false;
            string name = place.GetType().FullName;
            return name.StartsWith("Sims3.Gameplay.Objects.Plumbing.") || name.StartsWith("Sims3.Gameplay.Objects.Beds.")
                || name.StartsWith("Sims3.Gameplay.Pools.") || name.Contains("Tanning") || name.Contains("Massage") || name.Contains("Sauna");
        }

        private static bool Busy(Sim sim)
        {
            return sim.CurrentInteraction != null && Usual(sim.CurrentInteraction.Target) || sim.Posture != null && (Usual(sim.Posture) || Usual(sim.Posture.Container));
        }

        private static bool Nude(Sim sim)
        {
            try
            {
                OccultManager occult = sim.SimDescription.OccultManager;
                if (occult != null && occult.HasOccultType(OccultTypes.Mermaid) ) return false; // la queue de sirene n'est pas une tenue
                if (sim.CurrentOutfitCategory == OutfitCategories.Naked) return sGetNaked && !Busy(sim);
                if (!Ordinary(sim.CurrentOutfitCategory)) return false;
                SimOutfit outfit = sim.CurrentOutfit;
                return outfit != null && outfit.IsValid && Bare(outfit.Parts);
            }
            catch (Exception ex) { Log.Error(ex); return false; } // une tenue illisible ne prive pas le Sim de ses emotions
        }

        public static void AddContributions(Sim sim, List<Contribution> list)
        {
            if (!Main.kNaturism || !Intimacy.Adult(sim)) return;
            if (sim.LotCurrent == null || sim.LotCurrent.IsWorldLot || !Nude(sim)) return; // en pleine rue, impossible de savoir qui est la
            bool company = false;
            foreach (Sim other in sim.LotCurrent.GetSims())
            {
                if (other == null || other == sim || other.RoomId != sim.RoomId || other.SimDescription == null || !other.SimDescription.IsHuman) continue;
                if (!other.SimDescription.YoungAdultOrAbove) return;
                company = true;
            }
            Add(sim, list, company, sim.IsOutside);
        }

        // company : d'autres adultes dans la piece.
        public static void Add(Sim sim, List<Contribution> list, bool company, bool outside)
        {
            TraitManager t = sim.TraitManager;
            if (!Intimacy.Adult(sim) || t != null && t.HasElement(TraitNames.NeverNude)) return;
            if (company && t != null && t.HasElement(TraitNames.Shy))
            {
                list.Add(new Contribution(EmotionText.Get("NaturistShyLabel"), Emotion.Embarrassed, 1f, false));
                return;
            }
            bool nature = outside && t != null && t.HasElement(TraitNames.LovesTheOutdoors);
            list.Add(new Contribution(EmotionText.Get("NaturistLabel"), nature ? Emotion.Happy : Emotion.Confident, nature ? Weight * 1.3f : Weight, false));
        }
    }
}
