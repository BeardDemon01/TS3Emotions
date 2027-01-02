using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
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
            Map(ActionKind.Explore, EventTypeId.kDiscoveredStar, EventTypeId.kSimEnteredTomb, EventTypeId.kFoundHiddenDoor, EventTypeId.kExploredTheMausoleum,
                EventTypeId.kExploredDiveWell, EventTypeId.kExploredUnderwaterCave, EventTypeId.kDiscoveredUnchartedIsland, EventTypeId.kFoundMapFrag, EventTypeId.kDiscoveredAPotion,
                EventTypeId.kCollectedRock, EventTypeId.kCollectedGem, EventTypeId.kCollectedMetal, EventTypeId.kCollectedRelic, EventTypeId.kCaughtBug, EventTypeId.kShellCollected);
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
        // Dernier geste de chaque Sim, pour ne pas le rejouer aussitot. Pas sauvegarde.
        private static readonly Dictionary<ulong, string> sLast = new Dictionary<ulong, string>();

        public static void Reset() { sClock.Reset(); sLast.Clear(); }

        // Une emotion ajoutee par un autre mod a l'action de son modele. Les animations, elles, peuvent lui etre propres (Play).
        public static Emotion Kind(SimState state) { return Emotions.Base((Emotion)state.Emotion); }

        // Du plus expressif au plus simple : le premier que l'age et la tenue du Sim permettent est joue.
        // Une liste par emotion, construite au premier appel : les gestes ne changent jamais.
        private static readonly ReactionTypes[] kAnyGestures = new ReactionTypes[] { ReactionTypes.Stretch, ReactionTypes.WipeBrow, ReactionTypes.Think };
        private static readonly ReactionTypes[][] sGestures = new ReactionTypes[EmotionResolver.Count][];

        private static ReactionTypes[] Gestures(Emotion e)
        {
            int i = (int)e;
            if (i < 0 || i >= sGestures.Length) return kAnyGestures; // une emotion ajoutee : les gestes de tout le monde
            return sGestures[i] != null ? sGestures[i] : sGestures[i] = Build((Emotion)i);
        }

        private static ReactionTypes[] Build(Emotion e)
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
                case Emotion.Proud: return new ReactionTypes[] { ReactionTypes.PumpFist, ReactionTypes.Bow, ReactionTypes.Smile };
                case Emotion.Nostalgic: return new ReactionTypes[] { ReactionTypes.Pining, ReactionTypes.Think, ReactionTypes.Smile };
                case Emotion.Curious: return new ReactionTypes[] { ReactionTypes.WhatisThis, ReactionTypes.Fascinated, ReactionTypes.Think };
                case Emotion.Relieved: return new ReactionTypes[] { ReactionTypes.WipeBrow, ReactionTypes.Stretch, ReactionTypes.Smile };
                case Emotion.Guilty: return new ReactionTypes[] { ReactionTypes.WhyMe, ReactionTypes.Think, ReactionTypes.Shrug };
                case Emotion.Lonely: return new ReactionTypes[] { ReactionTypes.Gloomy, ReactionTypes.Pining, ReactionTypes.Think };
            }
            return new ReactionTypes[] { ReactionTypes.Stretch, ReactionTypes.WipeBrow, ReactionTypes.Think };
        }

        // Avec des animations ajoutees : une fois sur deux l'une d'elles, sinon un geste du jeu, pour varier.
        // e : l'emotion ressentie, peut-etre ajoutee par un autre mod.
        public static void Play(Sim sim, Emotion e)
        {
            if (sim.IdleManager == null) return;
            ulong id = sim.SimDescription.SimDescriptionId;
            string last;
            sLast.TryGetValue(id, out last);
            List<string> clips = Clips.Shuffle(Clips.For(sim, e), last);
            if (clips.Count == 0 || RandomUtil.CoinFlip())
            {
                IEnumerable<ReactionTypes> gestures = Gestures(Emotions.Base(e));
                if (clips.Count > 0) gestures = Clips.Shuffle(gestures, last);
                foreach (ReactionTypes gesture in gestures)
                {
                    if (!sim.IdleManager.TestReactionAnimation(gesture, false, false)) continue;
                    Idles.Leave(sim);
                    sim.LoopIdle();
                    if (!sim.IdleManager.PlayReactionAnimation(gesture)) continue;
                    sLast[id] = gesture.ToString();
                    return;
                }
                if (clips.Count == 0) return;
            }
            sLast[id] = clips[0];
            Clips.Play(sim, clips[0]);
        }

        // L'action de l'emotion ressentie est-elle possible maintenant ? Sinon, le menu ne la montre pas.
        public static bool Allowed(Sim sim)
        {
            if (!Main.kEmotionActions || Store.sDisabled || !EmotionEngine.CanFeel(sim) || sim.IsSleeping) return false;
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState state = Store.Find(id);
            if (state == null || state.Level == 0) return false;
            Emotion e = Kind(state);
            SoloRule rule = ActionRules.Solo(e);
            if (rule == null || EmotionResolver.Public(e) != e && !Intimacy.Adult(sim)) return false;
            if (e == Emotion.Flirty && !Intimacy.Adult(sim)) return false; // un ado reve plutot a son beguin (TeenActs)
            return state.Level >= rule.MinLevel && sClock.Ready(id, (int)e, EmotionEngine.Now());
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

    // Clic sur son propre Sim > Tristesse... Le jeu le fait se lever avant.
    public class SoloAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, Sim, SoloAction>, IFeltAction
        {
            private readonly string mMenu = "", mName = "";
            private readonly Emotion mFeeling = Emotion.Fine;

            public Definition() { }
            private Definition(string menu, string name, Emotion feeling) { mMenu = menu; mName = name; mFeeling = feeling; }

            public Emotion Feeling { get { return mFeeling; } }

            // Au clic : une entree au nom de l'emotion du moment, ou rien.
            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (a != target || !SoloActs.Allowed(a)) return;
                SimState s = Store.Get(a.SimDescription.SimDescriptionId);
                results.Add(new InteractionObjectPair(new Definition(EmotionMenu.Path(a, s), Name(s), EmotionMenu.FeelingOf(a)), target, iop.Tuning));
            }

            private static string Name(SimState s) { return EmotionText.Get("Solo" + (int)SoloActs.Kind(s)); }

            public override string[] GetPath(bool isFemale) { return new string[] { mMenu }; }
            // Sans nom : le Sim agit de lui-meme.
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop)
            {
                if (mName.Length > 0) return mName;
                SimState s = a == null || a.SimDescription == null ? null : Store.Find(a.SimDescription.SimDescriptionId);
                return s == null || ActionRules.Solo(SoloActs.Kind(s)) == null ? EmotionText.Get("Title") : Name(s);
            }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return a == target && SoloActs.Allowed(a); }
        }

        public override bool Run()
        {
            try
            {
                SimState state = Store.Find(Actor.SimDescription.SimDescriptionId);
                if (state == null || !SoloActs.Allowed(Actor)) return false; // l'emotion est passee pendant l'attente
                StandardEntry();
                try { SoloActs.Play(Actor, Emotions.Known((Emotion)state.Emotion)); }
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
