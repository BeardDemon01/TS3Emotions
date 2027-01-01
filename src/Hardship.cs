using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;

namespace EmotionsTS3
{
    // Ce que coutent les emotions negatives. Le joueur peut le couper dans la fenetre des reglages.
    public static class Hardship
    {
        private const float kFloor = -20f; // jamais plus bas a cause du mod : une emotion ne met pas un Sim en danger

        public static bool Active { get { return Main.kHardship && !Store.sNoHardship; } }

        // state : l'emotion vecue depuis le dernier calcul.
        public static void Apply(Sim sim, SimState state, float hours)
        {
            if (!Active || state.Level < 2 || hours <= 0f) return;
            hours = Math.Min(hours, 1f); // un Sim de la ville peut attendre longtemps son tour
            Emotion e = Emotions.Base((Emotion)state.Emotion);
            float wear = EmotionResolver.Wear(e, state.Level) * hours;
            if (wear > 0f) foreach (Feeling f in state.Feelings) if (EmotionResolver.IsPleasant((Emotion)f.Emotion)) f.Until -= wear;

            if (e == Emotion.Angry) Drain(sim, CommodityKind.Hunger, state.Level, hours);
            else if (e == Emotion.Sad) Drain(sim, CommodityKind.Energy, state.Level, hours);
        }

        // Motives.SetValue respecte deja la triche des besoins, les recompenses de vie et les besoins figes.
        private static void Drain(Sim sim, CommodityKind need, int level, float hours)
        {
            if (!sim.IsSelectable || sim.Motives == null || !AutonomyRestrictions.IsMotiveDecayEnabled(sim)) return;
            if (sim.Motives.GetMotive(need) == null) return; // un vampire n'a pas faim
            float value = sim.Motives.GetValue(need);
            if (value > kFloor) sim.Motives.SetValue(need, Math.Max(kFloor, value - EmotionResolver.NeedLoss(level) * hours));
        }
    }
}
