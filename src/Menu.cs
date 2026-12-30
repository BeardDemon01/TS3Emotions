using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Clic sur un Sim > Émotions...
    public static class EmotionMenu
    {
        public static void AddTo(Sim sim)
        {
            if (sim == null || sim.SimDescription == null || !sim.SimDescription.IsHuman) return;
            sim.AddInteraction(JournalAction.Singleton, true);
            sim.AddInteraction(LifeAction.Singleton, true);
            sim.AddInteraction(MoveAction.Singleton, true);
            sim.AddInteraction(SoloAction.Singleton, true);
            sim.AddInteraction(ToggleAction.Singleton, true);
        }
    }

    public class JournalAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, JournalAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("MenuJournal"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                return !isAutonomous && !Store.sDisabled && EmotionEngine.CanFeel(target) && Insight.Transparent(target);
            }
        }

        public override bool Run()
        {
            try
            {
                EmotionEngine.Update(Target);
                SimState s = Store.Get(Target.SimDescription.SimDescriptionId);
                string text = EmotionText.Get("Now", Target.FirstName, s.Asleep
                    ? EmotionText.Get(Target.IsFemale ? "AsleepF" : "AsleepM")
                    : EmotionText.Name(s.Level > 0 ? (Emotion)s.Emotion : Emotion.Fine, s.Level, Target.IsFemale));
                if (s.Level > 0 && s.Cause.Length > 0) text += "\n" + EmotionText.Get("MainCause", s.Cause);
                if (s.Secondary != 0) text += "\n" + EmotionText.Get("Mixed", EmotionText.Name((Emotion)s.Secondary, 1, Target.IsFemale));
                if (s.Pressure >= 1f) text += "\n" + EmotionText.Get("Pressure", ((int)s.Pressure).ToString());
                if (s.Wish != 0) text += "\n" + EmotionText.Get("WishNow", Wishes.Name(s.Wish));
                text += Intimacy.Journal(Target, s);
                if (HomeMood.Applies(Target.LotCurrent)) text += "\n" + EmotionText.Get("HomeNow", HomeMood.Name(EmotionResolver.HomeLevel(Store.LotMood(Target.LotCurrent.LotId))));
                SimpleMessageDialog.Show(EmotionText.Get("Title"), text + "\n\n" + EmotionText.Get("Memories") + "\n" + Memories.Journal(s)
                    + (s.Rumors.Count == 0 ? "" : "\n" + EmotionText.Get("Rumors") + "\n" + Rumors.Journal(s)));
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    public class ToggleAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, ToggleAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop)
            {
                return EmotionText.Get(Store.sDisabled ? "MenuEnable" : "MenuUninstall");
            }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous; }
        }

        public override bool Run()
        {
            try
            {
                if (Store.sDisabled) { Store.sDisabled = false; return true; }
                if (!TwoButtonDialog.Show(EmotionText.Get("AskErase"), EmotionText.Get("Erase"), EmotionText.Get("Cancel"))) return true;
                Main.Uninstall();
                SimpleMessageDialog.Show(EmotionText.Get("Title"), EmotionText.Get("Erased"));
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }
}
