using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;

namespace EmotionsTS3
{
    public static class Memories
    {
        public const int Last = (int)MemoryKind.FamilyFired;

        // { emotion, force } dans l'ordre de MemoryKind, jusqu'a FirstNight
        private static readonly Emotion[] sEmotions = new Emotion[]
            { Emotion.Angry, Emotion.Angry, Emotion.Flirty, Emotion.Happy, Emotion.Sad, Emotion.Happy, Emotion.Angry, Emotion.InLove };
        private static readonly float[] sStrengths = new float[] { 3f, 10f, 6f, 9f, 10f, 8f, 5f, 7f };

        public static Emotion EmotionOf(MemoryKind kind)
        {
            switch (kind)
            {
                case MemoryKind.Fight: return Emotion.Angry;
                case MemoryKind.Graduated:
                case MemoryKind.FamilyGraduate:
                case MemoryKind.Promoted: return Emotion.Proud;
                case MemoryKind.Fired:
                case MemoryKind.FamilyFired: return Emotion.Sad;
                case MemoryKind.GrewUp:
                case MemoryKind.FamilyMarriage:
                case MemoryKind.FamilyBirth: return Emotion.Happy;
            }
            return sEmotions[(int)kind];
        }

        private static float StrengthOf(MemoryKind kind)
        {
            switch (kind)
            {
                case MemoryKind.Fight:
                case MemoryKind.Graduated: return 7f;
                case MemoryKind.Fired: return 6f;
                case MemoryKind.GrewUp:
                case MemoryKind.Promoted:
                case MemoryKind.FamilyMarriage:
                case MemoryKind.FamilyBirth: return 5f;
                case MemoryKind.FamilyGraduate:
                case MemoryKind.FamilyFired: return 3f;
            }
            return sStrengths[(int)kind];
        }

        // Ce qui est arrive a un parent, et non au Sim lui-meme.
        public static bool IsNews(int kind) { return kind >= (int)MemoryKind.FamilyMarriage && kind <= Last; }

        // Un mauvais souvenir, qu'il donne ou non de la rancune.
        public static bool IsPainful(int kind)
        {
            return IsBad(kind) || kind == (int)MemoryKind.Death || kind == (int)MemoryKind.Fired || kind == (int)MemoryKind.FamilyFired;
        }

        public static bool IsPainful(MemoryEntry m) { return CustomMemories.IsCustom(m.Kind) ? m.Nature != (int)MemoryNature.Good : IsPainful(m.Kind); }

        // Un tort cause par l'autre.
        public static bool IsBad(MemoryEntry m) { return CustomMemories.IsCustom(m.Kind) ? m.Nature == (int)MemoryNature.Grudge : IsBad(m.Kind); }

        public static bool IsBad(int kind)
        {
            return kind == (int)MemoryKind.Dispute || kind == (int)MemoryKind.Betrayal || kind == (int)MemoryKind.FamilyGrudge
                || kind == (int)MemoryKind.Fight;
        }

        public static void Add(Sim sim, MemoryKind kind, ulong otherId, string otherName)
        {
            Note(sim, kind, otherId, otherName);
            // Meme un souvenir deja note : se disputer encore compte pour la rivalite.
            if (kind == MemoryKind.Dispute) Feuds.Clash(sim, otherId, 1f);
            else if (kind == MemoryKind.Fight || kind == MemoryKind.Betrayal) Feuds.Clash(sim, otherId, 2f);
        }

        private static void Note(Sim sim, MemoryKind kind, ulong otherId, string otherName)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();

            // Le meme evenement repete dans la journee renforce le souvenir au lieu d'en creer un autre.
            foreach (MemoryEntry old in state.Memories)
            {
                // Une naissance ou un mariage touche deux parents : la meme ceremonie, racontee des deux cotes,
                // ne compte qu'une fois. Les autres nouvelles gardent chacune sa personne : deux diplomes le
                // meme jour font deux souvenirs.
                bool bothSides = (kind == MemoryKind.FamilyBirth || kind == MemoryKind.FamilyMarriage)
                    && old.OtherId != otherId && now - old.Hour <= 1f;
                if (old.Kind != (int)kind || old.OtherId != otherId && !bothSides || (kind != MemoryKind.Death && now - old.Hour > 24f)) continue;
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
            if (kind == MemoryKind.Betrayal) state.Betrayals++;
            if (m.Strength >= 6f && kind < MemoryKind.GrewUp) Timeline.Add(sim, "Memory" + (int)kind, otherName);
            Keep(sim, state, m);
            if (kind == MemoryKind.Dispute || kind == MemoryKind.Fight) Echoes.Regret(sim, otherId);
        }

        // Un souvenir decrit par un autre mod.
        public static void Add(Sim sim, CustomMemory c, Sim other, string name)
        {
            if (!CustomMemories.Allows(sim, c, other, name)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            MemoryEntry m = new MemoryEntry();
            m.Kind = CustomMemories.kFirst + Math.Max(1, Math.Min(CustomMemories.kGravities, (int)Math.Round(c.Strength)));
            m.Key = c.Key;
            m.Title = c.Title;
            m.Nature = (int)c.Nature;
            m.OtherId = other == null ? 0 : other.SimDescription.SimDescriptionId;
            m.OtherName = name;
            m.Emotion = (int)c.Emotion;
            m.Strength = c.Strength;
            m.Hour = EmotionEngine.Now();
            // Une conversation retrouve son souvenir par le genre et l'heure : jamais deux a la meme heure.
            while (state.Memories.Exists(delegate(MemoryEntry x) { return x.Hour == m.Hour; })) m.Hour += 0.01f;
            if (m.Strength >= 6f) Timeline.Add(sim, "LifeMemory", EmotionText.Memory(m));
            Keep(sim, state, m);
            if (m.Nature == (int)MemoryNature.Grudge) Feuds.Clash(sim, m.OtherId, 1f);
        }

        private static void Keep(Sim sim, SimState state, MemoryEntry m)
        {
            if (sim.LotCurrent != null && !sim.LotCurrent.IsWorldLot && sim.LotCurrent != sim.LotHome) m.LotId = sim.LotCurrent.LotId;
            int before = state.Memories.Count;
            state.Memories.Add(m);
            // Un Sim non joue garde peu de souvenirs. S'il en a deja plus, d'un temps ou il etait joue, il ne les perd pas.
            Prune(state, EmotionEngine.Now(), sim.IsSelectable ? Main.kMaxMemories : Math.Min(Main.kMaxMemories, Math.Max(Main.kMaxTownMemories, before)));
            MemoryBook.Sync(sim, state);
            if (sim.IsSelectable && !IsNews(m.Kind)) Main.Notify(sim, EmotionText.Get("NewMemory", sim.FirstName, EmotionText.Memory(m)), EmotionStyle.Icon((Emotion)m.Emotion, 2));
            MemoryApi.Tell(sim, m);
        }

        // Le jeu ne remplit le nom du defunt qu'apres l'evenement : on lit donc le moodlet installe.
        public static void NoteMourning(Sim sim)
        {
            BuffMourning.BuffInstanceMourning grief = sim.BuffManager.GetElement(BuffNames.Mourning) as BuffMourning.BuffInstanceMourning;
            if (grief == null || grief.MissedSim == null) return;
            Add(sim, MemoryKind.Death, grief.MissedSim.SimDescriptionId, grief.MissedSim.FirstName);
        }

        public static void Prune(SimState state, float now) { Prune(state, now, Main.kMaxMemories); }

        private static void Prune(SimState state, float now, int max)
        {
            for (int i = state.Memories.Count - 1; i >= 0; i--)
            {
                if (state.Memories[i].Current(now) < 0.5f) state.Memories.RemoveAt(i);
            }
            while (state.Memories.Count > Math.Max(1, max))
            {
                int weakest = 0;
                for (int i = 1; i < state.Memories.Count; i++)
                {
                    if (state.Memories[i].Current(now) < state.Memories[weakest].Current(now)) weakest = i;
                }
                state.Memories.RemoveAt(weakest);
            }
        }

        // Un souvenir romantique ne remue plus rien si les ages se sont ecartes depuis : un ado et un jeune adulte, par exemple.
        public static bool Fits(Sim sim, MemoryEntry m)
        {
            if (m.OtherId == 0 || !IsRomantic(m)) return true;
            Sims3.Gameplay.CAS.SimDescription other = Sims3.Gameplay.CAS.SimDescription.Find(m.OtherId);
            return other == null || sim.SimDescription.CanHaveRomanceWith(other);
        }

        private static bool IsRomantic(MemoryEntry m)
        {
            Emotion e = (Emotion)m.Emotion;
            return Emotions.Base(e) == Emotion.Flirty || Emotions.IsAdult(e);
        }

        // Etre dans la meme piece que quelqu'un ravive les souvenirs lies a cette personne.
        public static void AddContributions(Sim sim, SimState state, float now, List<Contribution> list)
        {
            foreach (MemoryEntry m in state.Memories)
            {
                // Seuls les grands moments (force initiale d'au moins 6) ont un anniversaire.
                int year = m.Strength >= 6f ? EmotionResolver.AnniversaryOf(m.Hour, now, Main.kDaysPerYear) : 0;
                if (year == 0 || !Fits(sim, m)) continue;
                string label = EmotionText.Memory(m);
                list.Add(new Contribution(EmotionText.Get("AnniversaryLabel", label), (Emotion)m.Emotion, 2.5f, false));
                if (m.LastAnniversary == year) continue;
                m.LastAnniversary = year;
                if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Anniversary", sim.FirstName, label), EmotionStyle.Icon((Emotion)m.Emotion, 2));
            }
            float baggage = Baggage(state, now);
            if (baggage != 0f) list.Add(new Contribution(EmotionText.Get(baggage > 0f ? "BaggageGood" : "BaggageBad"), baggage > 0f ? Emotion.Happy : Emotion.Sad, Math.Abs(baggage), false));
            if (state.Memories.Count == 0 || sim.LotCurrent == null || sim.LotCurrent.IsWorldLot) return;
            foreach (MemoryEntry m in state.Memories)
            {
                if (m.LotId == 0 || m.LotId != sim.LotCurrent.LotId || now - m.Hour < 24f || !Fits(sim, m)) continue;
                string label = EmotionText.Memory(m);
                list.Add(new Contribution(EmotionText.Get("PlaceLabel", label), Echoes.Felt(sim, m, now), Math.Min(2f, m.Current(now) * 0.25f), false));
            }
            foreach (Sim other in Drama.RoomMates(sim))
            {
                bool romance = sim.SimDescription.CanHaveRomanceWith(other.SimDescription); // un seul appel par voisin, pas par souvenir
                foreach (MemoryEntry m in state.Memories)
                {
                    if (m.OtherId == 0 || m.OtherId != other.SimDescription.SimDescriptionId) continue;
                    if (IsRomantic(m) && !romance) continue;
                    float w = Math.Min(2.5f, m.Current(now) * 0.35f);
                    list.Add(new Contribution(EmotionText.Get("MemoryLabel", EmotionText.Memory(m)), (Emotion)m.Emotion, w, false));
                }
            }
        }

        // Une vie de bons souvenirs met de bonne humeur, un lourd passe pese. Sous le seuil du niveau 1 : seul, ce fond ne cree aucune emotion.
        public static float Baggage(SimState state, float now)
        {
            if (!Main.kMemoryMood) return 0f;
            float total = 0f;
            foreach (MemoryEntry m in state.Memories) total += IsPainful(m) ? -m.Current(now) : m.Current(now);
            return Math.Abs(total) < 6f ? 0f : Math.Max(-0.7f, Math.Min(0.7f, total * 0.04f));
        }

        private static List<Sim> FamilyOf(Sim sim)
        {
            List<Sim> found = new List<Sim>();
            if (sim.SimDescription == null || sim.SimDescription.Genealogy == null) return found;
            Sims3.Gameplay.Socializing.Genealogy g = sim.SimDescription.Genealogy;
            List<Sims3.Gameplay.Socializing.Genealogy> family = new List<Sims3.Gameplay.Socializing.Genealogy>();
            if (g.Parents != null) family.AddRange(g.Parents);
            if (g.Children != null) family.AddRange(g.Children);
            if (g.Siblings != null) family.AddRange(g.Siblings);
            foreach (Sims3.Gameplay.Socializing.Genealogy member in family)
            {
                Sim s = member == null || member.SimDescription == null ? null : member.SimDescription.CreatedSim;
                if (s != null && s != sim && !found.Contains(s) && EmotionEngine.CanFeel(s)) found.Add(s);
            }
            return found;
        }

        // Parents, enfants, freres et soeurs retiennent les grands moments des leurs.
        public static void TellFamily(Sim sim, MemoryKind news)
        {
            if (!Main.kFamilyNews || !EmotionEngine.CanFeel(sim)) return;
            foreach (Sim member in FamilyOf(sim))
            {
                Sims3.Gameplay.Socializing.Relationship r = Sims3.Gameplay.Socializing.Relationship.Get(member, sim, false);
                if (r != null && r.LTR.Liking < 0f) continue; // en froid : il n'en garde rien
                Add(member, news, sim.SimDescription.SimDescriptionId, sim.FirstName);
            }
        }

        // Qui trahit l'un des notres nous trahit un peu aussi.
        public static void SpreadGrudge(Sim victim, Sim culprit)
        {
            if (!Main.kGrudges) return;
            foreach (Sim sim in FamilyOf(victim))
            {
                Sims3.Gameplay.CAS.SimDescription d = sim.SimDescription;
                if (sim == culprit) continue;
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
                total += IsBad(m) ? -m.Current(now) : m.Current(now);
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
                sb.Append("- ").Append(EmotionText.Memory(m));
                sb.Append(" (" + (days <= 0 ? EmotionText.Get("Today") : EmotionText.Get("DaysAgo", days.ToString())) + ")\n");
            }
            return sb.Length == 0 ? EmotionText.Get("NoMemories") : sb.ToString();
        }
    }
}
