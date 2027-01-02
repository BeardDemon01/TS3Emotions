using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;

namespace EmotionsTS3
{
    // Chaque monde recharge ses propres donnees du mod. Les Sims en voyage emportent donc les leurs, a l'aller comme au retour :
    // sinon le sejour serait oublie, et les bonus de competence que le jeu ramene avec le Sim ne seraient plus jamais retires.
    public static class Travels
    {
        private static Dictionary<ulong, SimState> sLuggage;
        private static float sLeft;
        private static bool sDisabled, sNoBook, sNoHardship;
        private static int sPace;
        private static Dictionary<string, string> sSettings;

        private static float sClock; // derniere heure connue du monde, lue avant que le jeu ne l'arrete

        public static void Tick() { sClock = EmotionEngine.Now(); }

        // Le monde se ferme.
        public static void Leave(List<ulong> travelers)
        {
            sLuggage = null;
            if (travelers == null) return;
            sLuggage = new Dictionary<ulong, SimState>();
            foreach (ulong id in travelers)
            {
                sLuggage[id] = Store.Find(id); // null : rien, et surtout pas l'ancien etat garde par l'autre monde
            }
            sLeft = sClock;
            sDisabled = Store.sDisabled;
            sNoBook = Store.sNoBook;
            sNoHardship = Store.sNoHardship;
            sPace = Store.sPace;
            sSettings = Store.sSettings;
        }

        // Les voyageurs ne sont pas encore installes : ne rien calculer avant.
        public static bool Pending { get { return sLuggage != null; } }

        // Le jeu a installe les voyageurs avec leurs competences : leur rendre leurs donnees. L'horloge n'est pas la meme d'un monde a l'autre.
        public static void Arrive()
        {
            if (sLuggage == null) return;
            Dictionary<ulong, SimState> luggage = sLuggage;
            sLuggage = null;
            float gap = EmotionEngine.Now() - sLeft;
            foreach (KeyValuePair<ulong, SimState> pair in luggage)
            {
                if (pair.Value == null) { Store.Remove(pair.Key); continue; }
                pair.Value.Shift(gap);
                Store.Put(pair.Key, pair.Value);
            }
            Store.sNoBook = sNoBook;
            Store.sNoHardship = sNoHardship;
            Store.sPace = sPace;
            Store.sSettings = sSettings;
            CustomSettings.Refresh();
            if (sDisabled && !Store.sDisabled) Main.Uninstall(); // coupe pendant le sejour : nettoyer aussi ce monde
            Store.sDisabled = sDisabled;
        }
    }

    // La bibliotheque et le demenagement copient les competences d'un Sim, mais pas les donnees du mod :
    // les bonus y resteraient pour toujours. Ils sont donc retires tant qu'un foyer peut etre copie.
    public static class Exports
    {
        private static bool sOpen;

        public static bool Open { get { return sOpen; } }

        public static void Reset() { sOpen = false; }

        // Appele a chaque image par GameMenus, meme quand le temps est arrete.
        public static void Watch() { Set(GameStates.IsEditTownState || GameStates.sIsMovingWorlds); }

        public static void Set(bool open)
        {
            if (open == sOpen) return;
            sOpen = open;
            if (!open) return; // le prochain calcul de chaque Sim remet les siens
            foreach (ulong id in Store.Ids())
            {
                SimState s = Store.Find(id);
                if (s == null || s.Skills.Count == 0) continue;
                EmotionEngine.RemoveSkills(SimDescription.Find(id), s);
            }
        }
    }
}
