using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Le sandwich se prepare a un plan de travail, avec la planche a decouper et les animations de cuisine du jeu.
    public static class Kitchen
    {
        private const float kStep = 4f; // minutes de jeu par geste
        private static readonly string[] sGestures = new string[] { "Chop_Loop", "Spread_Loop", "Take_Pat_Place" };

        public static bool Usable(Sim sim)
        {
            return sim.SimDescription.TeenOrAbove && sim.LotCurrent != null && sim.LotCurrent == sim.LotHome && Food.LotHasUsableCounter(sim.LotCurrent);
        }

        public static Counter Reach(Sim sim) { return Food.RouteToFreeSurface<Counter>(sim, SurfaceType.Prep, Cabinetry.sCanUseCounterForPrepTestDelegate, null); }

        private static void Destroy(GameObject o)
        {
            if (o == null || o.HasBeenDestroyed) return;
            try { o.UnParent(); }
            finally { o.Destroy(); }
        }

        // Une sauvegarde pendant la preparation laisse la planche dans le monde : plus d'interaction, plus de finally.
        // Elle occupe alors le plan de travail (Cabinetry.IsCounterFree) et personne ne peut la retirer.
        public static void Clean()
        {
            try
            {
                foreach (CuttingBoard orphan in Sims3.Gameplay.Queries.GetObjects<CuttingBoard>())
                    if (IsOrphan(orphan)) Destroy(orphan);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Une planche du jeu porte toujours sa recette : un repas entame, que le joueur peut reprendre. Les notres n'en ont pas.
        public static bool IsOrphan(CuttingBoard board) { return board.CookingProcess == null && board.Parent is Counter; }

        // Une planche ou un ingredient refuse par le jeu n'empeche jamais la suite.
        public static void Prepare(Sim sim, Counter counter)
        {
            CuttingBoard board = null;
            GameObject food = null;
            counter.AddToUseList(sim);
            try
            {
                IGameObject made = GlobalFunctions.CreateObjectOutOfWorld("CuttingBoard");
                board = made as CuttingBoard;
                if (board == null) { if (made != null) made.Destroy(); return; }
                board.RemoveAllInteractions(); // sans recette, ses actions habituelles n'ont pas de sens
                board.Counter = counter;
                board.AddToWorld();
                counter.ParentFood(board);
                food = HandProps.Make("Ingredients");
                if (food != null)
                {
                    if (food.ParentToSlot(board, Slots.Hash("Chop_Slot"))) food.AddToWorld();
                    else { Destroy(food); food = null; }
                }
                Cook(sim, counter, board);
            }
            catch (ResetException) { throw; }
            catch (Exception ex) { Main.Error(ex); }
            finally
            {
                try { Destroy(food); }
                finally
                {
                    try { Destroy(board); }
                    finally { counter.RemoveFromUseList(sim); }
                }
            }
        }

        private static void Cook(Sim sim, Counter counter, CuttingBoard board)
        {
            StateMachineClient machine = StateMachineClient.Acquire(sim, "CuttingBoard");
            machine.SetActor("x", sim);
            machine.SetActor("CuttingBoard", board);
            machine.SetActor("Counter", counter);
            machine.SetParameter("IkSuffix", counter.IkSuffix);
            machine.SetParameter("Skill", sim.SkillManager.GetSkillLevelParameterForJazzGraph(SkillNames.Cooking));
            machine.SetParameter("wasInterrupted", false);
            machine.SetParameter("fromNeutral", true);
            machine.EnterState("x", "Enter - Standing");
            for (int i = 0; i < sGestures.Length && !sim.HasExitReason(ExitReason.UserCanceled); i++)
            {
                if (i > 0) machine.RequestState("x", "Intermediate");
                machine.RequestState("x", sGestures[i]);
                if (sGestures[i].EndsWith("_Loop")) sim.WaitForExitReason(kStep, ExitReason.UserCanceled);
            }
            machine.RequestState("x", "Exit - Standing");
        }
    }
}
