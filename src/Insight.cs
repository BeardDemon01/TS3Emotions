using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Au survol d'un Sim : "Marc semble en colère". Plus on le connait, plus c'est vrai.
    public static class Insight
    {
        private static SimpleTextTooltip sTip;
        private static ulong sTarget;
        private static string sText = "";
        private static Vector2 sCursor;
        private static int sStill;

        // On connait les emotions de sa famille, et un tout-petit ne cache rien ; celles des autres se devinent.
        public static bool Transparent(Sim target) { return !Main.kHiddenEmotions || target.IsSelectable || target.SimDescription.ToddlerOrBelow; }

        public static string Sentence(Sim viewer, Sim target)
        {
            SimState s = Store.Get(target.SimDescription.SimDescriptionId);
            if (s.Asleep) return EmotionText.Get("Is", target.FirstName, Lower(EmotionText.Get(target.IsFemale ? "AsleepF" : "AsleepM")));
            Emotion actual = s.Level > 0 ? (Emotion)s.Emotion : Emotion.Fine;
            // Un enfant ou un ado ne percoit que la version tout public, sans la cause.
            bool plain = Emotions.IsAdult(actual) && !Intimacy.Adult(viewer);
            if (plain) actual = EmotionResolver.Public(actual) == Emotion.Flirty ? Emotion.Happy : EmotionResolver.Public(actual);
            Emotion guess = actual;
            bool sure = true;
            if (!Transparent(target))
            {
                Relationship rel = Relationship.Get(viewer, target, false);
                TraitManager mine = viewer.TraitManager, theirs = target.TraitManager;
                float accuracy = EmotionResolver.GuessAccuracy(rel != null, rel == null ? 0f : rel.LTR.Liking,
                    mine != null && mine.HasElement(TraitNames.Observant),
                    theirs != null && (theirs.HasElement(TraitNames.OverEmotional) || theirs.HasElement(TraitNames.Dramatic)),
                    theirs != null && (theirs.HasElement(TraitNames.Loner) || theirs.HasElement(TraitNames.Shy)), s.Pressure);
                guess = EmotionResolver.Guess(actual, accuracy, viewer.SimDescription.SimDescriptionId,
                    target.SimDescription.SimDescriptionId, (int)(EmotionEngine.Now() / 12f));
                // Seul un tres proche n'a plus de doute : il percoit aussi l'intensite et la cause.
                sure = accuracy >= 0.95f;
            }
            // Se tromper ne doit pas non plus preter ce sentiment a un enfant, ni le lui faire deviner.
            if (!target.SimDescription.TeenOrAbove || !viewer.SimDescription.TeenOrAbove) guess = EmotionResolver.Young(guess, true);
            string name = EmotionText.Name(guess, sure ? s.Level : 1, target.IsFemale);
            string text = EmotionText.Get(sure ? "Is" : "Seems", target.FirstName, Lower(name));
            if (sure && !plain && s.Level > 0 && s.Cause.Length > 0) text += "\n" + EmotionText.Get("MainCause", s.Cause);
            // Ce qu'il lui a deja confie.
            if (Main.kAttraction && Intimacy.Adult(viewer) && Intimacy.Adult(target) && Store.Get(viewer.SimDescription.SimDescriptionId).KnownTastes.Contains(target.SimDescription.SimDescriptionId))
                text += "\n" + EmotionText.Get("Tastes", Tastes.LikesText(target.SimDescription), Tastes.OffText(target.SimDescription));
            return text;
        }

        private static string Lower(string s) { return s.Length == 0 ? s : char.ToLower(s[0]) + s.Substring(1); }

        public static void Hide()
        {
            SimpleTextTooltip old = sTip;
            sTip = null;
            sTarget = 0;
            sText = "";
            if (old != null) old.Dispose();
        }

        // Appele regulierement par la tache d'interface.
        public static void Refresh()
        {
            Sim viewer = Sim.ActiveActor;
            if (!Main.kHoverHints || Store.sDisabled || !GameStates.IsLiveState || !EmotionEngine.CanFeel(viewer)) { Hide(); return; }

            // La souris doit etre sur la scene, pas sur un panneau.
            Vector2 cursor = UIManager.GetCursorPosition();
            SceneMgrWindow scene = UIManager.GetSceneWindow();
            if (scene == null || !(UIManager.GetWindowFromPoint(cursor) is SceneMgrWindow)) { Hide(); return; }
            ScenePickArgs pick = scene.GetPreviousMouseMovePickArgs();
            if (pick.mObjectType != ScenePickObjectType.Object || pick.mObjectId == 0) { Hide(); return; }

            // Souris immobile : le Sim a pu s'eloigner sans que le jeu le signale.
            sStill = cursor.x == sCursor.x && cursor.y == sCursor.y ? sStill + 1 : 0;
            sCursor = cursor;
            if (sStill > 40) { Hide(); return; }

            IScriptProxy proxy = Simulator.GetProxy(new ObjectGuid(pick.mObjectId));
            Sim target = proxy == null ? null : proxy.Target as Sim;
            if (target == null || target == viewer || !EmotionEngine.HasMood(target)) { Hide(); return; }

            if (sTarget != pick.mObjectId)
            {
                SimState s = Store.Get(target.SimDescription.SimDescriptionId);
                if (s.Asleep != target.IsSleeping || s.LastUpdate < 0f || EmotionEngine.Now() - s.LastUpdate > 0.2f) EmotionEngine.Update(target);
            }
            string text = Sentence(viewer, target);
            if (sTip == null || sTarget != pick.mObjectId || sText != text)
            {
                Hide();
                sTip = new SimpleTextTooltip(text);
                sTarget = pick.mObjectId;
                sText = text;
            }
            WindowBase win = sTip.TooltipWindow;
            if (win == null || win.Parent == null) return;
            win.IgnoreMouse = true;
            win.Position = win.Parent.ScreenToWindow(new Vector2(cursor.x + UiScale.Px(18f), cursor.y + UiScale.Px(22f)));
            win.Visible = true;
        }
    }
}
