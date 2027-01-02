using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Plaque a la couleur de l'emotion, dans l'encoche du panneau du Sim, sous le portrait.
    // Elle est ajoutee DANS le panneau du jeu (SimDisplay) : elle s'affiche, se cache et disparait avec lui.
    // Aucune disposition (LAYO) n'est remplacee, donc pas de conflit avec les mods d'interface.
    public class EmotionHud : Task
    {
        private const uint kPause = 5;  // ticks entre deux mises a jour de l'infobulle ; la plaque en saute deux sur trois

        private static ObjectGuid sTask = ObjectGuid.InvalidObjectGuid;
        private static SimDisplay sOwner;      // panneau auquel la plaque est accrochee
        private static Text sPlate, sLabel;
        private static string sShown = "";
        private static bool sTinted;
        private static bool sFailed;

        // Portrait, soleil et lune remontes pour laisser la place a la plaque.
        private static SimDisplay sLiftedHud;
        private static float sLift;
        private static readonly List<WindowBase> sMoved = new List<WindowBase>();
        private static readonly List<Vector2> sHome = new List<Vector2>();
        private static readonly List<WindowBase> sUnclipped = new List<WindowBase>();

        public static void Start()
        {
            Close();
            sFailed = false;
            if (Main.kShowBanner || Main.kTintMoodBar || Main.kHoverHints || Main.kMoodTooltip || EmotionColors.Wanted || Main.kActionCorners) sTask = Simulator.AddObject(new EmotionHud());
        }

        public static void Close()
        {
            if (sTask != ObjectGuid.InvalidObjectGuid) Simulator.DestroyObject(sTask);
            sTask = ObjectGuid.InvalidObjectGuid;
            Insight.Hide();
            MoodTip.Remove();
            EmotionColors.Close(false);
            ActionCorners.Close();
            Hide();
            Restore();
            Forget();
            sTinted = false;
        }

        public override void Simulate()
        {
            int turn = 0;
            while (!sFailed)
            {
                try
                {
                    if (turn++ % 3 == 0 && (Main.kShowBanner || Main.kTintMoodBar)) Refresh();
                    EmotionColors.Refresh(); // apres la plaque, qui deplace le portrait
                    ActionCorners.Install();
                    MoodTip.Install();
                    Insight.Refresh();
                }
                catch (Exception ex)
                {
                    // Une interface defaillante ne doit pas gener la partie : on l'arrete pour la session.
                    sFailed = true;
                    try { Insight.Hide(); Hide(); Restore(); } catch (Exception) { }
                    try { EmotionColors.Close(true); } catch (Exception) { }
                    Main.Error(ex);
                }
                Simulator.Sleep(kPause);
            }
        }

        private static void Hide()
        {
            // On cache seulement : le panneau du jeu detruira nos fenetres avec les siennes.
            if (sOwner != null && (object)sOwner == (object)SimDisplay.Instance)
            {
                if (sPlate != null) sPlate.Visible = false;
                if (sLabel != null) sLabel.Visible = false;
            }
        }

        private static void Forget()
        {
            sOwner = null;
            sPlate = null;
            sLabel = null;
            sShown = "";
        }

        public static Text Create(WindowBase parent)
        {
            Layout layout = UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey(SimpleTextTooltip.kLayoutName, 0), parent);
            Text text = layout == null ? null : layout.GetWindowByExportID(SimpleTextTooltip.kTooltipWinExportID) as Text;
            if (text == null) return null;
            text.IgnoreMouse = true; // les clics continuent d'atteindre le portrait
            text.ShadeColor = new Color(0xFFFFFFFF);
            return text;
        }

        // Pour un morceau de nos fenetres : la disposition de l'infobulle du jeu peut arriver cachee, le montrer.
        public static Text CreateShown(WindowBase parent)
        {
            Text text = Create(parent);
            if (text != null) text.Visible = true;
            return text;
        }

        private static void OnPlateClick(WindowBase sender, UIMouseEventArgs args)
        {
            try
            {
                if (args.MouseKey != MouseKeys.kMouseLeft) return;
                args.Handled = true;
                EmotionMenu.OpenPlate();
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        public static bool SetBackground(Text window, string png)
        {
            UIImage image = UIManager.LoadUIImage(ResourceKey.CreatePNGKey(png, 0));
            DrawableBase drawable = window.Drawable;
            StdDrawable std = drawable as StdDrawable;
            ImageDrawable simple = drawable as ImageDrawable;
            if (image == null) return false;
            if (std != null)
            {
                std[DrawableBase.ControlStates.kNormal] = image;
                std[DrawableBase.ControlStates.kDisabled] = image;
                std[DrawableBase.ControlStates.kHighlighted] = image;
                std[DrawableBase.ControlStates.kActive] = image;
            }
            else if (simple != null) simple.Image = image;
            else return false;
            UiScale.Stretch(window);
            window.Invalidate();
            return true;
        }

        public static Rect Box(float x, float y, float width, float height)
        {
            return new Rect(new Vector2(x, y), new Vector2(x + width, y + height));
        }

        private static void Lift(SimDisplay hud, float pixels)
        {
            if ((object)sLiftedHud == (object)hud && sLift == pixels) return;
            Restore();
            WindowBase[] all = new WindowBase[] { hud.mBustWin, hud.mSeasonIndicatorHolder, hud.mLunarCycleIcon, hud.mLunarCycleChangeWindow };
            foreach (WindowBase w in all)
            {
                if (w == null || IsInside(w, all)) continue;
                Unclip(w, hud);
                Vector2 home = w.Position; // les autres elements du panneau ne bougent pas
                sMoved.Add(w);
                sHome.Add(home);
                w.Position = new Vector2(home.x, home.y - pixels);
                w.Invalidate();
            }
            hud.Invalidate();
            sLiftedHud = hud;
            sLift = pixels;
        }

        // Par defaut un panneau rogne ce qui depasse de son cadre : on l'autorise a deborder vers le haut.
        private static void Unclip(WindowBase w, SimDisplay hud)
        {
            WindowBase parent = w.Parent;
            for (int i = 0; i < 20 && parent != null; i++)
            {
                if (parent.Clip)
                {
                    parent.Clip = false;
                    parent.Invalidate();
                    sUnclipped.Add(parent);
                }
                if (parent == hud) return;
                parent = parent.Parent;
            }
        }

        // Un element contenu dans un autre suit deja son parent : ne pas le deplacer deux fois.
        private static bool IsInside(WindowBase w, WindowBase[] all)
        {
            WindowBase parent = w.Parent;
            for (int i = 0; i < 20 && parent != null; i++)
            {
                foreach (WindowBase other in all) if (other != null && other == parent) return true;
                parent = parent.Parent;
            }
            return false;
        }

        public static bool Lifted { get { return sLiftedHud != null; } }

        private static void Restore()
        {
            // Si le jeu a recree son interface, les anciennes fenetres n'existent plus : ne pas y toucher.
            if (sLiftedHud != null && (object)sLiftedHud == (object)SimDisplay.Instance)
            {
                for (int i = 0; i < sMoved.Count; i++) sMoved[i].Position = sHome[i];
                foreach (WindowBase w in sUnclipped) w.Clip = true;
            }
            sMoved.Clear();
            sHome.Clear();
            sUnclipped.Clear();
            sLiftedHud = null;
            sLift = 0f;
        }

        private static bool IsShown(WindowBase w)
        {
            for (int i = 0; i < 20 && w != null; i++)
            {
                if (!w.Visible) return false;
                w = w.Parent;
            }
            return true;
        }

        private static void Refresh()
        {
            SimDisplay hud = SimDisplay.Instance;
            Sim sim = Sim.ActiveActor;
            // Endormissement et reveil : reagir tout de suite, sans attendre le prochain calcul.
            if (!Store.sDisabled && EmotionEngine.HasMood(sim)
                && Store.Get(sim.SimDescription.SimDescriptionId).Asleep != sim.IsSleeping) EmotionEngine.Update(sim);
            SimState state = null;
            if (!Store.sDisabled && sim != null && sim.SimDescription != null) state = Store.Find(sim.SimDescription.SimDescriptionId);
            bool feeling = state != null && state.Level > 0;

            if (hud == null) { Restore(); Forget(); sTinted = false; return; }
            if (Main.kTintMoodBar) TintMoodBar(hud, feeling ? (Emotion)state.Emotion : Emotion.Fine);

            WindowBase bust = hud.mBustWin;
            // La plaque reste affichee meme "Serein" : le portrait ne saute pas a chaque changement.
            if (!Main.kShowBanner || Store.sDisabled || bust == null || !EmotionEngine.HasMood(sim)) { Hide(); Restore(); return; }

            if (sOwner == null || (object)sOwner != (object)hud)
            {
                Forget();
                sOwner = hud;
                sPlate = Create(hud);
                sLabel = Create(hud);
                if (sLabel != null) SetBackground(sLabel, "emotionsts3_empty");
                if (sPlate != null)
                {
                    sPlate.IgnoreMouse = false; // le texte, pose dessus, laisse passer la souris
                    sPlate.TooltipText = EmotionText.Get("PlateTip");
                    sPlate.MouseUp += new UIEventHandler<UIMouseEventArgs>(OnPlateClick);
                }
            }
            if (sPlate == null || sLabel == null) return;

            // Le niveau est indique par les points : le mot court tient toujours dans l'encoche.
            Emotion e = feeling ? (Emotion)state.Emotion : Emotion.Fine;
            int level = feeling ? state.Level : 1;
            string name = state != null && state.Asleep ? EmotionText.Get(sim.IsFemale ? "AsleepF" : "AsleepM") : EmotionText.Name(e, 1, sim.IsFemale);
            string key = name + level;
            float width = UiScale.Px(Main.kPlateWidth), height = UiScale.Px(Main.kPlateHeight);
            if (sShown != key)
            {
                sShown = key;
                sPlate.Caption = "";
                if (!SetBackground(sPlate, EmotionStyle.Plate(e, level)) && !SetBackground(sPlate, EmotionStyle.Plate(Emotions.Base(e), level))) sPlate.ShadeColor = EmotionStyle.Pastel(e);
                sLabel.TextColor = new Color(0xFF1C2C55);
                sLabel.Caption = name;
                sLabel.Area = Box(0f, 0f, UiScale.Px(180f), 10f);
                UiScale.FitWidth(sLabel);
                sLabel.AutoSize(true);
            }

            if (Main.kLiftPortrait) Lift(hud, height - UiScale.Px(2f)); else Restore();
            Vector2 corner = hud.ScreenToWindow(bust.WindowToScreen(new Vector2(0f, 0f)));
            Rect portrait = bust.Area, box = sLabel.Area;
            float x = (float)Math.Round(corner.x + (portrait.Width - width) / 2f + UiScale.Px(Main.kBannerOffsetX));
            // Emplacement d'origine du bas du portrait.
            float y = (float)Math.Round(corner.y + sLift + portrait.Height - height + UiScale.Px(Main.kBannerOffsetY));
            sPlate.Area = Box(x, y, width, height);
            float lx = (float)Math.Round(x + (width - box.Width) / 2f);
            float ly = (float)Math.Round(y + (height - box.Height) / 2f - (feeling ? UiScale.Px(3f) : 0f)); // place pour les points
            sLabel.Area = Box(lx, ly, box.Width, box.Height);
            sPlate.Visible = true;
            sLabel.Visible = true;
            sPlate.MoveToFront();
            sLabel.MoveToFront();
        }

        // La hauteur de la jauge garde son sens ; seule sa couleur suit l'emotion.
        private static void TintMoodBar(SimDisplay hud, Emotion e)
        {
            Window fill = hud.mMoodMeterForegroundFillWin;
            if (fill == null) return;
            if (e != Emotion.Fine)
            {
                fill.ShadeColor = EmotionStyle.ColorOf(e);
                sTinted = true;
            }
            else if (sTinted)
            {
                SimInfo info = hud.mHudModel == null ? null : hud.mHudModel.GetCurrentSimInfo();
                if (info != null) fill.ShadeColor = info.mMoodFillColor;
                sTinted = false;
            }
        }
    }
}
