using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;

namespace EmotionsTS3
{
    public static class Memories
    {
        // { emotion, force } dans l'ordre de MemoryKind
        private static readonly Emotion[] sEmotions = new Emotion[]
            { Emotion.Angry, Emotion.Angry, Emotion.Flirty, Emotion.Happy, Emotion.Sad, Emotion.Happy, Emotion.Angry, Emotion.InLove };
        private static readonly float[] sStrengths = new float[] { 3f, 10f, 6f, 9f, 10f, 8f, 5f, 7f };

        public static Emotion EmotionOf(MemoryKind kind) { return kind == MemoryKind.Fight ? Emotion.Angry : sEmotions[(int)kind]; }

        private static float StrengthOf(MemoryKind kind) { return kind == MemoryKind.Fight ? 7f : sStrengths[(int)kind]; }

        public static bool IsBad(int kind)
        {
            return kind == (int)MemoryKind.Dispute || kind == (int)MemoryKind.Betrayal || kind == (int)MemoryKind.FamilyGrudge
                || kind == (int)MemoryKind.Fight;
        }

        public static void Add(Sim sim, MemoryKind kind, ulong otherId, string otherName)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();

            // Le meme evenement repete dans la journee renforce le souvenir au lieu d'en creer un autre.
            foreach (MemoryEntry old in state.Memories)
            {
                if (old.Kind != (int)kind || old.OtherId != otherId || (kind != MemoryKind.Death && now - old.Hour > 24f)) continue;
                if (now - old.Hour > 1f && kind == MemoryKind.Dispute) old.Strength = Math.Min(8f, old.Strength + 1f);
                return;
            }

            // Une dispute qui finit en bagarre ne laisse qu'un souvenir : la bagarre.
            for (int i = state.Memories.Count - 1; i >= 0 && otherId != 0; i--)
            {
                MemoryEntry old = state.Memories[i];
                if (old.OtherId != otherId || now - old.Hour > 1f) continue;
                if (kind == MemoryKind.Dispute && old.Kind == (int)MemoryKind.Fight) return;
                if (kind == MemoryKind.Fight && old.Kind == (int)MemoryKind.Dispute) state.Memories.RemoveAt(i);
            }

            MemoryEntry m = new MemoryEntry();
            m.Kind = (int)kind;
            m.OtherId = otherId;
            m.OtherName = otherName;
            m.Emotion = (int)EmotionOf(kind);
            m.Strength = StrengthOf(kind);
            m.Hour = now;
            if (sim.LotCurrent != null && !sim.LotCurrent.IsWorldLot && sim.LotCurrent != sim.LotHome) m.LotId = sim.LotCurrent.LotId;
            state.Memories.Add(m);
            if (kind == MemoryKind.Betrayal) state.Betrayals++;
            if (m.Strength >= 6f) Timeline.Add(sim, "Memory" + (int)kind, otherName);
            Prune(state, now);
            MemoryBook.Sync(sim, state);
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("NewMemory", sim.FirstName, EmotionText.Memory(kind, m.OtherName)), EmotionStyle.Icon((Emotion)m.Emotion, 2));
        }

        // Le jeu ne remplit le nom du defunt qu'apres l'evenement : on lit donc le moodlet installe.
        public static void NoteMourning(Sim sim)
        {
            BuffMourning.BuffInstanceMourning grief = sim.BuffManager.GetElement(BuffNames.Mourning) as BuffMourning.BuffInstanceMourning;
            if (grief == null || grief.MissedSim == null) return;
            Add(sim, MemoryKind.Death, grief.MissedSim.SimDescriptionId, grief.MissedSim.FirstName);
        }

        public static void Prune(SimState state, float now)
        {
            for (int i = state.Memories.Count - 1; i >= 0; i--)
            {
                if (state.Memories[i].Current(now) < 0.5f) state.Memories.RemoveAt(i);
            }
            while (state.Memories.Count > Math.Max(1, Main.kMaxMemories))
            {
                int weakest = 0;
                for (int i = 1; i < state.Memories.Count; i++)
                {
                    if (state.Memories[i].Current(now) < state.Memories[weakest].Current(now)) weakest = i;
                }
                state.Memories.RemoveAt(weakest);
            }
        }

        // Etre dans la meme piece que quelqu'un ravive les souvenirs lies a cette personne.
        public static void AddContributions(Sim sim, SimState state, float now, List<Contribution> list)
        {
            foreach (MemoryEntry m in state.Memories)
            {
                // Seuls les grands moments (force initiale d'au moins 6) ont un anniversaire.
                int year = m.Strength >= 6f ? EmotionResolver.AnniversaryOf(m.Hour, now, Main.kDaysPerYear) : 0;
                if (year == 0) continue;
                string label = EmotionText.Memory((MemoryKind)m.Kind, m.OtherName);
                list.Add(new Contribution(EmotionText.Get("AnniversaryLabel", label), (Emotion)m.Emotion, 2.5f, false));
                if (m.LastAnniversary == year) continue;
                m.LastAnniversary = year;
                if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Anniversary", sim.FirstName, label), EmotionStyle.Icon((Emotion)m.Emotion, 2));
            }
            if (state.Memories.Count == 0 || sim.LotCurrent == null || sim.LotCurrent.IsWorldLot) return;
            foreach (MemoryEntry m in state.Memories)
            {
                if (m.LotId == 0 || m.LotId != sim.LotCurrent.LotId || now - m.Hour < 24f) continue;
                string label = EmotionText.Memory((MemoryKind)m.Kind, m.OtherName);
                list.Add(new Contribution(EmotionText.Get("PlaceLabel", label), (Emotion)m.Emotion, Math.Min(2f, m.Current(now) * 0.25f), false));
            }
            foreach (Sim other in Drama.RoomMates(sim))
            {
                foreach (MemoryEntry m in state.Memories)
                {
                    if (m.OtherId == 0 || m.OtherId != other.SimDescription.SimDescriptionId) continue;
                    float w = Math.Min(2.5f, m.Current(now) * 0.35f);
                    list.Add(new Contribution(EmotionText.Get("MemoryLabel", EmotionText.Memory((MemoryKind)m.Kind, m.OtherName)), (Emotion)m.Emotion, w, false));
                }
            }
        }

        // Qui trahit l'un des notres nous trahit un peu aussi.
        public static void SpreadGrudge(Sim victim, Sim culprit)
        {
            if (!Main.kGrudges || victim.SimDescription == null || victim.SimDescription.Genealogy == null) return;
            Sims3.Gameplay.Socializing.Genealogy g = victim.SimDescription.Genealogy;
            List<Sims3.Gameplay.Socializing.Genealogy> family = new List<Sims3.Gameplay.Socializing.Genealogy>();
            if (g.Parents != null) family.AddRange(g.Parents);
            if (g.Children != null) family.AddRange(g.Children);
            if (g.Siblings != null) family.AddRange(g.Siblings);
            foreach (Sims3.Gameplay.Socializing.Genealogy member in family)
            {
                Sims3.Gameplay.CAS.SimDescription d = member == null ? null : member.SimDescription;
                Sim sim = d == null ? null : d.CreatedSim;
                if (sim == null || sim == culprit || sim == victim || !EmotionEngine.CanFeel(sim)) continue;
                Sims3.Gameplay.Socializing.Relationship ours = Sims3.Gameplay.Socializing.Relationship.Get(sim, victim, false);
                if (ours == null || ours.LTR.Liking < 20f) continue; // on ne prend pas le parti de quelqu'un qu'on n'aime pas
                // L'enfant du couple reste entre les deux : pas de rancune contre son propre parent.
                if (d.Genealogy != null && culprit.SimDescription.Genealogy != null && d.Genealogy.IsBloodRelated(culprit.SimDescription.Genealogy)) continue;
                Add(sim, MemoryKind.FamilyGrudge, culprit.SimDescription.SimDescriptionId, culprit.FirstName);
                Sims3.Gameplay.Socializing.Relationship theirs = Sims3.Gameplay.Socializing.Relationship.Get(sim, culprit, false);
                if (theirs != null) theirs.LTR.UpdateLiking(-10f);
            }
        }

        // Une dispute se pardonne vite ; une trahison demande plusieurs excuses, une par jour au plus.
        public static bool Forgive(SimState state, ulong otherId, float now)
        {
            bool eased = false;
            foreach (MemoryEntry m in state.Memories)
            {
                if (otherId == 0 || m.OtherId != otherId || now - m.LastApology < 24f) continue;
                if (m.Kind == (int)MemoryKind.Dispute || m.Kind == (int)MemoryKind.FamilyGrudge) m.Strength *= 0.3f;
                else if (m.Kind == (int)MemoryKind.Fight) m.Strength *= 0.6f;
                else if (m.Kind == (int)MemoryKind.Betrayal) m.Strength *= 0.9f;
                else continue;
                m.LastApology = now;
                eased = true;
            }
            return eased;
        }

        // Negatif = rancune, positif = attachement.
        public static float Bias(SimState state, ulong otherId, float now)
        {
            float total = Rumors.Bias(state, otherId);
            foreach (MemoryEntry m in state.Memories)
            {
                if (m.OtherId != otherId || otherId == 0) continue;
                total += IsBad(m.Kind) ? -m.Current(now) : m.Current(now);
            }
            return total;
        }

        public static string Journal(SimState state)
        {
            float now = EmotionEngine.Now();
            StringBuilder sb = new StringBuilder();
            for (int i = state.Memories.Count - 1; i >= 0; i--)
            {
                MemoryEntry m = state.Memories[i];
                int days = (int)((now - m.Hour) / 24f);
                sb.Append("- ").Append(EmotionText.Memory((MemoryKind)m.Kind, m.OtherName));
                sb.Append(" (" + (days <= 0 ? EmotionText.Get("Today") : EmotionText.Get("DaysAgo", days.ToString())) + ")\n");
            }
            return sb.Length == 0 ? EmotionText.Get("NoMemories") : sb.ToString();
        }
    }
}
