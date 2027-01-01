using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Transmission des emotions, choix a chaud et refoulement.
    public static class Drama
    {
        // Pendant le calcul d'un Sim, ses voisins de piece sont demandes six ou sept fois : une seule recherche suffit.
        private static Sim sRoomFor;
        private static List<Sim> sRoom;

        public static void BeginRoom(Sim sim) { sRoomFor = null; sRoom = FindRoomMates(sim); sRoomFor = sim; }
        public static void EndRoom() { sRoomFor = null; sRoom = null; }

        public static List<Sim> RoomMates(Sim sim) { return sim != null && sim == sRoomFor ? sRoom : FindRoomMates(sim); }

        private static List<Sim> FindRoomMates(Sim sim)
        {
            List<Sim> list = new List<Sim>();
            if (sim.LotCurrent == null || sim.LotCurrent.IsWorldLot) return list;
            foreach (Sim other in sim.LotCurrent.GetSims())
            {
                if (other != null && other != sim && other.RoomId == sim.RoomId && EmotionEngine.CanFeel(other)) list.Add(other);
            }
            return list;
        }

        private static float Liking(Sim a, Sim b)
        {
            Relationship rel = Relationship.Get(a, b, false);
            return rel == null ? 0f : rel.LTR.Liking;
        }

        private static void ChangeLiking(Sim a, Sim b, float amount)
        {
            Relationship rel = Relationship.Get(a, b, true);
            if (rel != null) rel.LTR.UpdateLiking(amount);
        }

        // ----- Transmission -----

        public static void AddContagion(Sim sim, List<Contribution> list)
        {
            if (!Main.kContagion) return;
            List<Contribution> found = new List<Contribution>();
            foreach (Sim other in RoomMates(sim))
            {
                SimState s = Store.Find(other.SimDescription.SimDescriptionId);
                if (s == null || s.Level < 2) continue;
                Emotion caught = EmotionResolver.Caught((Emotion)s.Emotion);
                float w = EmotionResolver.ContagionWeight((Emotion)s.Emotion, s.Level, Liking(sim, other));
                TraitManager from = other.TraitManager, to = sim.TraitManager;
                if (from != null && (from.HasElement(TraitNames.MeanSpirited) || from.HasElement(TraitNames.Charismatic))) w *= 1.2f;
                if (to != null && to.HasElement(TraitNames.Loner)) w *= 0.5f;
                w *= Growth.Contagion(sim);
                w = Math.Min(w, 1.6f);
                if (caught != Emotion.Fine && w > 0.2f) found.Add(new Contribution(EmotionText.Get("ContagionLabel", other.FirstName), caught, w, false));
            }
            // Deux sources au plus : la transmission seule ne depasse pas le niveau 1, donc pas de reaction en chaine.
            found.Sort(delegate(Contribution a, Contribution b) { return b.Weight.CompareTo(a.Weight); });
            for (int i = 0; i < found.Count && i < 2; i++) list.Add(found[i]);
        }

        // ----- Choix a chaud -----

        public static bool HasChoice(Emotion e)
        {
            e = Emotions.Base(e);
            return e == Emotion.Angry || e == Emotion.Sad || e == Emotion.Tense || e == Emotion.Embarrassed;
        }

        public static void Offer(Sim sim, SimState state)
        {
            float now = EmotionEngine.Now();
            if (state.Level < 3 || !HasChoice((Emotion)state.Emotion) || (sim.IsSelectable ? !Main.kChoices : !Main.kNpcReactions)) return;
            if (now - state.LastChoice < Main.kChoiceCooldownHours) return;
            state.LastChoice = now;
            if (!sim.IsSelectable) { Character.React(sim, state, (Emotion)state.Emotion); return; }
            Simulator.AddObject(new ChoiceTask(sim, state.Emotion));
        }

        public static void Apply(Sim sim, SimState state, Emotion e, ThreeButtonDialog.ButtonPressed choice)
        {
            float now = EmotionEngine.Now();
            state.DampEmotion = (int)e;
            e = Emotions.Base(e);
            Growth.Did(sim, choice == ThreeButtonDialog.ButtonPressed.FirstButton ? Deed.Vent : choice == ThreeButtonDialog.ButtonPressed.SecondButton ? Deed.Hold : Deed.Pause, 3f);
            switch (choice)
            {
                case ThreeButtonDialog.ButtonPressed.FirstButton:
                    state.DampFactor = 0.3f; state.DampUntil = now + 6f;
                    AddPressure(state, -40f);
                    if (e == Emotion.Angry || e == Emotion.Tense)
                    {
                        Sim target = Culprit(sim, state, e == Emotion.Tense);
                        if (target != null)
                        {
                            ChangeLiking(sim, target, e == Emotion.Angry ? -15f : -8f);
                            Memories.Add(target, MemoryKind.Dispute, sim.SimDescription.SimDescriptionId, sim.FirstName);
                            Rumors.Witnessed(sim, target, RumorKind.Dispute, 4f);
                            HomeMood.Change(sim, -10f);
                            Pets.OnNoise(sim, Pets.Shout);
                        }
                    }
                    break;
                case ThreeButtonDialog.ButtonPressed.SecondButton:
                    state.DampFactor = 0.4f; state.DampUntil = now + 4f;
                    AddPressure(state, 30f);
                    state.Holds++;
                    break;
                default:
                    state.DampFactor = 0.6f; state.DampUntil = now + 3f;
                    AddPressure(state, 8f);
                    break;
            }
            state.Score *= state.DampFactor;
        }

        // On ne s'en prend pas a quelqu'un qui dort.
        private static List<Sim> Awake(Sim sim) { return RoomMates(sim).FindAll(delegate(Sim x) { return !x.IsSleeping; }); }

        // La personne a qui on en veut le plus ; a defaut, n'importe qui dans la piece.
        private static Sim Culprit(Sim sim, SimState state, bool anyone)
        {
            Sim worst = null;
            float lowest = 0f, now = EmotionEngine.Now();
            List<Sim> mates = Awake(sim);
            foreach (Sim other in mates)
            {
                float score = Memories.Bias(state, other.SimDescription.SimDescriptionId, now) + Math.Min(0f, Liking(sim, other) / 10f);
                if (score < lowest) { lowest = score; worst = other; }
            }
            if (worst == null && anyone && mates.Count > 0) worst = RandomUtil.GetRandomObjectFromList(mates);
            return worst;
        }

        // ----- Refoulement -----

        public static void AddPressure(SimState state, float amount)
        {
            state.Pressure = Math.Max(0f, Math.Min(100f, state.Pressure + amount));
        }

        // Sport, creation, meditation ou confidence : au plus une fois toutes les quatre heures.
        public static void Relieve(Sim sim, float amount)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            if (state == null || state.Pressure <= 0f || now - state.LastRelief < 4f) return;
            state.LastRelief = now;
            AddPressure(state, -amount);
        }

        public static void CheckBurst(Sim sim, SimState state)
        {
            if (state.Pressure < 80f || !RandomUtil.RandomChance(10f)) return;
            List<Sim> mates = Awake(sim);
            if (mates.Count == 0) return;
            Burst(sim, state, RandomUtil.GetRandomObjectFromList(mates));
        }

        public static void Burst(Sim sim, SimState state, Sim victim)
        {
            state.Pressure = 15f;
            state.Bursts++;
            Growth.Did(sim, Deed.Burst, 3f);
            Timeline.Add(sim, "LifeBurst", victim.FirstName, victim.SimDescription.SimDescriptionId);
            state.BurstUntil = EmotionEngine.Now() + 2f;
            state.DampUntil = 0f;
            state.LastChoice = EmotionEngine.Now(); // c'est trop tard pour choisir
            ChangeLiking(sim, victim, -20f);
            Memories.Add(victim, MemoryKind.Dispute, sim.SimDescription.SimDescriptionId, sim.FirstName);
            Rumors.Witnessed(sim, victim, RumorKind.Burst, 6f);
            HomeMood.Change(sim, -15f);
            Pets.OnNoise(sim, Pets.Shout);
            if (sim.IsSelectable || victim.IsSelectable)
            {
                Main.Notify(sim, EmotionText.Get("Burst", sim.FirstName, victim.FirstName), EmotionStyle.Icon(Emotion.Angry, 3));
            }
        }
    }

    // Une boite de dialogue doit s'ouvrir dans sa propre tache, jamais dans une alarme.
    public class ChoiceTask : Task
    {
        private readonly Sim mSim;
        private readonly int mEmotion;

        public ChoiceTask() { }
        public ChoiceTask(Sim sim, int emotion) { mSim = sim; mEmotion = emotion; }

        public override void Simulate()
        {
            try
            {
                if (mSim != null && !Store.sDisabled && GameStates.IsLiveState && EmotionEngine.CanFeel(mSim))
                {
                    SimState state = Store.Get(mSim.SimDescription.SimDescriptionId);
                    string cause = state.Cause.Length > 0 ? EmotionText.Get("MainCause", state.Cause) : "";
                    int like = (int)Emotions.Base((Emotion)mEmotion); // textes de l'emotion modele
                    ThreeButtonDialog.ButtonPressed choice = ThreeButtonDialog.Show(
                        EmotionText.Get("Ask" + like, mSim.FirstName, cause),
                        EmotionText.Get("Vent" + like), EmotionText.Get("Hold" + like), EmotionText.Get("Pause" + like));
                    // Le Sim a pu disparaitre ou le mod etre coupe pendant que la boite etait ouverte.
                    if (!Store.sDisabled && EmotionEngine.CanFeel(mSim))
                    {
                        Drama.Apply(mSim, state, (Emotion)mEmotion, choice);
                        string done = choice == ThreeButtonDialog.ButtonPressed.FirstButton ? "DidVent"
                            : choice == ThreeButtonDialog.ButtonPressed.SecondButton ? "DidHold" : "DidPause";
                        Main.Notify(mSim, EmotionText.Get(done, mSim.FirstName), EmotionStyle.Icon((Emotion)mEmotion, 1));
                        EmotionEngine.Update(mSim);
                    }
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            Simulator.DestroyObject(ObjectId);
        }
    }
}
