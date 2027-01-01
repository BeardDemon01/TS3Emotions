using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;

namespace EmotionsTS3
{
    // On ne remplace AUCUNE methode du jeu : un Sim inoccupe recoit parfois une idee.
    public static class EmotionAutonomy
    {
        private const float kCooldownHours = 3f;

        public static void Consider(Sim sim)
        {
            if (!EmotionEngine.CanFeel(sim) || sim.InteractionQueue == null || sim.InteractionQueue.Count > 0) return;
            if (sim.IsSelectable && !Main.kNudgeActiveHousehold) return;
            if (sim.LotCurrent == null || sim.LotCurrent.IsWorldLot || sim.IsSleeping || sim.IsAtWork) return;
            // Respecter le libre arbitre choisi dans les options du jeu.
            if (!AutonomyRestrictions.IsLocalAutonomyEnabled(sim)) return;

            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            if (Letters.Consider(sim, state, now)) { state.LastNudge = now; return; }
            if (now - state.LastNudge < kCooldownHours) return;
            if (Feuds.Spontaneous(sim, state, now)) { state.LastNudge = now; return; }
            if (MemoryTalks.Spontaneous(sim, state, now)) { state.LastNudge = now; return; }
            if (Family.Spontaneous(sim, state)) { state.LastNudge = now; return; }
            if (Care(sim, state)) { state.LastNudge = now; return; }
            if (state.Level == 0) return;
            if (!RandomUtil.RandomChance(Main.kNudgeChancePerLevel * state.Level)) return;

            Sim target;
            string social = Choose(sim, state, now, out target);
            if (social == null || target == null)
            {
                if (RandomUtil.CoinFlip() && AloneActs.PushAutonomous(sim) || SoloActs.PushAutonomous(sim)) state.LastNudge = now; // personne vers qui aller : il vit l'emotion seul
                return;
            }
            // Une fois sur deux, une des interactions propres a son humeur ; sinon, le geste simple du jeu.
            if (RandomUtil.CoinFlip() && Moves.PushAutonomous(sim, target, false)) { state.LastNudge = now; return; }
            if (ActionData.Get(social) == null) return;

            InteractionInstance instance = new SocialInteractionA.Definition(social, null, null, false)
                .CreateInstance(target, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            if (instance != null && instance.Test() && sim.InteractionQueue.Add(instance)) state.LastNudge = now;
        }

        // Aller vers un proche qui va mal. Un Sim lui-meme en colere, ou mechant, n'y pense pas.
        private static bool Care(Sim sim, SimState state)
        {
            if (state.Level > 0 && Emotions.Base((Emotion)state.Emotion) == Emotion.Angry || sim.TraitManager.HasElement(TraitNames.MeanSpirited)) return false;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                SimState o = Store.Find(other.SimDescription.SimDescriptionId);
                Relationship rel = o == null || o.Level < 2 || other.IsSleeping ? null : Relationship.Get(sim, other, false);
                if (rel == null || rel.LTR.Liking < 30f || Feuds.Rivals(sim.SimDescription, other.SimDescription)) continue;
                return RandomUtil.RandomChance(Main.kNudgeChancePerLevel * o.Level) && Moves.PushAutonomous(sim, other, true);
            }
            return false;
        }

        // Son partenaire d'abord. Sans partenaire, quelqu'un qui plait vraiment. On ne trompe personne a cause du mod.
        private static Sim Lover(Sim sim, SimState state)
        {
            Sim best = null;
            float strongest = 65f;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                if (other.IsSleeping || !Intimacy.Compatible(sim, other)) continue;
                if (sim.SimDescription.Partner == other.SimDescription) return other;
                if (sim.SimDescription.Partner != null || other.SimDescription.Partner != null || Relationship.Get(sim, other, false) == null) continue;
                float a = Intimacy.Attraction(sim, other);
                if (state.Level >= 2 && a > strongest) { strongest = a; best = other; }
            }
            return best;
        }

        // Son partenaire, ou un flirt si les deux sont libres.
        public static bool MayFlirt(SimDescription a, SimDescription b)
        {
            return a.CanHaveRomanceWith(b) && (a.Partner == b || a.Partner == null && b.Partner == null);
        }

        private static string Choose(Sim sim, SimState state, float now, out Sim target)
        {
            Sim liked = null, disliked = null;
            float best = float.MinValue, worst = float.MaxValue;
            foreach (Sim other in sim.LotCurrent.GetSims())
            {
                if (other == sim || !EmotionEngine.CanFeel(other) || other.IsSleeping || other.RoomId != sim.RoomId) continue;
                Relationship rel = Relationship.Get(sim, other, false);
                if (rel == null) continue; // ne se connaissent pas
                float score = rel.LTR.Liking / 10f + Memories.Bias(state, other.SimDescription.SimDescriptionId, now);
                if (score > best && !Feuds.Rivals(sim.SimDescription, other.SimDescription)) { best = score; liked = other; }
                if (score < worst) { worst = score; disliked = other; }
            }

            target = liked;
            bool friendly = liked != null && best > 1f;
            switch (Emotions.Base((Emotion)state.Emotion))
            {
                case Emotion.Angry:
                    // La colere vise la personne en cause ; elle ne deborde qu'au niveau maximal.
                    target = disliked;
                    if (disliked == null || (worst > 0f && state.Level < 3)) return null;
                    // Le jeu reserve "Yell At" aux adolescents et aux adultes.
                    bool grown = sim.SimDescription.TeenOrAbove && disliked.SimDescription.TeenOrAbove;
                    return state.Level == 3 && grown ? "Yell At" : "Argue";
                case Emotion.Sad:
                    return friendly ? "Friendly Hug" : null;
                case Emotion.Flirty:
                    if (!friendly || !sim.SimDescription.TeenOrAbove || !liked.SimDescription.TeenOrAbove) return null;
                    return MayFlirt(sim.SimDescription, liked.SimDescription) && Relationship.Get(sim, liked, false).AreRomantic() ? "Flirt" : null; // couples et flirts existants
                case Emotion.Desire:
                case Emotion.Craving:
                case Emotion.InLove:
                case Emotion.Fulfilled:
                    target = Lover(sim, state);
                    if (target == null) return null;
                    return Emotions.Base((Emotion)state.Emotion) == Emotion.Fulfilled ? "Friendly Hug" : "Flirt";
                case Emotion.Jealous:
                    target = Intimacy.PartnerOf(sim);
                    if (target == null || !Drama.RoomMates(sim).Contains(target) || target.IsSleeping) return null;
                    return state.Level >= 2 ? "Argue" : null;
                case Emotion.Playful:
                    return friendly ? "Tell Joke" : null;
                case Emotion.Happy:
                case Emotion.Confident:
                    return friendly ? "Compliment" : null;
                case Emotion.Bored:
                case Emotion.Tense:
                    return friendly ? "Gossip" : null;
                case Emotion.Inspired:
                case Emotion.Energized:
                case Emotion.Proud:
                case Emotion.Nostalgic:
                    return friendly ? "Chat" : null;
                case Emotion.Curious:
                    return friendly ? "Gossip" : null;
                case Emotion.Relieved:
                    return friendly ? "Friendly Hug" : null;
                case Emotion.Lonely:
                    return liked != null && best > -1f ? "Chat" : null; // une simple connaissance suffit
                case Emotion.Guilty:
                    target = Drama.RoomMates(sim).Find(delegate(Sim o) { return !o.IsSleeping && Echoes.Wronged(sim, o); });
                    return target == null ? null : "Apologize";
            }
            return null; // gene, peur, concentration... : le Sim reste dans son coin
        }
    }
}
