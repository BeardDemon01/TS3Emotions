using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Beds;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Un adulte en manque et sans partenaire, seul chez lui. REGLE : jeune adulte et plus, verifie a chaque etape.
    // Tout est hors champ : le Sim va pres de son lit, disparait, puis revient. Ni animation, ni image.
    public static class PrivateTime
    {
        private const float kMinutes = 40f, kMinLibido = 50f;

        public static bool Wants(Sim sim)
        {
            if (!Main.kPrivateTime || !Main.kLibido || Store.sDisabled || !Intimacy.Adult(sim) || sim.SimDescription.Partner != null) return false;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            if (s == null || s.Level == 0 || s.Libido < kMinLibido || !Orientation.Desires(s)) return false;
            Emotion e = Emotions.Base((Emotion)s.Emotion);
            return e == Emotion.Craving || e == Emotion.Desire;
        }

        public static bool Allowed(Sim sim)
        {
            return Wants(sim) && !sim.IsSleeping && sim.LotCurrent != null && sim.LotCurrent == sim.LotHome && FindBed(sim) != null;
        }

        private static bool Alone(Sim sim, int room)
        {
            foreach (Sim other in sim.LotCurrent.GetSims()) if (other != null && other != sim && other.RoomId == room) return false;
            return true;
        }

        // Un lit libre, dans une piece ou il n'y a personne ; le sien s'il en a un.
        public static Bed FindBed(Sim sim)
        {
            Bed found = null;
            foreach (Bed bed in sim.LotHome.GetObjects<Bed>())
            {
                if (bed.InUse || bed.IsTent || !Alone(sim, bed.RoomId)) continue;
                if (bed.GetPartOwnedBy(sim) != null) return bed;
                if (found == null) found = bed;
            }
            return found;
        }

        // Renvoie false si le Sim n'a pas pu aller au bout.
        public static bool Spend(Sim sim, SimState s, PrivateTimeAction action)
        {
            Bed bed = FindBed(sim);
            if (bed == null || !sim.RouteToObjectRadius(bed, 1.2f) || bed.InUse || !Alone(sim, bed.RoomId)) return false;
            float begin = EmotionEngine.Now();
            bed.AddToUseList(sim);
            s.OutOfSight = true;
            try
            {
                sim.FadeOut(true);
                action.DoTimedLoop(kMinutes, ExitReason.Default);
            }
            finally
            {
                bed.RemoveFromUseList(sim);
                Return(sim, s);
            }
            if (EmotionEngine.Now() - begin < kMinutes / 60f * 0.9f) return false;
            Complete(sim, s, Alone(sim, sim.RoomId));
            return true;
        }

        // Aussi apres un chargement : une partie sauvegardee a ce moment-la ne doit pas garder un Sim invisible.
        public static void Return(Sim sim, SimState s)
        {
            if (!s.OutOfSight) return;
            s.OutOfSight = false;
            sim.FadeIn(false);
        }

        public static void Complete(Sim sim, SimState s, bool quiet)
        {
            if (!Wants(sim)) return;
            Emotion felt = (Emotion)s.Emotion;
            s.Libido *= 0.15f;
            ActionEffects.Calm(s, 0.2f, 8f);
            Drama.AddPressure(s, -25f);
            Feelings.Add(s, Emotion.Happy, 2.5f, 6f, EmotionText.Get("PrivateLabel"));
            if (!quiet) Feelings.Add(s, Emotion.Embarrassed, 3f, 4f, EmotionText.Get("PrivateCaught"));
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get(quiet ? "PrivateDone" : "PrivateOops", sim.FirstName), EmotionStyle.Icon(quiet ? Emotion.Happy : Emotion.Embarrassed, 1));
            EmotionEngine.Update(sim);
        }
    }

    public class PrivateTimeAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, Sim, PrivateTimeAction>, IFeltAction
        {
            private readonly string mMenu = "";
            private readonly Emotion mFeeling = Emotion.Fine;

            public Definition() { }
            private Definition(string menu, Emotion feeling) { mMenu = menu; mFeeling = feeling; }

            public Emotion Feeling { get { return mFeeling; } }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (a != target || !PrivateTime.Allowed(a)) return;
                results.Add(new InteractionObjectPair(new Definition(EmotionMenu.Path(a, Store.Get(a.SimDescription.SimDescriptionId)), EmotionMenu.FeelingOf(a)), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("Private"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && a == target && PrivateTime.Allowed(a); }
        }

        public override bool Run()
        {
            try
            {
                if (!PrivateTime.Allowed(Actor)) return false;
                StandardEntry();
                try { return PrivateTime.Spend(Actor, Store.Get(Actor.SimDescription.SimDescriptionId), this); }
                finally { StandardExit(); }
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
