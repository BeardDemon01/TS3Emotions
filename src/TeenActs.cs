using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Actions en solo des ados, en plus de celles de tous : rever, ecrire, ecouter de la musique. Regles dans ActionCore.cs.
    public static class TeenActs
    {
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        public static List<TeenRule> Find(Sim sim)
        {
            List<TeenRule> all = new List<TeenRule>();
            if (!Main.kEmotionActions || Store.sDisabled || !EmotionEngine.CanFeel(sim) || !sim.SimDescription.Teen || sim.IsSleeping) return all;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            if (s == null || s.Level == 0) return all;
            foreach (TeenRule r in ActionRules.Teens)
                if (r.Suits(SoloActs.Kind(s)) && sClock.Ready(sim.SimDescription.SimDescriptionId, r.Id, EmotionEngine.Now())) all.Add(r);
            return all;
        }

        public static TeenRule Get(Sim sim, int id) { return Find(sim).Find(delegate(TeenRule r) { return r.Id == id; }); }

        public static void Play(Sim sim, int id)
        {
            ReactionTypes[] gestures = id == 1 ? new ReactionTypes[] { ReactionTypes.Smile, ReactionTypes.Think }
                : id == 2 ? new ReactionTypes[] { ReactionTypes.Think, ReactionTypes.Fascinated } : new ReactionTypes[] { ReactionTypes.Stretch, ReactionTypes.Smile };
            if (sim.IdleManager == null) return;
            foreach (ReactionTypes g in gestures)
            {
                if (!sim.IdleManager.TestReactionAnimation(g, false, false)) continue;
                Idles.Leave(sim);
                sim.LoopIdle();
                if (sim.IdleManager.PlayReactionAnimation(g)) return;
            }
        }

        public static void Complete(Sim sim, int id)
        {
            TeenRule r = Get(sim, id);
            if (r == null) return;
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            sClock.Use(sim.SimDescription.SimDescriptionId, id, EmotionEngine.Now(), ActionRules.SoloCooldown);
            if (r.Calm < 1f) ActionEffects.Calm(s, r.Calm, 5f);
            Drama.AddPressure(s, r.Pressure);
            if (r.Gives != Emotion.Fine) Feelings.Add(s, r.Gives, 1.8f, 4f, EmotionText.Get("Teen" + id));
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("TeenDone" + id, sim.FirstName), EmotionStyle.Icon(r.Gives == Emotion.Fine ? Emotion.Happy : r.Gives, 1));
            EmotionEngine.Update(sim);
        }
    }

    public class TeenAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, Sim, TeenAction>, IFeltAction
        {
            public readonly int Id;
            private readonly string mMenu = "";
            private readonly Emotion mFeeling = Emotion.Fine;

            public Definition() { }
            private Definition(int id, string menu, Emotion feeling) { Id = id; mMenu = menu; mFeeling = feeling; }

            public Emotion Feeling { get { return mFeeling; } }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (a != target) return;
                foreach (TeenRule r in TeenActs.Find(a))
                    results.Add(new InteractionObjectPair(new Definition(r.Id, EmotionMenu.Path(a, Store.Get(a.SimDescription.SimDescriptionId)), EmotionMenu.FeelingOf(a)), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get(Id == 0 ? "Title" : "Teen" + Id); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && a == target && TeenActs.Get(a, Id) != null; }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d == null || TeenActs.Get(Actor, d.Id) == null) return false;
                StandardEntry();
                try { TeenActs.Play(Actor, d.Id); }
                finally { StandardExit(); }
                if (Actor.HasExitReason(ExitReason.UserCanceled)) return false;
                TeenActs.Complete(Actor, d.Id);
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
            return true;
        }
    }
}
