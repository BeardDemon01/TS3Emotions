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
    // Le Sim se glisse sous la couette comme pour dormir, avec l'effet et la voix du crac-crac du jeu. Rien d'autre n'est montre.
    public static class PrivateTime
    {
        private const float kMinutes = 40f, kMinLibido = 50f;
        private const string kVoice = "vo_bed_cuddler_woo_lpA"; // voix du jeu de base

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

        // Le jeu couche le Sim lui-meme : trajet, tenue de nuit, couette. Renvoie false si le Sim n'a pas pu aller au bout.
        public static bool Spend(Sim sim, SimState s, PrivateTimeAction action)
        {
            Bed bed = FindBed(sim);
            if (bed == null) return false;
            InteractionInstance enter = EnterSleeping.Singleton.CreateInstance(bed, sim, action.GetPriority(), false, true);
            bool done = false, quiet = false;
            try
            {
                // Annule pendant le coucher, le Sim peut etre deja au lit : il en ressort quand meme.
                if (!enter.RunInteraction() || !InBed(sim, bed) || !Wants(sim) || !Alone(sim, bed.RoomId)) { GetUp(sim, bed); return false; }
                float begin = EmotionEngine.Now();
                UnderCovers(sim, bed, action);
                done = EmotionEngine.Now() - begin >= kMinutes / 60f * 0.9f;
                quiet = Alone(sim, bed.RoomId);
            }
            catch (ResetException) { throw; } // le jeu remet lui-meme le Sim debout
            catch (Exception) { GetUp(sim, bed); throw; }
            GetUp(sim, bed);
            if (done) Complete(sim, s, quiet);
            return done;
        }

        private static bool InBed(Sim sim, Bed bed) { return sim.Posture is SleepingPosture && sim.Posture.Container == bed; }

        // La sortie du lit du jeu, juste apres cette action et avant celles que le joueur a prevues.
        private static void GetUp(Sim sim, Bed bed)
        {
            if (!InBed(sim, bed)) { bed.RemoveFromUseList(sim); return; }
            InteractionInstance exit = sim.Posture.GetStandingTransition();
            if (exit != null) sim.InteractionQueue.AddNext(exit);
        }

        private static void UnderCovers(Sim sim, Bed bed, PrivateTimeAction action)
        {
            VisualEffect effect = null;
            ObjectSound voice = null;
            try
            {
                ((SleepingPosture)sim.Posture).StopZzz(); // il ne dort pas
                string name = bed.TuningBed.WooHooEffectName;
                if (!string.IsNullOrEmpty(name))
                {
                    effect = VisualEffect.Create(name);
                    if (effect != null && effect.ParentTo(bed, Slots.Hash("_FX_0"))) effect.Start();
                }
                voice = new ObjectSound(sim.ObjectId, kVoice);
                voice.StartLoop();
                action.DoTimedLoop(kMinutes, ExitReason.Default);
            }
            finally
            {
                if (effect != null) { effect.Stop(); effect.Dispose(); }
                if (voice != null) { voice.Stop(); voice.Dispose(); }
            }
        }

        // Parties sauvegardees avant la 0.18 pendant ce moment : le Sim y etait invisible, il doit reapparaitre.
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
