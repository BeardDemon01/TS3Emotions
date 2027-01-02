using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Infobulle de la jauge d'humeur : l'emotion d'abord, puis le bien-etre et les besoins qui manquent.
    // On reprend la fenetre du jeu, sans remplacer sa disposition.
    public class EmotionMoodTooltip : MoodMeterTooltip
    {
        private Text mTitle, mHeader, mMoodLine;
        private bool mPlaced;

        public EmotionMoodTooltip(SimInfo info) : base(info)
        {
            // Le jeu remettrait "Tres heureux" a chaque changement d'humeur.
            IHudModel hud = Responder.Instance.HudModel;
            hud.SimMoodChanged -= new SimStateChangedCallback(OnSimMoodChanged);
            hud.SimChanged -= new SimChangedCallback(OnSimChanged);
            hud.SimMoodChanged += new SimStateChangedCallback(OnState);
            hud.SimMotivesChanged += new SimStateChangedCallback(OnState);
            hud.SimChanged += new SimChangedCallback(OnOther);
            try
            {
                mMoodLine = TooltipWindow.GetChildByID((uint)ControlID.MoodText, true) as Text;
                FindLabels(TooltipWindow, 0);
                Fill(info);
            }
            catch (Exception) { Dispose(); throw; } // l'infobulle d'origine prendra le relais
            mPlaced = true;
        }

        public override void Dispose()
        {
            IHudModel hud = Responder.Instance.HudModel;
            hud.SimMoodChanged -= new SimStateChangedCallback(OnState);
            hud.SimMotivesChanged -= new SimStateChangedCallback(OnState);
            hud.SimChanged -= new SimChangedCallback(OnOther);
            base.Dispose();
        }

        // Le titre et le sous-titre n'ont pas d'identifiant connu : ce sont les deux autres textes de la fenetre.
        private void FindLabels(WindowBase w, int depth)
        {
            if (w == null || depth > 8) return;
            for (uint i = 0; i < 40; i++)
            {
                WindowBase child = w.GetChildByIndex(i);
                if (child == null) return;
                Text t = child as Text;
                if (t != null && t != mMoodLine && t != mDescriptionText && t != mBonusDescriptionText && !string.IsNullOrEmpty(t.Caption))
                {
                    if (Y(t) < Y(mDescriptionText)) { if (mTitle == null) mTitle = t; }
                    else if (mHeader == null) mHeader = t;
                }
                FindLabels(child, depth + 1);
            }
        }

        private static float Y(WindowBase w) { return w.WindowToScreen(new Vector2(0f, 0f)).y; }

        private void OnState(SimInfo info)
        {
            try { if (info != null && Responder.Instance.HudModel.GetCurrentSimInfo() == info) Fill(info); }
            catch (Exception ex) { Main.Error(ex); }
        }

        private void OnOther(ObjectGuid id)
        {
            try { SimInfo info = Responder.Instance.HudModel.GetCurrentSimInfo(); if (info != null) Fill(info); }
            catch (Exception ex) { Main.Error(ex); }
        }

        private void Fill(SimInfo info)
        {
            IScriptProxy proxy = Simulator.GetProxy(info.mGuid);
            Sim sim = proxy == null ? null : proxy.Target as Sim;
            if (sim == null || mDescriptionText == null || mBonusDescriptionText == null) return;
            float before = TooltipWindow.Area.Height;

            if (EmotionEngine.HasMood(sim))
            {
                SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
                Emotion e = s.Level > 0 ? (Emotion)s.Emotion : Emotion.Fine;
                if (mMoodLine != null)
                {
                    mMoodLine.Caption = s.Asleep ? EmotionText.Get(sim.IsFemale ? "AsleepF" : "AsleepM") : EmotionText.Name(e, s.Level, sim.IsFemale);
                    mMoodLine.TextColor = EmotionStyle.Dark(e);
                }
                mDescriptionText.Caption = MoodTip.About(s, e, sim.IsFemale, Little.Is(sim));
            }
            else // animaux, et tout-petits si kLittleOnes est coupe : pas d'emotion, mais des besoins
            {
                UpdateMoodText(info);
                mDescriptionText.Caption = EmotionText.Get("TipPlain");
            }
            if (mTitle != null) mTitle.Caption = EmotionText.Get("TipTitle");
            string wellbeing = EmotionText.Get("TipWellbeing", MoodTip.Percent().ToString());
            string needs = MoodTip.Needs(info, sim);
            if (mHeader != null) mHeader.Caption = wellbeing; else needs = wellbeing + "\n" + needs;
            mBonusDescriptionText.Caption = needs;
            if (mAutoSizeController != null) mAutoSizeController.AutosizeFields();

            // Deja affichee : garder le bas de la fenetre en place.
            float grown = TooltipWindow.Area.Height - before;
            if (mPlaced && grown != 0f) TooltipWindow.Position = new Vector2(TooltipWindow.Position.x, TooltipWindow.Position.y - grown);
        }
    }

    public static class MoodTip
    {
        private static SimDisplay sHud;
        private static WindowBase.CreateTooltipCallback sOriginal;

        // Appele regulierement par la tache d'interface ; ne fait rien si c'est deja en place.
        public static void Install()
        {
            SimDisplay hud = SimDisplay.Instance;
            if (!Main.kMoodTooltip || hud == null || (object)hud == (object)sHud || hud.mMoodMeterSizeReferenceWin == null) return;
            sHud = hud;
            sOriginal = hud.mMoodMeterSizeReferenceWin.CreateTooltipCallbackFunction;
            hud.mMoodMeterSizeReferenceWin.CreateTooltipCallbackFunction = new WindowBase.CreateTooltipCallback(Create);
        }

        public static void Remove()
        {
            if (sHud != null && (object)sHud == (object)SimDisplay.Instance && sHud.mMoodMeterSizeReferenceWin != null)
                sHud.mMoodMeterSizeReferenceWin.CreateTooltipCallbackFunction = sOriginal;
            sHud = null;
            sOriginal = null;
        }

        private static Tooltip Create(Vector2 mouse, WindowBase over, ref Vector2 position)
        {
            try
            {
                SimInfo info = sHud == null || Store.sDisabled ? null : sHud.mHudModel.GetCurrentSimInfo();
                if (info != null && !info.mIsEP11Bot)
                {
                    EmotionMoodTooltip tip = new EmotionMoodTooltip(info);
                    // Meme ancrage que le jeu.
                    Window anchor = sHud.mMoodletTooltipAnchorWin;
                    position = anchor.Parent.WindowToScreen(new Vector2(anchor.Area.TopLeft.x, anchor.Area.BottomRight.y));
                    position.y -= tip.TooltipWindow.Area.Height;
                    return tip;
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            return sOriginal == null ? null : sOriginal(mouse, over, ref position);
        }

        public static string About(SimState s, Emotion e, bool female, bool little)
        {
            if (s.Asleep) return EmotionText.Get("TipAsleep");
            if (e == Emotion.Fine) return EmotionText.Get("TipFine");
            List<string> lines = new List<string>();
            if (s.Cause.Length > 0) lines.Add(EmotionText.Get("MainCause", s.Cause));
            if (s.Secondary != 0) lines.Add(EmotionText.Get("Mixed", EmotionText.Name((Emotion)s.Secondary, 1, female)));
            if (s.Pressure >= 20f) lines.Add(EmotionText.Get("Pressure", ((int)s.Pressure).ToString()));
            return lines.Count == 0 ? (little ? Little.Effect(e) : EmotionText.Effect(e)) : string.Join("\n", lines.ToArray());
        }

        // Hauteur visible de la jauge.
        public static int Percent()
        {
            SimDisplay hud = SimDisplay.Instance;
            if (hud == null || hud.mMoodMeterSizeControlWin == null || hud.mMoodMeterFullHeight <= 0f) return 0;
            float p = hud.mMoodMeterSizeControlWin.Area.Height / hud.mMoodMeterFullHeight * 100f;
            return (int)Math.Round(Math.Max(0f, Math.Min(100f, p)));
        }

        public static string Needs(SimInfo info, Sim sim)
        {
            IHudModel hud = Responder.Instance.HudModel;
            float[] min = hud.MotiveValueMins, max = hud.MotiveValueMaxs;
            float[] fill = new float[6];
            string[] special = new string[6];
            for (int i = 0; i < 6; i++)
            {
                MotiveInfo m = info.mMotives == null || i >= info.mMotives.Length ? null : info.mMotives[i];
                fill[i] = m == null || max[i] <= min[i] ? 1f : (m.mValue - min[i]) / (max[i] - min[i]);
                string key = info.OccultInfo == null ? null : info.OccultInfo.GetMotiveNameKey((MotiveID)i);
                // Vampires, sirenes, animaux... : besoin renomme par le jeu, on reprend son nom.
                if (!string.IsNullOrEmpty(key) && !key.EndsWith("Motive" + (MotiveID)i)) special[i] = Localization.LocalizeString(key, new object[0]);
            }
            return Sentence(sim.FirstName, sim.IsFemale, fill, special);
        }

        // Le plus urgent d'abord : "Randal a faim et a besoin de sociabiliser."
        public static string Sentence(string name, bool female, float[] fill, string[] special)
        {
            List<int> low = new List<int>();
            bool all = true;
            for (int i = 0; i < fill.Length; i++)
            {
                if (fill[i] < 0.7f) all = false;
                if (fill[i] >= 0.4f) continue;
                int at = 0;
                while (at < low.Count && fill[low[at]] <= fill[i]) at++;
                low.Insert(at, i);
            }
            if (low.Count == 0) return EmotionText.Get(all ? "NeedsAll" : "NeedsOk");
            string text = "";
            for (int n = 0; n < low.Count; n++)
            {
                int i = low[n];
                if (n > 0) text += n == low.Count - 1 ? EmotionText.Get("ListAnd") : ", ";
                text += string.IsNullOrEmpty(special[i]) ? EmotionText.Get("Need" + i + (fill[i] < 0.15f ? "b" : "a") + (female ? "F" : "M")) : EmotionText.Get("NeedOther", special[i]);
            }
            return EmotionText.Get("NeedsLow", name, text);
        }
    }
}
