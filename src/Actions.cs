using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Ce que les activites ordinaires font aux emotions.
    public static class ActionEffects
    {
        private static readonly ActionClock sClock = new ActionClock();
        private static readonly Dictionary<EventTypeId, ActionKind> sKinds = new Dictionary<EventTypeId, ActionKind>();

        private static void Map(ActionKind kind, params EventTypeId[] events)
        {
            foreach (EventTypeId id in events) sKinds[id] = kind;
        }

        static ActionEffects()
        {
            Map(ActionKind.Sport, EventTypeId.kWorkedOut);
            Map(ActionKind.Meditation, EventTypeId.kMeditated);
            Map(ActionKind.Swim, EventTypeId.kSwimming);
            Map(ActionKind.Dance, EventTypeId.kSimDanced);
            Map(ActionKind.SlowDance, EventTypeId.kSlowDanced);
            Map(ActionKind.Wash, EventTypeId.kEventTakeBath); // envoye aussi par la douche
            Map(ActionKind.Read, EventTypeId.kReadBook);
            Map(ActionKind.Paint, EventTypeId.kPainted);
            Map(ActionKind.Music, EventTypeId.kPlayedGuitar, EventTypeId.kPlayedPiano, EventTypeId.kPlayedBassGuitar, EventTypeId.kPlayedDrums, EventTypeId.kPlayedLaserHarp);
            Map(ActionKind.Garden, EventTypeId.kGardened);
            Map(ActionKind.Fish, EventTypeId.kWentFishing);
            Map(ActionKind.Win, EventTypeId.kGameWon, EventTypeId.kWonPingPongGame);
            Map(ActionKind.Lose, EventTypeId.kGameLost, EventTypeId.kLostPingPongGame);
            Map(ActionKind.Burn, EventTypeId.kBurntMeal);
            Map(ActionKind.Repair, EventTypeId.kRepairedObject);
            Map(ActionKind.VideoGame, EventTypeId.kPlayedVideoOrComputerGame);
            Map(ActionKind.Tv, EventTypeId.kWatchedTv);
            Map(ActionKind.Stars, EventTypeId.kWatchedStars);
            Map(ActionKind.Clean, EventTypeId.kCleanedObject);
            Map(ActionKind.Learn, EventTypeId.kSkillLevelUp);
            Map(ActionKind.Speech, EventTypeId.kPracticedSpeech);
            Map(ActionKind.Toy, EventTypeId.kPlayedWithToy);
            Map(ActionKind.Mourn, EventTypeId.kMournedSim);
        }

        public static void Reset() { sClock.Reset(); }

        public static void Listen()
        {
            if (!Main.kActionEffects) return;
            foreach (EventTypeId id in sKinds.Keys) EventTracker.AddListener(id, new ProcessEventDelegate(OnAction));
        }

        private static ListenerAction OnAction(Event e)
        {
            try
            {
                Sim sim = e.Actor as Sim;
                ActionKind kind;
                if (!Store.sDisabled && EmotionEngine.CanFeel(sim) && sKinds.TryGetValue(e.Id, out kind)) Happened(sim, kind, "");
            }
            catch (Exception ex) { Main.Error(ex); }
            return ListenerAction.Keep;
        }

        // Un geste accepte agit sur celui qui le recoit.
        public static void OnReceived(Sim sim, Sim from, string social)
        {
            ActionKind kind;
            if (Main.kActionEffects && ActionRules.FromSocial(social, out kind)) Happened(sim, kind, from.FirstName);
        }

        public static void Happened(Sim sim, ActionKind kind, string who)
        {
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState state = Store.Find(id); // un Sim jamais calcule n'a pas d'emotion a changer
            if (state == null) return;
            ActionRule rule = ActionRules.Of(kind);
            if (sClock.Tick(id, (int)kind, EmotionEngine.Now(), rule.Minutes, ActionRules.Cooldown)) Apply(sim, state, rule, who);
        }

        public static void Apply(Sim sim, SimState state, ActionRule rule, string who)
        {
            string label = EmotionText.Get("Act" + rule.Kind, who);
            int level = state.Level, emotion = state.Emotion;
            if (level > 0 && rule.Calms(SoloActs.Kind(state)))
            {
                Calm(state, rule.Calm, 4f);
                if (level >= 2 && sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Soothed", sim.FirstName, label), EmotionStyle.Icon((Emotion)emotion, 1));
            }
            else if (rule.Gives != Emotion.Fine) Feelings.Add(state, rule.Gives, rule.Weight, ActionRules.Hours, label);
        }

        // Apaise l'emotion en cours, meme si sa cause est toujours la. Un apaisement plus fort deja en place est garde.
        public static void Calm(SimState state, float factor, float hours)
        {
            float now = EmotionEngine.Now(), until = now + hours;
            if (state.DampEmotion == state.Emotion && now < state.DampUntil)
            {
                factor = Math.Min(factor, state.DampFactor);
                until = Math.Max(until, state.DampUntil);
            }
            state.DampEmotion = state.Emotion;
            state.DampFactor = factor;
            state.DampUntil = until;
            state.Score *= factor;
        }
    }

    // Actions en solo, possibles seulement sous le coup d'une emotion.
    public static class SoloActs
    {
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        // Une emotion ajoutee par un autre mod a l'action de son modele. Seul endroit ou le numero sauvegarde est traduit.
        public static Emotion Kind(SimState state) { return Emotions.Base((Emotion)state.Emotion); }

        // Du plus expressif au plus simple : le premier que l'age et la tenue du Sim permettent est joue.
        private static ReactionTypes[] Gestures(Emotion e)
        {
            switch (e)
            {
                case Emotion.Happy: return new ReactionTypes[] { ReactionTypes.Smile, ReactionTypes.Cheer, ReactionTypes.Excited };
                case Emotion.Confident: return new ReactionTypes[] { ReactionTypes.PumpFist, ReactionTypes.Bow, ReactionTypes.Cheer };
                case Emotion.Energized: return new ReactionTypes[] { ReactionTypes.Excited, ReactionTypes.StandingExcited, ReactionTypes.Cheer };
                case Emotion.Flirty: return new ReactionTypes[] { ReactionTypes.CheckOut, ReactionTypes.Smile, ReactionTypes.Bow };
                case Emotion.Focused:
                case Emotion.Inspired: return new ReactionTypes[] { ReactionTypes.Think, ReactionTypes.Fascinated, ReactionTypes.Awe };
                case Emotion.Playful:
                case Emotion.Embarrassed: return new ReactionTypes[] { ReactionTypes.Giggle, ReactionTypes.LaughAt, ReactionTypes.StandingLaughAt };
                case Emotion.Angry: return new ReactionTypes[] { ReactionTypes.TantrumIntense, ReactionTypes.TantrumMild, ReactionTypes.Angry, ReactionTypes.Annoyed };
                case Emotion.Bored: return new ReactionTypes[] { ReactionTypes.Think, ReactionTypes.Bored, ReactionTypes.Yawn };
                case Emotion.Dazed: return new ReactionTypes[] { ReactionTypes.HeadPain, ReactionTypes.WipeBrow, ReactionTypes.Yawn };
                case Emotion.Sad: return new ReactionTypes[] { ReactionTypes.Cry, ReactionTypes.CryModerate, ReactionTypes.HeartBroken };
                case Emotion.Scared: return new ReactionTypes[] { ReactionTypes.Shiver, ReactionTypes.Scared, ReactionTypes.WipeBrow };
                case Emotion.InLove: return new ReactionTypes[] { ReactionTypes.Pining, ReactionTypes.Mwah, ReactionTypes.Smile };
                case Emotion.Jealous:
                case Emotion.Craving: return new ReactionTypes[] { ReactionTypes.Shrug, ReactionTypes.Think, ReactionTypes.Annoyed };
                case Emotion.Desire: return new ReactionTypes[] { ReactionTypes.WipeBrow, ReactionTypes.Think };
                case Emotion.Fulfilled: return new ReactionTypes[] { ReactionTypes.Stretch, ReactionTypes.Smile };
            }
            return new ReactionTypes[] { ReactionTypes.Stretch, ReactionTypes.WipeBrow, ReactionTypes.Think };
        }

        public static void Play(Sim sim, Emotion e)
        {
            if (sim.IdleManager == null) return;
            foreach (ReactionTypes gesture in Gestures(e))
            {
                if (!sim.IdleManager.TestReactionAnimation(gesture, false, false)) continue;
                sim.LoopIdle();
                if (sim.IdleManager.PlayReactionAnimation(gesture)) return;
            }
        }

        // La regle de l'emotion ressentie, ou null. why explique pourquoi l'action, visible, n'est pas possible.
        public static SoloRule Find(Sim sim, out string why)
        {
            why = null;
            if (!Main.kEmotionActions || Store.sDisabled || !EmotionEngine.CanFeel(sim) || sim.IsSleeping) return null;
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState state = Store.Find(id);
            if (state == null || state.Level == 0) return null;
            Emotion e = Kind(state);
            SoloRule rule = ActionRules.Solo(e);
            if (rule == null || EmotionResolver.Public(e) != e && !Intimacy.Adult(sim)) return null;
            if (state.Level < rule.MinLevel) why = "SoloWeak";
            else if (!sClock.Ready(id, (int)e, EmotionEngine.Now())) why = "SoloSoon";
            return rule;
        }

        public static bool Allowed(Sim sim)
        {
            string why;
            return Find(sim, out why) != null && why == null;
        }

        // De lui-meme : un Sim gene, effraye ou concentre qui ne va vers personne.
        public static bool PushAutonomous(Sim sim)
        {
            if (!Allowed(sim)) return false;
            InteractionInstance i = SoloAction.Singleton.CreateInstance(sim, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }

        public static void Complete(Sim sim)
        {
            if (!Allowed(sim)) return;
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState state = Store.Get(id);
            Emotion felt = (Emotion)state.Emotion, e = Kind(state);
            SoloRule rule = ActionRules.Solo(e);
            string label = EmotionText.Get("Solo" + (int)e);
            sClock.Use(id, (int)e, EmotionEngine.Now(), ActionRules.SoloCooldown);

            if (rule.Calm < 1f) ActionEffects.Calm(state, rule.Calm, 6f);
            if (rule.Pressure != 0f) Drama.AddPressure(state, rule.Pressure);
            if (rule.Doubt != 0f) state.Doubt = Math.Max(0f, state.Doubt + rule.Doubt);
            if (rule.Home != 0f) HomeMood.Change(sim, rule.Home);
            // Prolonger une emotion : garder celle qui est vraiment ressentie.
            if (rule.Gives != Emotion.Fine) Feelings.Add(state, rule.Gives == e ? felt : rule.Gives, rule.Weight, rule.Hours, label);
            if (rule.Room != Emotion.Fine)
            {
                foreach (Sim other in Drama.RoomMates(sim))
                {
                    if (other.IsSleeping) continue;
                    Feelings.Add(Store.Get(other.SimDescription.SimDescriptionId), rule.Room, 1.8f, 2f, EmotionText.Get("ContagionLabel", sim.FirstName));
                }
            }
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("SoloDone" + (int)e, sim.FirstName), EmotionStyle.Icon(felt, 1));
            EmotionEngine.Update(sim);
        }
    }

    // Clic sur son propre Sim > Émotions... Le jeu le fait se lever avant.
    public class SoloAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, Sim, SoloAction>
        {
            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Menu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop)
            {
                SimState s = a == null || a.SimDescription == null ? null : Store.Find(a.SimDescription.SimDescriptionId);
                Emotion e = s == null ? Emotion.Fine : SoloActs.Kind(s);
                return EmotionText.Get(ActionRules.Solo(e) == null ? "Title" : "Solo" + (int)e);
            }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                if (a != target) return false;
                string why;
                if (SoloActs.Find(a, out why) == null) return false;
                if (why == null) return true;
                tip = delegate { return EmotionText.Get(why); };
                return false;
            }
        }

        public override bool Run()
        {
            try
            {
                SimState state = Store.Find(Actor.SimDescription.SimDescriptionId);
                if (state == null || !SoloActs.Allowed(Actor)) return false; // l'emotion est passee pendant l'attente
                StandardEntry();
                try { SoloActs.Play(Actor, SoloActs.Kind(state)); }
                finally { StandardExit(); }
                if (Actor.HasExitReason(ExitReason.UserCanceled)) return false;
                SoloActs.Complete(Actor);
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
            return true;
        }
    }
}
