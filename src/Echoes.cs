using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Socializing;

namespace EmotionsTS3
{
    // Ce que l'on ressent apres coup : remords, soulagement, nostalgie, curiosite. Les regles sont dans EmotionCore.cs.
    public static class Echoes
    {
        // victim garde le souvenir d'un tort : celui qui l'a cause peut s'en vouloir, une fois sa colere passee.
        public static void Regret(Sim victim, ulong culpritId)
        {
            SimDescription d = culpritId == 0 ? null : SimDescription.Find(culpritId);
            Sim culprit = d == null ? null : d.CreatedSim;
            if (culprit == victim || !EmotionEngine.CanFeel(culprit) || culprit.TraitManager == null) return;
            if (Tastes.Any(culprit.TraitManager, TraitNames.MeanSpirited, TraitNames.Evil)) return;
            // Entre parent et enfant, la culpabilite a deja sa propre jauge (Family.cs).
            if (Main.kFamilyBonds && (Family.IsParent(d, victim.SimDescription) || Family.IsParent(victim.SimDescription, d))) return;
            Relationship rel = Relationship.Get(culprit, victim, false);
            if (rel == null || rel.LTR.Liking < (d.Household != null && d.Household == victim.Household ? 0f : 20f)) return;
            Feelings.Add(Store.Get(d.SimDescriptionId), Emotion.Guilty, 2.5f, 10f, EmotionText.Get("GuiltLabel", victim.FirstName));
        }

        // other garde-t-il encore le souvenir d'un tort cause par sim ?
        public static bool Wronged(Sim sim, Sim other)
        {
            SimState o = Store.Find(other.SimDescription.SimDescriptionId);
            ulong me = sim.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            return o != null && o.Memories.Exists(delegate(MemoryEntry m) { return m.OtherId == me && Memories.IsBad(m) && m.Current(now) >= 0.5f; });
        }

        // Excuses acceptees : plus rien a se reprocher envers cette personne. Le soulagement suit de lui-meme.
        public static void Ease(SimState s, string name)
        {
            string label = EmotionText.Get("GuiltLabel", name);
            s.Feelings.RemoveAll(delegate(Feeling f) { return f.Emotion == (int)Emotion.Guilty && f.Label == label; });
        }

        // Apres chaque calcul. old : l'emotion d'avant ; causes : tout ce que le Sim ressent maintenant.
        public static void Relief(SimState s, Emotion old, List<Contribution> causes)
        {
            Emotion now = (Emotion)s.Emotion;
            if (s.Peak > 0 && !Has(causes, old))
            {
                float w = now == old || !EmotionResolver.IsHeavy(now) ? EmotionResolver.ReliefWeight(old, s.Peak) : 0f;
                if (w > 0f) Feelings.Add(s, Emotion.Relieved, w, 5f, EmotionText.Get("Relief" + (int)Emotions.Base(old)));
                s.Peak = 0;
            }
            if (now != old) s.Peak = 0;
            if (Has(causes, now) && s.Level > s.Peak) s.Peak = s.Level;
        }

        private static bool Has(List<Contribution> causes, Emotion e)
        {
            return causes.Exists(delegate(Contribution c) { return c.Emotion == e && c.Weight > 0f; });
        }

        // L'emotion d'un souvenir qui revient. Celui d'un autre mod garde l'emotion choisie par ce mod.
        public static Emotion Felt(Sim sim, MemoryEntry m, float now)
        {
            Emotion e = (Emotion)m.Emotion;
            return CustomMemories.IsCustom(m.Kind) ? e : EmotionResolver.Aged(e, Memories.IsPainful(m), (now - m.Hour) / 24f, sim.SimDescription.Elder);
        }

        // Une histoire toute fraiche pique la curiosite, sauf si elle accuse quelqu'un qu'on aime.
        public static void Heard(Sim sim, SimState s, RumorEntry r)
        {
            SimDescription d = SimDescription.Find(r.CulpritId);
            Relationship rel = d == null ? null : Relationship.Get(sim.SimDescription, d, false);
            if (rel == null || rel.LTR.Liking < 40f) Feelings.Add(s, Emotion.Curious, 1.6f, 3f, EmotionText.Get("RumorHeardLabel"));
        }
    }
}
