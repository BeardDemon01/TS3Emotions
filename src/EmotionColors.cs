using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // La couleur de l'emotion ailleurs que sur la plaque : halo derriere le portrait, plumbob, fond des portraits du foyer.
    // Sans emotion, pendant le sommeil ou mod coupe, le jeu retrouve ses propres couleurs.
    public static class EmotionColors
    {
        private const float kHaloSize = 160f;   // taille de l'image (tools/make_halo.py)
        private const float kHeadHeight = 56f;  // centre de la tete, au-dessus du bas du portrait

        private static bool sFailed;

        private static SimDisplay sHaloOwner;
        private static Text sHalo;
        private static string sHaloImage = "";
        private static bool sUnclipped;

        private static float[] sGameColors;     // couleurs du plumbob prevues par le jeu, tant qu'elles sont remplacees
        private static uint sPlumbBobColor;
        private static Sim sPlumbBobSim;

        private const uint kScanEvery = 30; // une relecture complete toutes les 30 images suffit : une emotion ne change qu'une fois par tour

        private static IHudModel sModel;
        private static Skewer sSkewer;
        private static readonly bool[] sTinted = new bool[Skewer.kMaxSims];
        private static uint sPass;
        private static readonly ObjectGuid[] sGuids = new ObjectGuid[Skewer.kMaxSims];
        private static readonly Emotion[] sEmotions = new Emotion[Skewer.kMaxSims];

        public static bool Wanted { get { return Main.kHalo || Main.kTintPlumbBob || Main.kTintHousehold; } }

        // Emotion ressentie en ce moment, sinon Fine.
        private static Emotion Current(Sim sim, out int level)
        {
            level = 0;
            if (Store.sDisabled || !EmotionEngine.HasMood(sim)) return Emotion.Fine;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            if (state == null || state.Level <= 0) return Emotion.Fine;
            level = state.Level;
            return (Emotion)state.Emotion;
        }

        public static void Refresh()
        {
            if (sFailed) return;
            sPass++;
            try
            {
                int level;
                Sim sim = Sim.ActiveActor;
                Emotion e = Current(sim, out level);
                if (Main.kHalo) ShowHalo(e, level);
                if (Main.kTintPlumbBob) TintPlumbBob(sim, e);
                if (Main.kTintHousehold) TintHousehold();
            }
            catch (Exception ex)
            {
                // Les couleurs s'arretent pour la session ; la plaque et le reste de l'interface continuent.
                try { Close(true); } catch (Exception) { }
                sFailed = true;
                Main.Error(ex);
            }
        }

        // Fin de partie ou panne. "live" : le monde est encore la, on remet donc aussi les couleurs a l'ecran.
        public static void Close(bool live)
        {
            if (sModel != null) sModel.SimMoodValueChanged -= new SimStateChangedCallback(OnMoodValueChanged);
            sModel = null;
            sFailed = false;
            RestorePlumbBobColors();
            if (live)
            {
                HideHalo();
                if (sPlumbBobSim != null) PaintPlumbBob(sPlumbBobSim);
                Skewer skewer = Skewer.Instance;
                if (skewer != null && (object)skewer == (object)sSkewer)
                    for (int i = 0; i < sTinted.Length; i++) TintItem(i, skewer.mHouseholdItems[i], false);
            }
            ForgetHalo();
            sPlumbBobSim = null;
            sSkewer = null;
            ClearHousehold();
        }

        // ---- Halo ----

        private static void ForgetHalo()
        {
            sHaloOwner = null;
            sHalo = null;
            sHaloImage = "";
            sUnclipped = false;
        }

        private static void HideHalo()
        {
            if (sHalo == null || (object)sHaloOwner != (object)SimDisplay.Instance) return;
            if (sHalo.Visible) sHalo.Visible = false;
            if (sUnclipped && !EmotionHud.Lifted) sHaloOwner.Clip = true;
            sUnclipped = false;
        }

        private static void ShowHalo(Emotion e, int level)
        {
            SimDisplay hud = SimDisplay.Instance;
            if (hud == null) { ForgetHalo(); return; }
            WindowBase bust = hud.mBustWin;
            if (e == Emotion.Fine || bust == null || !bust.Visible) { HideHalo(); return; }
            if ((object)sHaloOwner != (object)hud)
            {
                ForgetHalo();
                sHaloOwner = hud;
                sHalo = EmotionHud.Create(hud);
                if (sHalo != null)
                {
                    sHalo.Caption = "";
                    sHalo.MoveToBack(); // derriere le portrait et les elements du panneau
                }
            }
            if (sHalo == null) return;

            string image = "emotionsts3_halo_" + Math.Min(level, 3);
            if (sHaloImage != image)
            {
                if (!EmotionHud.SetBackground(sHalo, image)) { HideHalo(); return; }
                sHaloImage = image;
            }
            Color color = EmotionStyle.ColorOf(e);
            if (sHalo.ShadeColor.ARGB != color.ARGB)
            {
                sHalo.ShadeColor = color;
                sHalo.Invalidate();
            }
            if (hud.Clip) // le halo depasse du panneau, comme le portrait
            {
                hud.Clip = false;
                sUnclipped = true;
            }
            Vector2 corner = hud.ScreenToWindow(bust.WindowToScreen(new Vector2(0f, 0f)));
            Rect portrait = bust.Area;
            float size = UiScale.Px(kHaloSize);
            float x = (float)Math.Round(corner.x + (portrait.Width - size) / 2f + UiScale.Px(Main.kHaloOffsetX));
            float y = (float)Math.Round(corner.y + portrait.Height - UiScale.Px(kHeadHeight) - size / 2f + UiScale.Px(Main.kHaloOffsetY));
            Rect old = sHalo.Area;
            if (old.TopLeft.x != x || old.TopLeft.y != y || old.Width != size) sHalo.Area = EmotionHud.Box(x, y, size, size);
            if (!sHalo.Visible) sHalo.Visible = true;
        }

        // ---- Plumbob ----

        // Le jeu repeint le plumbob a chaque changement d'humeur, en lisant ce tableau : on y met la couleur de l'emotion,
        // plutot que de repeindre apres lui, ce qui ferait clignoter le plumbob.
        private static void TintPlumbBob(Sim sim, Emotion e)
        {
            if (sim == null || sim.MoodManager == null || PlumbBob.SelectedActor != sim) return;
            uint color = e == Emotion.Fine ? 0 : EmotionStyle.ColorOf(e).ARGB;
            if (color == sPlumbBobColor && (color == 0 || sim == sPlumbBobSim)) return;
            if (color == 0) RestorePlumbBobColors();
            else
            {
                float[] live = MoodManager.kPlumbbobColorRanges;
                if (sGameColors == null) sGameColors = (float[])live.Clone();
                Vector3 c = EmotionStyle.Vivid(e);
                for (int i = 0; i + 2 < live.Length; i += 3) { live[i] = c.x; live[i + 1] = c.y; live[i + 2] = c.z; }
                sPlumbBobColor = color;
            }
            sPlumbBobSim = sim;
            PaintPlumbBob(sim);
        }

        private static void RestorePlumbBobColors()
        {
            if (sGameColors != null && sGameColors.Length == MoodManager.kPlumbbobColorRanges.Length) sGameColors.CopyTo(MoodManager.kPlumbbobColorRanges, 0);
            sGameColors = null;
            sPlumbBobColor = 0;
        }

        private static void PaintPlumbBob(Sim sim)
        {
            if (PlumbBob.Singleton == null || PlumbBob.Vfx == null || sim.HasBeenDestroyed || sim.BuffManager == null || sim.MoodManager == null) return;
            if (PlumbBob.SelectedActor == sim) sim.MoodManager.UpdatePlumbbobColor(); // garde la couleur du jeu pour un Sim ensorcele
        }

        // ---- Portraits du foyer ----

        private static void TintHousehold()
        {
            Skewer skewer = Skewer.Instance;
            if ((object)skewer != (object)sSkewer)
            {
                // Nouvelle interface : se rebrancher apres elle, pour passer derriere ses propres couleurs.
                ClearHousehold();
                if (sModel != null) sModel.SimMoodValueChanged -= new SimStateChangedCallback(OnMoodValueChanged);
                sSkewer = skewer;
                sModel = skewer == null ? null : skewer.mHudModel;
                if (sModel != null) sModel.SimMoodValueChanged += new SimStateChangedCallback(OnMoodValueChanged);
            }
            if (skewer == null) return;
            for (int i = 0; i < sTinted.Length; i++) TintItem(i, skewer.mHouseholdItems[i], true);
        }

        // Le jeu vient de remettre sa couleur d'humeur : remettre la notre tout de suite.
        private static void OnMoodValueChanged(SimInfo info)
        {
            try
            {
                Skewer skewer = Skewer.Instance;
                if (info == null || skewer == null || (object)skewer != (object)sSkewer) return;
                for (int i = 0; i < sTinted.Length; i++)
                    if (skewer.mHouseholdItems[i].mSimInfo == info) TintItem(i, skewer.mHouseholdItems[i], true);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        private static void ClearHousehold()
        {
            Array.Clear(sTinted, 0, sTinted.Length);
            for (int i = 0; i < sGuids.Length; i++) sGuids[i] = ObjectGuid.InvalidObjectGuid;
            Array.Clear(sEmotions, 0, sEmotions.Length);
        }

        // Les Sims absents (internat, voyage) gardent le gris du jeu, les animaux leur vert.
        // L'emotion d'un portrait ne change qu'une fois par tour de jeu : la relire a chaque image est du travail perdu.
        private static void TintItem(int i, Skewer.SkewerItem item, bool feel)
        {
            if (item.mMood == null || item.mSimInfo == null) { sTinted[i] = false; sGuids[i] = ObjectGuid.InvalidObjectGuid; return; }
            Emotion e;
            if (feel)
            {
                ObjectGuid guid = item.mSimInfo.mGuid;
                if (guid != sGuids[i] || sPass % kScanEvery == 0) // nouveau Sim au portrait, ou releve periodique
                {
                    int level;
                    Sim sim = guid != ObjectGuid.InvalidObjectGuid ? GameObject.GetObject<Sim>(guid) : null;
                    e = Little.Crying(sim) ? Emotion.Fine : Current(sim, out level); // un bebe qui pleure garde la couleur d'alerte du jeu
                    sGuids[i] = guid;
                    sEmotions[i] = e;
                }
                else e = sEmotions[i];
            }
            else e = Emotion.Fine;
            if (e == Emotion.Fine && !sTinted[i]) return;
            Color color = e == Emotion.Fine ? item.mSimInfo.mMoodSingleColor : EmotionStyle.ColorOf(e);
            sTinted[i] = e != Emotion.Fine;
            if (item.mMood.ShadeColor.ARGB == color.ARGB) return;
            item.mMood.ShadeColor = color;
            item.mMood.Invalidate();
        }
    }
}
