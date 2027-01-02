using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Clic sur son propre Sim > Tristesse..., seulement s'il y a quelque chose a faire de cette emotion.
    // Clic sur un autre Sim : les actions de l'humeur sont dans les categories du jeu (Amical, Drole, Romantique, Mechant).
    // Entre rivaux, les gestes de paix et la provocation y sont aussi (Feuds.cs).
    // Souvenirs... seulement si ces deux Sims ont un souvenir dont parler (MemoryTalks.cs).
    // Attirances... seulement entre adultes qui ont quelque chose a s'en dire (TasteTalks.cs).
    // L'etat du Sim s'ouvre d'un clic sur la plaque ; les reglages et la desinstallation sont dans la fenetre du mod, par le menu "..." (OptionsWindow.cs).
    public static class EmotionMenu
    {
        public static void AddTo(Sim sim)
        {
            if (sim == null || sim.SimDescription == null || !sim.SimDescription.IsHuman) return;
            sim.AddInteraction(MoveAction.Singleton, true);
            sim.AddInteraction(GroupAction.Singleton, true);
            sim.AddInteraction(MemoryTalkAction.Singleton, true);
            sim.AddInteraction(TasteTalkAction.Singleton, true);
            sim.AddInteraction(FamilyAction.Singleton, true);
            sim.AddInteraction(CrisisAction.Singleton, true);
            sim.AddInteraction(GrowthAction.Singleton, true);
            sim.AddInteraction(FeudAction.Singleton, true);
            sim.AddInteraction(SoloAction.Singleton, true);
            sim.AddInteraction(AloneAction.Singleton, true);
            sim.AddInteraction(TeenAction.Singleton, true);
            sim.AddInteraction(PrivateTimeAction.Singleton, true);
        }

        // Le nom du menu : celui de l'emotion du Sim.
        public static string Path(Sim sim, SimState state) { return EmotionText.Menu((Emotion)state.Emotion, sim.IsFemale) + "..."; }

        // Le nom exact d'une categorie sociale du jeu, dans sa langue : avec le meme texte, le jeu n'en fait qu'un sous-menu.
        // null si le jeu ne la connait pas.
        public static string Category(MoveMenu menu)
        {
            CommodityData data = CommodityData.Get(menu == MoveMenu.Mean ? CommodityTypes.Insulting : menu == MoveMenu.Romantic ? CommodityTypes.Amorous
                : menu == MoveMenu.Funny ? CommodityTypes.Funny : CommodityTypes.Friendly);
            string text = data == null ? null : data.GetChangeToneText();
            return string.IsNullOrEmpty(text) ? null : text;
        }

        // L'emotion du moment, pour la couleur de ses actions.
        public static Emotion FeelingOf(Sim sim)
        {
            SimState s = sim == null || sim.SimDescription == null ? null : Store.Find(sim.SimDescription.SimDescriptionId);
            return s == null || s.Level == 0 ? Emotion.Fine : (Emotion)s.Emotion;
        }

        // Une boite de dialogue doit s'ouvrir dans sa propre tache, jamais dans un clic de l'interface.
        // Son etat ; des l'adolescence, ses attirances et son orientation (a voir seulement) ; puis son caractere, et celui des jeunes du foyer s'il est adulte.
        public static void OpenPlate()
        {
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try
                {
                    Sim sim = Sim.ActiveActor;
                    if (Store.sDisabled || !GameStates.IsLiveState || !EmotionEngine.HasMood(sim)) return;
                    bool tastes = Main.kAttraction && sim.SimDescription.TeenOrAbove;
                    List<Sim> young = PlateSims(sim);
                    List<string> lines = new List<string>();
                    lines.Add(EmotionText.Get("PlateState", sim.FirstName));
                    if (tastes) lines.Add(EmotionText.Get("PlateTastes"));
                    foreach (Sim one in young) lines.Add(EmotionText.Get("GrowthTitle", one.FirstName));
                    if (lines.Count > 1)
                    {
                        int choice = PopupMenu.Show(lines.ToArray(), UIManager.GetCursorPosition());
                        if (choice == 1 && tastes) TasteWindow.Open(sim.SimDescription);
                        else if (choice > 0 && choice < lines.Count) GrowthWindow.Open(young[choice - (tastes ? 2 : 1)]);
                        if (choice != 0) return;
                    }
                    SimpleMessageDialog.Show(EmotionText.Get("Title"), Journal(sim));
                }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }

        // Ceux dont la plaque de ce Sim montre le caractere.
        public static List<Sim> PlateSims(Sim sim)
        {
            List<Sim> all = new List<Sim>();
            if (Growth.Shown(sim)) all.Add(sim);
            if (sim.SimDescription.YoungAdultOrAbove && sim.Household != null)
                foreach (Sim other in sim.Household.Sims) if (other != sim && Growth.Young(other)) all.Add(other);
            return all;
        }

        // Emotion du moment, rumeurs et frise de vie.
        public static string Journal(Sim sim)
        {
            EmotionEngine.Update(sim);
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            if (Little.Is(sim)) return Little.Journal(sim, s);
            string text = EmotionText.Get("Now", sim.FirstName, s.Asleep
                ? EmotionText.Get(sim.IsFemale ? "AsleepF" : "AsleepM")
                : EmotionText.Name(s.Level > 0 ? (Emotion)s.Emotion : Emotion.Fine, s.Level, sim.IsFemale));
            if (s.Level > 0 && s.Cause.Length > 0) text += "\n" + EmotionText.Get("MainCause", s.Cause);
            if (s.Secondary != 0) text += "\n" + EmotionText.Get("Mixed", EmotionText.Name((Emotion)s.Secondary, 1, sim.IsFemale));
            if (s.Pressure >= 1f) text += "\n" + EmotionText.Get("Pressure", ((int)s.Pressure).ToString());
            if (s.Wish != 0) text += "\n" + EmotionText.Get("WishNow", Wishes.Name(s.Wish));
            text += Grief.Journal(s);
            text += Intimacy.Journal(sim, s);
            text += Family.Journal(sim, s);
            text += Growth.Journal(sim, s);
            text += Feuds.Journal(sim, s);
            if (HomeMood.Applies(sim.LotCurrent)) text += "\n" + EmotionText.Get("HomeNow", HomeMood.Name(EmotionResolver.HomeLevel(Store.LotMood(sim.LotCurrent.LotId))));
            // Les souvenirs sont dans le livre du jeu ; ici seulement si ce livre est coupe.
            return text + "\n" + (MemoryBook.Active ? "" : "\n" + EmotionText.Get("Memories") + "\n" + Memories.Journal(s)
                    + (MemoryBook.GameAllows ? "" : EmotionText.Get("BookOff") + "\n"))
                + (s.Rumors.Count == 0 ? "" : "\n" + EmotionText.Get("Rumors") + "\n" + Rumors.Journal(s))
                + "\n" + EmotionText.Get("LifeOf", sim.FirstName) + "\n" + Timeline.Text(s);
        }

        // Coupe ou remet les souvenirs du mod dans le livre, sans toucher a ceux du jeu.
        public static void ToggleBook()
        {
            if (Store.sNoBook) { Store.sNoBook = false; return; }
            Store.sNoBook = true;
            if (TwoButtonDialog.Show(EmotionText.Get("AskBookErase"), EmotionText.Get("Erase"), EmotionText.Get("BookKeep"))) MemoryBook.EraseAll();
        }

        // Dans l'ordre du menu, du plus lent au plus rapide.
        public static readonly Pace[] Paces = new Pace[] { Pace.Slow, Pace.Normal, Pace.Fast, Pace.Immediate };

        public static string PaceName(Pace pace) { return EmotionText.Get("Pace" + pace); }

        // Rythme des changements d'emotion, garde dans la sauvegarde. Dans sa propre tache, comme OpenPlate.
        public static void ChoosePace()
        {
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try
                {
                    string[] lines = new string[Paces.Length];
                    for (int i = 0; i < lines.Length; i++) lines[i] = PaceName(Paces[i]);
                    int choice = PopupMenu.Show(lines, UIManager.GetCursorPosition());
                    if (choice < 0 || choice >= Paces.Length || Store.sDisabled) return;
                    Store.sPace = (int)Paces[choice];
                    Main.Notify(null, EmotionText.Get("PaceNow", lines[choice]) + "\n" + EmotionText.Get("PaceInfo" + Paces[choice]));
                }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }

        // Prepare la desinstallation, ou remet le mod en marche.
        public static void Toggle()
        {
            if (Store.sDisabled) { Store.sDisabled = false; return; }
            if (!TwoButtonDialog.Show(EmotionText.Get("AskErase"), EmotionText.Get("Erase"), EmotionText.Get("Cancel"))) return;
            Main.Uninstall();
            SimpleMessageDialog.Show(EmotionText.Get("Title"), EmotionText.Get("Erased"));
        }
    }
}
