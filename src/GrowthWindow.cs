using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // Le caractere d'un Sim en images : une jauge par valeur, et les traits deja gagnes. A voir seulement.
    // S'ouvre d'un clic sur un jeune Sim du foyer, ou sur la plaque (Menu.cs). Images : tools/make_growth_icons.py.
    public static class GrowthWindow
    {
        private const float kFrameWidth = 500f, kFrameHeight = 566f, kGauge = 92f, kIcon = 46f, kTrait = 30f;
        private const int kSteps = 20;          // images de jauge de chaque cote de zero
        // Milieu de chaque jauge, dans l'ordre de GrowthValue.
        private static readonly float[] sX = new float[] { 250f, 396f, 152f, 104f, 348f };
        private static readonly float[] sY = new float[] { 102f, 184f, 318f, 184f, 318f };

        private static Layout sLayout;
        private static Text sRoot;
        private static Sim sSim;
        private static Text[] sGauges, sLabels;
        private static readonly List<Text> sTraits = new List<Text>();
        private static string sShown = "";

        public static void Reset() { Forget(); }

        private static void Forget()
        {
            sLayout = null; sRoot = null; sSim = null; sGauges = null; sLabels = null; sShown = "";
            sTraits.Clear();
        }

        public static void Close()
        {
            Layout layout = sLayout;
            Text root = sRoot;
            Forget();
            TastePanel.Shut(layout, root);
        }

        // Appele a chaque image : suit les points, et se ferme si le joueur change de mode ou si le Sim n'est plus la.
        public static void Refresh()
        {
            if (sRoot == null) return;
            if (CASPuck.Instance != null || !GameStates.IsLiveState || Store.sDisabled || !Growth.Shown(sSim)) { Close(); return; }
            Show();
        }

        // A appeler depuis une tache, jamais depuis un clic de l'interface.
        public static void Open(Sim sim)
        {
            if (Store.sDisabled || !GameStates.IsLiveState || !Growth.Shown(sim)) return;
            try
            {
                TastePanel.Close();
                OptionsWindow.Close();
                Close();
                sRoot = TastePanel.Frame(UICategory.NewHUD, "emotionsts3_growth_panel", kFrameWidth, kFrameHeight, out sLayout);
                if (sRoot == null) throw new InvalidOperationException("Growth window: no window");
                sSim = sim;
                Build();
                Show();
                sRoot.MoveToFront();
            }
            catch (Exception ex)
            {
                // Sans la fenetre, les memes valeurs en texte.
                Close();
                Main.Error(ex);
                SimpleMessageDialog.Show(EmotionText.Get("GrowthTitle", sim.FirstName), Growth.Lines(Store.Get(sim.SimDescription.SimDescriptionId), sim.SimDescription.YoungAdultOrAbove, ""));
            }
        }

        private static void Build()
        {
            Centered(NewLabel(), EmotionText.Get("GrowthTitle", sSim.FirstName), kFrameWidth / 2f, 24f, kFrameWidth - 90f);
            Text heading = NewLabel();
            heading.TextColor = new Color(0xFFFFFFFF);
            Centered(heading, EmotionText.Get("GrowthTraits"), kFrameWidth / 2f, 410f, kFrameWidth - 60f);

            sGauges = new Text[GrowthRules.Count];
            sLabels = new Text[GrowthRules.Count];
            for (int i = 0; i < GrowthRules.Count; i++)
            {
                sGauges[i] = Picture(null, sX[i] - kGauge / 2f, sY[i] - kGauge / 2f, kGauge);
                sGauges[i].IgnoreMouse = false;
                sGauges[i].TooltipText = EmotionText.Get("Value" + i) + "\n" + EmotionText.Get("ValueTip" + i);
                Picture("emotionsts3_growth_value_" + i, sX[i] - kIcon / 2f, sY[i] - kIcon / 2f, kIcon); // laisse passer la souris
                sLabels[i] = NewLabel();
            }

            Text close = Picture("emotionsts3_close", kFrameWidth - 36f, 11f, 24f);
            close.IgnoreMouse = false;
            close.TooltipText = EmotionText.Get("PickClose");
            close.MouseUp += delegate(WindowBase sender, UIMouseEventArgs args) { args.Handled = true; Close(); };
        }

        // Ne redessine que si un point a bouge.
        private static void Show()
        {
            SimState s = Store.Get(sSim.SimDescription.SimDescriptionId);
            string now = "";
            for (int i = 0; i < GrowthRules.Count; i++) now += (int)Math.Round(s.Growth[i]) + ";";
            if (now == sShown) return;
            sShown = now;

            foreach (Text t in sTraits) t.Visible = false;
            int traits = 0;
            for (int i = 0; i < GrowthRules.Count; i++)
            {
                EmotionHud.SetBackground(sGauges[i], "emotionsts3_growth_gauge_" + GrowthRules.Step(s.Growth[i], kSteps));
                Centered(sLabels[i], EmotionText.Get("Value" + i) + "  " + Growth.Signed((int)Math.Round(s.Growth[i])), sX[i], sY[i] + 58f, 190f);
                int side = GrowthRules.Side(s.Growth[i]);
                if (side == 0) continue;
                Trait(i, side > 0, 32f + traits % 2 * 224f, 432f + traits / 2 * 36f);
                traits++;
            }
            if (traits > 0) return;
            Text none = NewLabel();
            sTraits.Add(none);
            Rect box = TasteBoard.Fit(none, EmotionText.Get("GrowthNoTrait"), kFrameWidth - 70f);
            none.Area = EmotionHud.Box(35f, 438f, box.Width + 1f, box.Height);
        }

        private static void Trait(int value, bool high, float x, float y)
        {
            string key = (high ? "High" : "Low") + value, tip = EmotionText.Get("MarkTip" + key);
            Text icon = Picture("emotionsts3_growth_" + (high ? "high_" : "low_") + value, x, y, kTrait), name = NewLabel();
            Rect box = TasteBoard.Fit(name, EmotionText.Get("Mark" + key), 180f);
            name.Area = EmotionHud.Box(x + kTrait + 7f, (float)Math.Round(y + (kTrait - box.Height) / 2f), box.Width + 1f, box.Height);
            foreach (Text t in new Text[] { icon, name })
            {
                t.IgnoreMouse = false;
                t.TooltipText = tip;
                sTraits.Add(t);
            }
        }

        private static Text NewLabel()
        {
            Text t = TasteBoard.Style(EmotionHud.CreateShown(sRoot), false);
            t.TextColor = new Color(0xFF0B236D);
            return t;
        }

        private static void Centered(Text t, string caption, float x, float middle, float width)
        {
            Rect box = TasteBoard.Fit(t, caption, width);
            t.Area = EmotionHud.Box((float)Math.Round(x - box.Width / 2f), (float)Math.Round(middle - box.Height / 2f), box.Width + 1f, box.Height);
        }

        private static Text Picture(string png, float x, float y, float size)
        {
            Text t = EmotionHud.CreateShown(sRoot);
            t.Caption = "";
            if (png != null) EmotionHud.SetBackground(t, png);
            t.Area = EmotionHud.Box(x, y, size, size);
            return t;
        }
    }

    // Clic sur un bambin, un enfant ou un ado du foyer, ou sur un adulte que son enfance a marque.
    public class GrowthAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, GrowthAction>
        {
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("GrowthSee"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                return !isAutonomous && !Store.sDisabled && a != null && target != null && target.Household != null && a.Household == target.Household && Growth.Shown(target);
            }
        }

        public override bool Run()
        {
            Sim target = Target;
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { GrowthWindow.Open(target); }
                catch (Exception ex) { Main.Error(ex); }
            }));
            return true;
        }
    }
}
