using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.GameEntry;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Accroche le mod aux menus du jeu : bouton "..." (options) et journal d'aventure.
    // Aucune disposition (LAYO) n'est remplacee : on ajoute seulement nos fonctions a celles du jeu.
    public class GameMenus : Task
    {
        private const uint kPause = 30;
        private const uint kJournalTab = 116351444;   // onglet du panneau des opportunites, cache sans Destination Aventure

        private static ObjectGuid sTask = ObjectGuid.InvalidObjectGuid;
        private static Puck sPuck;
        private static SceneMgrWindow sScene;
        private static OpportunitiesPanel sPanel;

        public static bool HasAdventures { get { return GameUtils.IsInstalled(ProductVersion.EP1); } }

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
                sScene.Tick -= new UIEventHandler<UIEventArgs>(OnFrame);
            }
            sScene = null;
            sPuck = null;
            sPanel = null;
            JournalPage.Forget();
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
                    sScene.Tick += new UIEventHandler<UIEventArgs>(OnFrame);
                }
            }
            OpportunitiesPanel panel = OpportunitiesPanel.Instance;
            if ((object)panel != (object)sPanel)
            {
                sPanel = panel;
                Button tab = panel == null || HasAdventures ? null : panel.GetChildByID(kJournalTab, true) as Button;
                if (tab != null)
                {
                    tab.Click += new UIEventHandler<UIButtonClickEventArgs>(OnJournalTab);
                    if (!GameUtils.IsInstalled(ProductVersion.EP9)) MakeRoom(panel);
                    tab.Visible = true;
                }
            }
        }

        // Sans aucun onglet, le jeu cache leur colonne : l'afficher et decaler le reste, comme il le fait avec l'extension.
        private static void MakeRoom(OpportunitiesPanel panel)
        {
            if (panel.mOpportunityTabWindow == null || panel.mOpportunityTabWindow.Visible) return;
            for (uint id = kJournalTab - 3; id < kJournalTab; id++)
            {
                WindowBase other = panel.GetChildByID(id, true);
                if (other != null) other.Visible = false;
            }
            panel.mOpportunityTabWindow.Visible = true;
            Rect right = panel.mOpportunityRightSideWin.Area;
            panel.mOpportunityRightSideWin.Area = new Rect(new Vector2(right.TopLeft.x + 30f, right.TopLeft.y), right.BottomRight);
            Rect scroll = panel.mScrollWindow.Area;
            panel.mScrollWindow.Area = new Rect(scroll.TopLeft, new Vector2(scroll.BottomRight.x - 30f, scroll.BottomRight.y));
        }

        private static void OnJournalTab(WindowBase sender, UIButtonClickEventArgs args)
        {
            try { args.Handled = true; JournalPage.Open(); }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Un journal ouvert met les taches du jeu en pause : seul ce signal de l'interface arrive encore.
        private static void OnFrame(WindowBase sender, UIEventArgs args)
        {
            try { JournalPage.Watch(); }
            catch (Exception ex) { Main.Error(ex); }
        }

        private static void OnOptions(WindowBase sender, UIButtonClickEventArgs args) { Extend(); }
        private static void OnKey(WindowBase sender, UITriggerEventArgs args) { Extend(); }

        // Le clic vient de preparer le menu "...", qui s'ouvrira juste apres : y glisser notre ligne.
        private static void Extend()
        {
            try
            {
                Sims3.UI.OneShotFunctionWithParams task = PuckCommon.mOptionsTask as Sims3.UI.OneShotFunctionWithParams;
                PuckCommon.OptionsMenuInfo info = task == null ? null : task.mParam as PuckCommon.OptionsMenuInfo;
                if (info == null || !GameStates.IsLiveState) return;
                if (!AddLine(info.mOptionIds, ref info.mOptionStrings, EmotionText.Get(Store.sDisabled ? "MenuEnable" : "MenuUninstall"))) return;
                task.mFunction = new Sims3.UI.FunctionWithParam(ShowOptions);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Juste sous "Options". Faux si la ligne y est deja.
        public static bool AddLine(List<PuckCommon.OptionsMenuItems> ids, ref string[] titles, string title)
        {
            if (ids.Contains(PuckCommon.OptionsMenuItems.Invalid)) return false;
            int at = ids.IndexOf(PuckCommon.OptionsMenuItems.Options) + 1;
            if (at == 0) at = ids.Count;
            List<string> all = new List<string>(titles);
            all.Insert(at, title);
            ids.Insert(at, PuckCommon.OptionsMenuItems.Invalid);
            titles = all.ToArray();
            return true;
        }

        // Comme PuckCommon.OptionsMenuTask, avec notre ligne en plus.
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
            try { EmotionMenu.Toggle(); }
            catch (Exception ex) { Main.Error(ex); }
        }
    }

    // La page du mod dans le journal d'aventure. Sans l'extension, le journal ne contient qu'elle.
    // Elle emprunte la page de presentation d'une destination (titre et texte) et cache ce qui parle de voyage.
    public static class JournalPage
    {
        private const uint kFirstEntry = 141908512;   // Aventures, reliques, collections, trois destinations, tombeaux
        private const uint kEntry = 141908519;        // dernier emplacement, que le jeu n'utilise pas
        private static readonly uint[] kTravel = new uint[] { 141916707, 141916708, 141916709, 141916710, 141916711, 141916712, 141916713, 141916960, 141916961, 141916962 };

        private static AdventureJournalDialog sBook;   // journal deja equipe
        private static readonly List<WindowBase> sHidden = new List<WindowBase>();

        public static void Forget() { sBook = null; sHidden.Clear(); }

        // Une boite de dialogue doit s'ouvrir dans sa propre tache, jamais dans un clic de l'interface.
        public static void Open()
        {
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try
                {
                    Sim sim = Sim.ActiveActor;
                    if (Store.sDisabled || !GameStates.IsLiveState || !EmotionEngine.CanFeel(sim) || AdventureJournalDialog.sDialog != null) return;
                    bool shown = false;
                    try { shown = OpenBook(); }
                    catch (Exception ex) { Main.Error(ex); }
                    if (!shown) SimpleMessageDialog.Show(EmotionText.Get("Title"), EmotionMenu.Journal(sim));
                }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }

        // Faux si ce jeu n'a pas le journal : une simple boite de dialogue le remplace.
        private static bool OpenBook()
        {
            if (!World.ResourceExists(ResourceKey.CreateUILayoutKey(AdventureJournalDialog.kLayoutName, 0))) return false;
            AdventureJournalDialog book = new AdventureJournalDialog();
            try
            {
                if (!Equip(book, true)) return false;
                AdventureJournalDialog.sDialog = book;
                book.StartModal();
                return true;
            }
            finally
            {
                book.Dispose();
                AdventureJournalDialog.sDialog = null;
                Forget();
            }
        }

        // Journal ouvert par le jeu lui-meme : y ajouter l'entree.
        public static void Watch()
        {
            AdventureJournalDialog book = AdventureJournalDialog.sDialog;
            if (book == null) { if (sBook != null) Forget(); return; }
            if ((object)book == (object)sBook) return;
            Equip(book, AdventureJournalDialog.sLastControlSelected == kEntry);
        }

        private static bool Equip(AdventureJournalDialog book, bool open)
        {
            sHidden.Clear();
            sBook = book; // meme en cas d'echec : ne pas recommencer a chaque image
            Dialog window = book.mModalDialogWindow;
            if (window == null || Store.sDisabled || !EmotionEngine.CanFeel(Sim.ActiveActor)) return false;
            if (book.mAboutWindow == null || book.mAboutTitle == null || book.mAboutDescription == null) return false;
            Button entry = window.GetChildByID(kEntry, true) as Button;
            if (entry == null) return false;
            for (uint id = kFirstEntry; id < kEntry; id++)
            {
                Button other = window.GetChildByID(id, true) as Button;
                if (other == null) continue;
                if (GameMenus.HasAdventures) { other.Click += new UIEventHandler<UIButtonClickEventArgs>(OnLeave); continue; }
                if (id == kFirstEntry && other.Parent == entry.Parent) entry.Position = other.Position;
                other.Visible = false;
            }
            entry.Caption = EmotionText.Get("Title");
            entry.Visible = true;
            entry.Click += new UIEventHandler<UIButtonClickEventArgs>(OnEntry);
            if (open || !GameMenus.HasAdventures) Show(book, entry);
            return true;
        }

        private static void OnEntry(WindowBase sender, UIButtonClickEventArgs args)
        {
            try { args.Handled = true; if (sBook != null) Show(sBook, null); }
            catch (Exception ex) { Main.Error(ex); }
        }

        private static void Show(AdventureJournalDialog book, Button entry)
        {
            if (entry != null)
            {
                for (uint id = kFirstEntry; id < kEntry; id++)
                {
                    Button other = book.mModalDialogWindow.GetChildByID(id, true) as Button;
                    if (other != null) other.Selected = false;
                }
                entry.Selected = true;
            }
            AdventureJournalDialog.sLastControlSelected = kEntry;
            WindowBase[] pages = new WindowBase[] { book.mAdventureWindow, book.mRelicsWindow, book.mRelicCollectionsWindow, book.mTombStatsWindow };
            foreach (WindowBase page in pages) if (page != null) page.Visible = false;
            if (sHidden.Count == 0)
            {
                foreach (uint id in kTravel)
                {
                    WindowBase w = book.mAboutWindow.GetChildByID(id, true);
                    if (w == null || !w.Visible) continue;
                    w.Visible = false;
                    sHidden.Add(w);
                }
            }
            string text = EmotionMenu.Journal(Sim.ActiveActor);
            TextEdit body = book.mAboutDescription;
            book.mAboutTitle.Caption = EmotionText.Get("Title");
            if (body.MaxTextLength < text.Length) body.MaxTextLength = (uint)text.Length;
            body.Caption = text;
            body.CursorIndex = 0; // revenir en haut du texte
            book.mAboutWindow.Visible = true;
        }

        // Une autre entree a ete choisie : rendre la page de destination telle qu'elle etait.
        private static void OnLeave(WindowBase sender, UIButtonClickEventArgs args)
        {
            try
            {
                foreach (WindowBase w in sHidden) w.Visible = true;
                sHidden.Clear();
            }
            catch (Exception ex) { Main.Error(ex); }
        }
    }
}
