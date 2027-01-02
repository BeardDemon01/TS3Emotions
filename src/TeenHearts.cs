using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Socializing;

namespace EmotionsTS3
{
    // Les beguins des ados : rien qu'une pensee, notee dans l'etat. Aucune attirance chiffree, aucun geste.
    // Un choix du joueur l'emporte toujours ; sans choix, garcons et filles comptent pareil.
    public static class TeenHearts
    {
        private const float kLiking = 50f, kWait = 72f; // amitie necessaire, et heures entre deux beguins

        private static bool Teen(Sim sim) { return EmotionEngine.CanFeel(sim) && sim.SimDescription.Teen; }

        public static void Update(Sim sim, SimState state, float now)
        {
            if (!Main.kAttraction || !Main.kTeenDiscovery || !Teen(sim)) return;
            if (state.CrushId != 0 && now >= state.CrushAt && now - state.CrushAt < kWait) return;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                if (other.SimDescription.SimDescriptionId == state.CrushId || !Likes(sim, state, other)) continue;
                SimDescription d = other.SimDescription;
                state.CrushId = d.SimDescriptionId;
                state.CrushName = d.FirstName;
                state.CrushAt = now;
                state.Felt |= d.IsMale ? 1 : 2;
                if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("CrushNew", sim.FirstName, d.FirstName));
                return;
            }
        }

        public static bool Likes(Sim sim, SimState state, Sim other)
        {
            if (other == sim || !Teen(sim) || !Teen(other)) return false;
            SimDescription x = sim.SimDescription, y = other.SimDescription;
            if (x.Genealogy != null && y.Genealogy != null && x.Genealogy.IsBloodRelated(y.Genealogy)) return false;
            if (!x.CanHaveRomanceWith(y)) return false;
            Attracted a = Orientation.Shown(x, state);
            if (a != Attracted.Auto && !TasteRules.Includes(a, y.IsMale)) return false;
            Relationship rel = Relationship.Get(sim, other, false);
            if (rel == null || rel.LTR.Liking < kLiking || Tastes.Chill(sim, other) >= 0) return false;
            // Pas chaque ami : un caractere qui plait, ou le hasard propre a ces deux-la.
            return Tastes.Charm(sim, other) >= 0 || EmotionResolver.Mix(x.SimDescriptionId, y.SimDescriptionId) % 4 == 0;
        }

        public static string Journal(Sim sim, SimState state)
        {
            if (!Main.kAttraction || !Teen(sim)) return "";
            string text = "";
            if (Orientation.Chosen(state)) text += "\n" + EmotionText.Get("OrientationNow", Orientation.Describe(sim.SimDescription, state));
            if (!Main.kTeenDiscovery) return text;
            if (state.CrushId != 0 && !string.IsNullOrEmpty(state.CrushName)) text += "\n" + EmotionText.Get("CrushNow", state.CrushName);
            if (state.Felt != 0) text += "\n" + EmotionText.Get("Crush" + state.Felt);
            return text;
        }
    }
}
