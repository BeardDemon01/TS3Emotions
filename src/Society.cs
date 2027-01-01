using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Socializing;

namespace EmotionsTS3
{
    // Ce qu'un Sim a vu ou entendu dire. Chacun garde sa propre version de l'histoire.
    public static class Rumors
    {
        private const int kMaxPerSim = 8;
        private const int kMaxHops = 4;          // au-dela, l'histoire ne circule plus
        private static float sLastNotice = -1000f;

        public static void Reset() { sLastNotice = -1000f; }

        public static string Text(RumorEntry r)
        {
            return EmotionText.Get("Rumor" + r.Kind, r.CulpritName, r.VictimName);
        }

        // Les personnes presentes voient la scene ; la victime aussi, evidemment.
        public static void Witnessed(Sim culprit, Sim victim, RumorKind kind, float strength)
        {
            if (!Main.kRumors || !EmotionEngine.CanFeel(culprit) || !EmotionEngine.CanFeel(victim)) return;
            RumorEntry r = new RumorEntry();
            r.Kind = (int)kind;
            r.CulpritId = culprit.SimDescription.SimDescriptionId;
            r.CulpritName = culprit.FirstName;
            r.VictimId = victim.SimDescription.SimDescriptionId;
            r.VictimName = victim.FirstName;
            r.Strength = strength;
            r.Hour = EmotionEngine.Now();
            Learn(victim, r, true); // elle a deja son propre souvenir : rien de plus a son antipathie
            foreach (Sim other in Drama.RoomMates(victim))
            {
                if (other != culprit) Learn(other, r.Copy(), false);
            }
        }

        public static RumorEntry Known(SimState state, RumorEntry r)
        {
            foreach (RumorEntry k in state.Rumors)
            {
                if (k.CulpritId == r.CulpritId && k.VictimId == r.VictimId && Math.Abs(k.Hour - r.Hour) < 1f) return k;
            }
            return null;
        }

        // Renvoie false si l'histoire etait deja connue.
        public static bool Learn(Sim sim, RumorEntry r, bool applied)
        {
            ulong id = sim.SimDescription.SimDescriptionId;
            if (id == r.CulpritId || r.Strength < 1f) return false;
            SimState state = Store.Get(id);
            if (Known(state, r) != null) return false;
            r.Applied = applied;
            state.Rumors.Add(r);
            while (state.Rumors.Count > kMaxPerSim)
            {
                int weakest = 0;
                for (int i = 1; i < state.Rumors.Count; i++) if (state.Rumors[i].Strength < state.Rumors[weakest].Strength) weakest = i;
                state.Rumors.RemoveAt(weakest);
            }
            if (!state.Rumors.Contains(r)) return false; // la plus faible des neuf : evincee du stock, donc pas vraiment apprise
            Distrust(sim, r);
            return true;
        }

        // N'agit que si les deux Sims se connaissent. Sinon la mefiance attend leur rencontre.
        private static void Distrust(Sim sim, RumorEntry r)
        {
            if (r.Applied) return;
            SimDescription culprit = SimDescription.Find(r.CulpritId);
            if (culprit == null) return;
            Relationship rel = Relationship.Get(sim.SimDescription, culprit, false);
            if (rel == null) return;
            r.Applied = true;
            rel.LTR.UpdateLiking(-EmotionResolver.RumorDamage(r.Strength, rel.LTR.Liking));
        }

        // Quelqu'un raconte la meilleure histoire que l'autre ne connait pas.
        public static bool Tell(Sim speaker, Sim listener)
        {
            if (!Main.kRumors || !EmotionEngine.CanFeel(speaker) || !EmotionEngine.CanFeel(listener)) return false;
            SimState from = Store.Find(speaker.SimDescription.SimDescriptionId);
            if (from == null) return false;
            ulong listenerId = listener.SimDescription.SimDescriptionId;
            SimState to = Store.Get(listenerId);

            RumorEntry best = null;
            foreach (RumorEntry r in from.Rumors)
            {
                if (r.CulpritId == listenerId || r.VictimId == listenerId || r.Strength < 1.5f || r.Hops >= kMaxHops || Known(to, r) != null) continue;
                if (best == null || r.Strength > best.Strength) best = r;
            }
            if (best == null) return false;

            bool mean = speaker.TraitManager != null && speaker.TraitManager.HasElement(TraitNames.MeanSpirited);
            RumorEntry told = best.Copy();
            told.Hops++;
            told.Strength = EmotionResolver.Retold(best.Strength, RandomUtil.GetFloat(0f, 1f), mean);
            // De bouche a oreille, l'histoire empire parfois.
            if (told.Hops >= 2 && told.Kind != (int)RumorKind.Betrayal && RandomUtil.RandomChance(20f)) told.Kind = (int)RumorKind.Betrayal;
            if (!Learn(listener, told, false)) return false;
            Echoes.Heard(listener, to, told);
            Announce(listener, told);
            return true;
        }

        private static void Announce(Sim listener, RumorEntry r)
        {
            float now = EmotionEngine.Now();
            if (now - sLastNotice < 3f && now >= sLastNotice) return;
            Household home = Household.ActiveHousehold;
            if (home == null) return;
            bool mine = listener.IsSelectable;
            foreach (SimDescription d in home.SimDescriptions)
            {
                if (d.SimDescriptionId == r.CulpritId || d.SimDescriptionId == r.VictimId) mine = true;
            }
            if (!mine) return;
            sLastNotice = now;
            Main.Notify(listener, EmotionText.Get("Heard", listener.FirstName, Text(r)), EmotionStyle.Icon(Emotion.Tense, 1));
        }

        public static void AddContributions(Sim sim, SimState state, List<Contribution> list)
        {
            if (state.Rumors.Count == 0) return;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                ulong id = other.SimDescription.SimDescriptionId;
                RumorEntry worst = null;
                foreach (RumorEntry r in state.Rumors)
                {
                    if (r.CulpritId != id) continue;
                    Distrust(sim, r);
                    if (r.VictimId == sim.SimDescription.SimDescriptionId) continue; // deja couvert par son souvenir
                    if (worst == null || r.Strength > worst.Strength) worst = r;
                }
                if (worst != null) list.Add(new Contribution(EmotionText.Get("RumorLabel", Text(worst)), Emotion.Tense, Math.Min(1.5f, worst.Strength * 0.25f), false));
            }
        }

        public static float Bias(SimState state, ulong id)
        {
            float total = 0f;
            foreach (RumorEntry r in state.Rumors) if (r.CulpritId == id && r.VictimId != 0) total -= r.Strength * 0.4f;
            return total;
        }

        public static void Forget(SimState state)
        {
            for (int i = state.Rumors.Count - 1; i >= 0; i--)
            {
                state.Rumors[i].Strength *= 0.9f;
                if (state.Rumors[i].Strength < 1f) state.Rumors.RemoveAt(i);
            }
        }

        public static string Journal(SimState state)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = state.Rumors.Count - 1; i >= 0; i--)
            {
                RumorEntry r = state.Rumors[i];
                sb.Append("- ").Append(Text(r)).Append(" (").Append(EmotionText.Get(r.Hops == 0 ? "Seen" : "HeardFrom")).Append(")\n");
            }
            return sb.ToString();
        }
    }

    // Chaque maison garde la trace de ce qui s'y passe, de -100 a 100.
    public static class HomeMood
    {
        public static bool Applies(Lot lot) { return Main.kHomeMood && lot != null && !lot.IsWorldLot && lot.IsResidentialLot; }

        public static void Change(Sim sim, float amount)
        {
            if (sim == null || !Applies(sim.LotCurrent)) return;
            Lot lot = sim.LotCurrent;
            float old = Store.LotMood(lot.LotId), now = Math.Max(-100f, Math.Min(100f, old + amount));
            Store.SetLotMood(lot.LotId, now);
            int before = EmotionResolver.HomeLevel(old), after = EmotionResolver.HomeLevel(now);
            Household home = Household.ActiveHousehold;
            if (before != after && home != null && home.LotHome == lot)
            {
                Main.Notify(sim, EmotionText.Get("HomeChanged", Name(after)), EmotionStyle.Icon(after < before ? Emotion.Tense : Emotion.Happy, 1));
            }
        }

        public static string Name(int level) { return EmotionText.Get("Home" + (level + 2)); }

        // Les gens de la maison la faconnent petit a petit.
        public static void Radiate(Sim sim, SimState state)
        {
            if (state.Level < 2 || !Applies(sim.LotCurrent)) return;
            switch (Emotions.Base((Emotion)state.Emotion))
            {
                case Emotion.Happy:
                case Emotion.Proud:
                case Emotion.Relieved:
                case Emotion.Playful:
                case Emotion.InLove:
                case Emotion.Fulfilled:
                case Emotion.Flirty: Change(sim, 0.3f); break;
                case Emotion.Angry:
                case Emotion.Jealous:
                case Emotion.Sad:
                case Emotion.Tense: Change(sim, -0.3f); break;
            }
        }

        public static void AddContribution(Sim sim, List<Contribution> list)
        {
            if (!Applies(sim.LotCurrent)) return;
            float mood = Store.LotMood(sim.LotCurrent.LotId);
            float w = EmotionResolver.HomeWeight(mood);
            if (w > 0f) list.Add(new Contribution(EmotionText.Get("HomeLabel"), mood > 0f ? Emotion.Happy : Emotion.Tense, w, mood > 0f));
        }
    }
}
