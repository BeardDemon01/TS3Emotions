using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Mods de naturisme : ils laissent porter le corps nu du jeu comme une tenue ordinaire. Sans eux, aucune tenue
    // ordinaire n'est nue, donc rien ne change. Jeunes adultes et plus ages seulement, et jamais devant un plus jeune.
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

        private static bool Nude(Sim sim)
        {
            try
            {
                OccultManager occult = sim.SimDescription.OccultManager;
                if (occult != null && occult.HasOccultType(OccultTypes.Mermaid) || !Ordinary(sim.CurrentOutfitCategory)) return false; // la queue de sirene n'est pas une tenue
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
