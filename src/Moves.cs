using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.RabbitHoles;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Interactions propres a une emotion forte. Le geste vient du jeu, l'effet vient du mod.
    public static class Moves
    {
        // Socials du jeu a essayer dans l'ordre ; null = pas d'interaction pour cette emotion.
        public static string[] Socials(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Angry: return new string[] { "Yell At", "Argue" };
                case Emotion.Jealous: return new string[] { "Argue", "Chat" };
                case Emotion.Sad:
                case Emotion.Scared: return new string[] { "Friendly Hug", "Reveal Secret", "Chat" };
                case Emotion.Embarrassed:
                case Emotion.Tense: return new string[] { "Reveal Secret", "Chat" };
                case Emotion.Playful: return new string[] { "Tell Inside Joke", "Tell Joke" };
                case Emotion.Confident: return new string[] { "Compliment", "Chat" };
                case Emotion.Happy: return new string[] { "Friendly Hug", "Chat" };
                case Emotion.Energized: return new string[] { "Cheer Up", "Chat" };
                case Emotion.Inspired: return new string[] { "Chat" };
                case Emotion.Flirty: return new string[] { "Flirt", "Compliment Appearance" };
                case Emotion.Desire:
                case Emotion.Craving: return new string[] { "Whisper in Ear", "Confess Attraction", "Flirt" };
                case Emotion.InLove: return new string[] { "Gaze Into Eyes", "Confess Attraction", "Flirt" };
                case Emotion.Fulfilled: return new string[] { "Cuddle", "Friendly Hug" };
            }
            return null;
        }

        private static bool Romantic(Emotion e) { return Emotions.Base(e) == Emotion.Flirty || Emotions.IsAdult(e); }

        public static bool Allowed(Sim actor, Sim target)
        {
            if (!Main.kMoves || Store.sDisabled || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target)) return false;
            SimState s = Store.Find(actor.SimDescription.SimDescriptionId);
            if (s == null || s.Level < 2 || target.IsSleeping || Socials((Emotion)s.Emotion) == null) return false;
            Emotion e = Emotions.Base((Emotion)s.Emotion);
            if (e == Emotion.Jealous) return actor.SimDescription.Partner == target.SimDescription;
            if (Romantic(e)) return Intimacy.Compatible(actor, target);
            return e != Emotion.Angry || actor.SimDescription.TeenOrAbove && target.SimDescription.TeenOrAbove;
        }

        public static void Push(Sim actor, Sim target)
        {
            if (!Allowed(actor, target)) return;
            SimState s = Store.Get(actor.SimDescription.SimDescriptionId);
            foreach (string social in Socials((Emotion)s.Emotion))
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.MoveSocial = social;
                s.MoveTarget = target.SimDescription.SimDescriptionId;
                s.MoveEmotion = s.Emotion;
                s.MoveUntil = EmotionEngine.Now() + 2f;
                return;
            }
            Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
        }

        // Le geste a eu lieu : a l'emotion de faire le reste.
        public static void OnSocial(Sim actor, SimState s, Sim target, string social)
        {
            if (string.IsNullOrEmpty(s.MoveSocial) || s.MoveSocial != social || s.MoveTarget != target.SimDescription.SimDescriptionId) return;
            s.MoveSocial = null;
            if (EmotionEngine.Now() > s.MoveUntil) return;
            Effect(actor, s, target, (Emotion)s.MoveEmotion);
        }

        public static void Effect(Sim actor, SimState s, Sim target, Emotion e)
        {
            SimState o = Store.Get(target.SimDescription.SimDescriptionId);
            Relationship rel = Relationship.Get(actor, target, true);
            float now = EmotionEngine.Now();
            string result = "MoveOk";
            Emotion like = Emotions.Base(e);
            if (like == Emotion.Jealous) { Intimacy.Confront(actor, s, target); return; }
            if (Romantic(e))
            {
                if (!Intimacy.Compatible(actor, target)) return;
                float back = Intimacy.Attraction(target, actor);
                if (back >= 50f || like == Emotion.Fulfilled)
                {
                    Feelings.Add(o, like == Emotion.InLove || like == Emotion.Fulfilled ? Emotion.InLove : Emotion.Desire, 2.5f + (back - 50f) / 25f, 4f, EmotionText.Get("DesireLabel", actor.FirstName));
                    if (rel != null) rel.LTR.UpdateLiking(6f);
                    result = "MoveHot";
                }
                else
                {
                    Feelings.Add(s, Emotion.Embarrassed, 3f, 4f, EmotionText.Get("ColdLabel", target.FirstName));
                    result = "MoveCold";
                }
            }
            else switch (like)
            {
                case Emotion.Angry:
                    Drama.AddPressure(s, -25f);
                    s.DampEmotion = (int)e; s.DampFactor = 0.5f; s.DampUntil = now + 6f;
                    result = "MoveVent";
                    break;
                case Emotion.Sad:
                case Emotion.Scared:
                case Emotion.Tense:
                case Emotion.Embarrassed:
                    Drama.AddPressure(s, -20f);
                    s.DampEmotion = (int)e; s.DampFactor = 0.5f; s.DampUntil = now + 6f;
                    if (rel != null) rel.LTR.UpdateLiking(5f);
                    result = "MoveRelief";
                    break;
                default:
                    Feelings.Add(o, e, 2.8f, 4f, EmotionText.Get("ContagionLabel", actor.FirstName));
                    if (rel != null) rel.LTR.UpdateLiking(4f);
                    break;
            }
            Main.Notify(actor, EmotionText.Get(result, actor.FirstName, target.FirstName), EmotionStyle.Icon(e, 2));
        }
    }

    public class MoveAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, MoveAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop)
            {
                SimState s = a == null || a.SimDescription == null ? null : Store.Find(a.SimDescription.SimDescriptionId);
                return EmotionText.Get("Move" + (s == null ? 1 : (int)Emotions.Base((Emotion)s.Emotion)));
            }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && Moves.Allowed(a, target); }
        }

        public override bool Run()
        {
            try { Moves.Push(Actor, Target); }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    public class LifeAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, LifeAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("MenuLife"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                return !isAutonomous && !Store.sDisabled && EmotionEngine.CanFeel(target) && Insight.Transparent(target);
            }
        }

        public override bool Run()
        {
            try { SimpleMessageDialog.Show(EmotionText.Get("LifeOf", Target.FirstName), Timeline.Text(Store.Get(Target.SimDescription.SimDescriptionId))); }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    // A l'hopital : deux heures pour poser ce qui pese.
    public class TherapyAction : RabbitHole.RabbitHoleInteraction<Sim, Hospital>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        // Meme methode que NRaas : reprendre le reglage de la visite normale du batiment.
        public static void AddToWorld()
        {
            if (!Main.kTherapy) return;
            string name = typeof(Definition).FullName, place = typeof(Hospital).FullName;
            if (AutonomyTuning.GetTuning(name, place) == null)
            {
                Type visit = typeof(RabbitHole.VisitRabbitHole.Definition);
                InteractionTuning tuning = AutonomyTuning.GetTuning(visit, visit.FullName, typeof(RabbitHole));
                if (tuning == null) return; // batiment sans reglage de visite
                AutonomyTuning.AddTuning(name, place, tuning);
            }
            foreach (Hospital h in Sims3.Gameplay.Queries.GetObjects<Hospital>()) h.AddInteraction(Singleton, true);
        }

        public override void ConfigureInteraction()
        {
            base.ConfigureInteraction();
            TimedStage stage = new TimedStage(GetInteractionName(), 120f, false, false, true);
            Stages = new List<Stage>(new Stage[] { stage });
            ActiveStage = stage;
        }

        public override bool InRabbitHole()
        {
            float begin = EmotionEngine.Now();
            StartStages();
            bool done = false;
            BeginCommodityUpdates();
            try
            {
                DoLoop(ExitReason.Default);
                done = EmotionEngine.Now() - begin >= 1.9f; // seance interrompue : ni effet, ni facture
            }
            finally { EndCommodityUpdates(done); }
            if (!done) return false;
            try { Complete(Actor); }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }

        public static void Complete(Sim sim)
        {
            if (Store.sDisabled || !EmotionEngine.CanFeel(sim)) return;
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            if (sim.Household != null) sim.Household.ModifyFamilyFunds(-Main.kTherapyCost);
            s.Sessions++;
            s.Doubt *= 0.5f;
            Drama.AddPressure(s, -60f);
            MemoryEntry worst = null;
            foreach (MemoryEntry m in s.Memories)
            {
                if ((Memories.IsBad(m.Kind) || m.Kind == (int)MemoryKind.Death) && (worst == null || m.Current(now) > worst.Current(now))) worst = m;
            }
            if (worst != null) worst.Strength *= 0.6f;
            Feelings.Add(s, Emotion.Happy, 2.5f, 8f, EmotionText.Get("TherapyLabel"));
            Main.Notify(sim, worst == null ? EmotionText.Get("TherapyDone", sim.FirstName)
                : EmotionText.Get("TherapyMemory", sim.FirstName, EmotionText.Memory((MemoryKind)worst.Kind, worst.OtherName)), EmotionStyle.Icon(Emotion.Happy, 1));
        }

        public sealed class Definition : InteractionDefinition<Sim, Hospital, TherapyAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Hospital target, InteractionObjectPair iop) { return EmotionText.Get("MenuTherapy", Main.kTherapyCost.ToString()); }
            public override bool Test(Sim a, Hospital target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                return !isAutonomous && !Store.sDisabled && EmotionEngine.CanFeel(a) && a.SimDescription.TeenOrAbove && a.FamilyFunds >= Main.kTherapyCost;
            }
        }
    }

    // Demarches : seulement celles que le jeu du joueur possede.
    public static class Walks
    {
        private static bool Has(BuffNames sign)
        {
            BuffInstance b;
            Dictionary<ulong, BuffInstance> all = GenericManager<BuffNames, BuffInstance, BuffInstance>.sDictionary;
            return all != null && all.TryGetValue((ulong)sign, out b) && b != null && b.mBuff != null && GameUtils.IsInstalled(b.mBuff.mInfo.mProductVersion);
        }

        public static Sim.WalkStyle For(Emotion e, int level)
        {
            if (level < 2) return Sim.WalkStyle.AutoSelect;
            switch (Emotions.Base(e))
            {
                case Emotion.Sad:
                case Emotion.Embarrassed: return Has(BuffNames.WalkOfShame) ? Sim.WalkStyle.WalkOfShameWalk : Sim.WalkStyle.AutoSelect;
                case Emotion.Confident:
                case Emotion.Fulfilled: return Has(BuffNames.StrideOfPride) ? Sim.WalkStyle.StrideOfPrideWalk : Sim.WalkStyle.AutoSelect;
                case Emotion.Angry:
                case Emotion.Jealous:
                case Emotion.Energized: return Sim.WalkStyle.FastWalk;
            }
            return Sim.WalkStyle.AutoSelect;
        }

        public static void Clear(Sim sim, SimState state)
        {
            if (state.Walk == 0) return;
            SimRoutingComponent r = sim.SimRoutingComponent;
            Sim.WalkStyle old = (Sim.WalkStyle)state.Walk;
            state.Walk = 0;
            if (r != null && r.mWalkStyleRequests != null && r.mWalkStyleRequests.ContainsKey(old) && r.IsWalkStyleRequested(old)) r.UnrequestWalkStyle(old);
        }

        public static void Apply(Sim sim, SimState state)
        {
            SimDescription d = sim.SimDescription;
            Sim.WalkStyle want = Main.kWalkStyles && d.TeenOrAbove && !d.Elder && !d.IsPregnant ? For((Emotion)state.Emotion, state.Level) : Sim.WalkStyle.AutoSelect;
            SimRoutingComponent r = sim.SimRoutingComponent;
            if (r == null || r.mWalkStyleRequests == null) return;
            // Apres un chargement, le jeu a oublie la demande : la refaire.
            if ((int)want == state.Walk && (state.Walk == 0 || r.mWalkStyleRequests.ContainsKey(want) && r.IsWalkStyleRequested(want))) return;
            Clear(sim, state);
            if (want == Sim.WalkStyle.AutoSelect || !r.mWalkStyleRequests.ContainsKey(want)) return;
            r.RequestWalkStyle(want);
            state.Walk = (int)want;
        }
    }

    // Morts emotionnelles : coupees par defaut (kEmotionalDeaths).
    public static class Extremes
    {
        public static void Check(Sim sim, SimState state, float now)
        {
            Emotion e = Emotions.Base((Emotion)state.Emotion);
            bool risky = Main.kEmotionalDeaths && state.Level == 3 && sim.IsSelectable && Intimacy.Adult(sim)
                && (e == Emotion.Angry || e == Emotion.Embarrassed || e == Emotion.Playful);
            if (!risky) { state.ExtremeSince = 0f; state.ExtremeWarned = false; return; }
            if (state.ExtremeSince <= 0f) { state.ExtremeSince = Math.Max(0.01f, now); return; }
            float hours = now - state.ExtremeSince;
            if (hours >= 3f && !state.ExtremeWarned)
            {
                state.ExtremeWarned = true;
                Main.Notify(sim, EmotionText.Get("ExtremeWarning", sim.FirstName), EmotionStyle.Icon((Emotion)state.Emotion, 3));
            }
            if (hours < 6f || sim.SimDescription.IsPregnant || !sim.CanBeKilled() || !RandomUtil.RandomChance(sim.SimDescription.Elder ? 8f : 4f)) return;
            state.ExtremeSince = 0f;
            state.ExtremeWarned = false;
            sim.Kill(SimDescription.DeathType.OldAge);
        }
    }
}
