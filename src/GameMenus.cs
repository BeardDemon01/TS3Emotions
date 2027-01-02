using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;
using Function = Sims3.UI.Function;

namespace EmotionsTS3
{
    // Accroche le mod au menu du bouton "..." (options) du jeu.
    // Aucune disposition (LAYO) n'est remplacee : on ajoute seulement nos fonctions a celles du jeu.
    public class GameMenus : Task
    {

        private static ObjectGuid sTask = ObjectGuid.InvalidObjectGuid;
        private static Puck sPuck;
        private static SceneMgrWindow sScene;
        private static CASPuck sCas;
        private static bool sEditTown;
        private static List<Function> sActions = new List<Function>(); // une par ligne ajoutee

        // Chaque image, dans cet ordre. Les kVital premieres protegent la sauvegarde : elles sont toujours retentees.
        private const int kVital = 2;
        private static readonly Function[] sSteps = new Function[] { Arrive, Exports.Watch, Hook, CasTastes.Refresh, BetterCas.Refresh, TastePanel.Refresh, OptionsWindow.Refresh, GrowthWindow.Refresh };
        private static readonly bool[] sBroken = new bool[sSteps.Length];

        private static void Arrive() { if (Travels.Pending && GameStates.IsLiveState) Travels.Arrive(); } // meme en pause : une sauvegarde peut suivre

        public static void Start()
        {
            Close();
            Array.Clear(sBroken, 0, sBroken.Length);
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
            sCas = null;
            CasTastes.Reset();
            BetterCas.Reset();
            TastePanel.Reset();
            TasteWindow.Reset();
            OptionsWindow.Reset();
            GrowthWindow.Reset();
        }

        public override void Simulate()
        {
            while (true)
            {
                for (int i = 0; i < sSteps.Length; i++)
                {
                    if (sBroken[i]) continue;
                    try { sSteps[i](); }
                    catch (ResetException) { throw; }
                    catch (Exception ex)
                    {
                        sBroken[i] = i >= kVital; // une fenetre en panne s'arrete seule ; les donnees du joueur, jamais
                        Main.Error(ex);
                    }
                }
                Simulator.Sleep(0); // une image : une attente en ticks de jeu ne finit pas quand le temps est arrete, comme dans le CAS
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
            CASPuck cas = CASPuck.Instance;
            if ((object)cas != (object)sCas)
            {
                if (cas != null && cas.mOptionsButton != null) cas.mOptionsButton.Click += new UIEventHandler<UIButtonClickEventArgs>(OnOptions);
                if (cas == null || cas.mOptionsButton != null) sCas = cas;
            }
            bool edit = GameStates.IsEditTownState;
            if (sEditTown && !edit) TherapyAction.AddToWorld(); // un hopital place ou deplace pendant l'edition, lui aussi
            sEditTown = edit;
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
                SimDescription edited = CasTastes.Current();
                if (info == null || edited == null && (CASPuck.Instance != null || !GameStates.IsLiveState)) return;
                List<string> lines = new List<string>();
                List<Function> actions = new List<Function>();
                if (edited != null)
                {
                    lines.Add(EmotionText.Get("MenuTastes", edited.FirstName));
                    actions.Add(delegate { TasteWindow.Open(CasTastes.Current()); });
                }
                else if (OptionsWindow.Failed) AddLive(lines, actions);
                else
                {
                    lines.Add(EmotionText.Get("MenuOptions"));
                    actions.Add(new Function(OptionsWindow.Open));
                }
                if (!AddLines(info.mOptionIds, ref info.mOptionStrings, lines)) return;
                sActions = actions;
                task.mFunction = new Sims3.UI.FunctionWithParam(ShowOptions);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // De secours : ces reglages sont d'habitude dans la fenetre du mod (OptionsWindow.cs).
        private static void AddLive(List<string> lines, List<Function> actions)
        {
            if (!Store.sDisabled && Main.kMemoryBook && MemoryBook.GameAllows)
            {
                lines.Add(EmotionText.Get(Store.sNoBook ? "MenuBookOn" : "MenuBookOff"));
                actions.Add(new Function(EmotionMenu.ToggleBook));
            }
            if (!Store.sDisabled)
            {
                lines.Add(EmotionText.Get("MenuPace", EmotionMenu.PaceName((Pace)Store.sPace)));
                actions.Add(new Function(EmotionMenu.ChoosePace));
            }
            if (!Store.sDisabled && Main.kHardship)
            {
                lines.Add(EmotionText.Get(Store.sNoHardship ? "MenuHardOn" : "MenuHardOff"));
                actions.Add(delegate { Store.sNoHardship = !Store.sNoHardship; });
            }
            lines.Add(EmotionText.Get(Store.sDisabled ? "MenuEnable" : "MenuUninstall"));
            actions.Add(new Function(EmotionMenu.Toggle));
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
                int line = choice - info.mOptionIds.IndexOf(PuckCommon.OptionsMenuItems.Invalid);
                if (line >= 0 && line < sActions.Count) sActions[line]();
            }
            catch (Exception ex) { Main.Error(ex); }
        }
    }
}
