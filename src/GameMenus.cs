using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Accroche le mod au menu du bouton "..." (options) du jeu.
    // Aucune disposition (LAYO) n'est remplacee : on ajoute seulement nos fonctions a celles du jeu.
    public class GameMenus : Task
    {
        private const uint kPause = 30;

        private static ObjectGuid sTask = ObjectGuid.InvalidObjectGuid;
        private static Puck sPuck;
        private static SceneMgrWindow sScene;

        public static void Start()
        {
            Close();
            sTask = Simulator.AddObject(new GameMenus());
        }

        public static void Close()
        {
            if (sTask != ObjectGuid.InvalidObjectGuid) Simulator.DestroyObject(sTask);
            sTask = ObjectGuid.InvalidObjectGuid;
            // La fenetre de la scene peut survivre au monde : ne pas s'y accrocher deux fois.
            if (sScene != null)
            {
                sScene.TriggerDown -= new UIEventHandler<UITriggerEventArgs>(OnKey);
            }
            sScene = null;
            sPuck = null;
        }

        public override void Simulate()
        {
            while (true)
            {
                try { Hook(); }
                catch (Exception ex) { Main.Error(ex); return; }
                Simulator.Sleep(kPause);
            }
        }

        // Le jeu recree ses fenetres (mode construction, voyage) : s'accrocher aux nouvelles.
        private static void Hook()
        {
            Puck puck = Puck.Instance;
            if ((object)puck != (object)sPuck)
            {
                Button button = puck == null || puck.mPuckController == null ? null : puck.mPuckController.mOptionsButton;
                if (button != null) button.Click += new UIEventHandler<UIButtonClickEventArgs>(OnOptions);
                if (puck == null || button != null) sPuck = puck;
            }
            if (sScene == null)
            {
                sScene = UIManager.GetSceneWindow();
                if (sScene != null)
                {
                    sScene.TriggerDown += new UIEventHandler<UITriggerEventArgs>(OnKey);
                }
            }
        }

        private static void OnOptions(WindowBase sender, UIButtonClickEventArgs args) { Extend(); }
        private static void OnKey(WindowBase sender, UITriggerEventArgs args) { Extend(); }

        // Le clic vient de preparer le menu "...", qui s'ouvrira juste apres : y glisser nos lignes.
        private static void Extend()
        {
            try
            {
                Sims3.UI.OneShotFunctionWithParams task = PuckCommon.mOptionsTask as Sims3.UI.OneShotFunctionWithParams;
                PuckCommon.OptionsMenuInfo info = task == null ? null : task.mParam as PuckCommon.OptionsMenuInfo;
                if (info == null || !GameStates.IsLiveState) return;
                List<string> lines = new List<string>();
                if (!Store.sDisabled && Main.kMemoryBook && MemoryBook.GameAllows) lines.Add(EmotionText.Get(Store.sNoBook ? "MenuBookOn" : "MenuBookOff"));
                lines.Add(EmotionText.Get(Store.sDisabled ? "MenuEnable" : "MenuUninstall")); // toujours la derniere
                if (!AddLines(info.mOptionIds, ref info.mOptionStrings, lines)) return;
                task.mFunction = new Sims3.UI.FunctionWithParam(ShowOptions);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Juste sous "Options". Faux si nos lignes y sont deja.
        public static bool AddLines(List<PuckCommon.OptionsMenuItems> ids, ref string[] titles, List<string> lines)
        {
            if (ids.Contains(PuckCommon.OptionsMenuItems.Invalid)) return false;
            int at = ids.IndexOf(PuckCommon.OptionsMenuItems.Options) + 1;
            if (at == 0) at = ids.Count;
            List<string> all = new List<string>(titles);
            all.InsertRange(at, lines);
            foreach (string line in lines) ids.Insert(at, PuckCommon.OptionsMenuItems.Invalid);
            titles = all.ToArray();
            return true;
        }

        // Comme PuckCommon.OptionsMenuTask, avec nos lignes en plus.
        private static void ShowOptions(object param)
        {
            PuckCommon.OptionsMenuInfo info = (PuckCommon.OptionsMenuInfo)param;
            PuckCommon puck = info.mPuckCommon;
            int choice = -1;
            try
            {
                if (!puck.CanShowOptionsMenu()) return;
                puck.mOptionsMenuInfo = info;
                choice = PopupMenu.Show(info.mOptionStrings, info.mScreenPos);
            }
            finally { PuckCommon.mOptionsTask = null; }
            if (choice >= 0 && info.mOptionIds[choice] != PuckCommon.OptionsMenuItems.Invalid) puck.OnOptionsMenuSelect(info.mOptionIds[choice]);
            puck.mOptionsMenuInfo = null;
            if (choice < 0 || info.mOptionIds[choice] != PuckCommon.OptionsMenuItems.Invalid) return;
            try
            {
                if (choice == info.mOptionIds.LastIndexOf(PuckCommon.OptionsMenuItems.Invalid)) EmotionMenu.Toggle();
                else EmotionMenu.ToggleBook();
            }
            catch (Exception ex) { Main.Error(ex); }
        }
    }
}
