using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // Le deuil en etapes : deni, colere, tristesse, puis paix. Le moodlet du jeu annonce la perte ; ensuite le deuil suit son propre
    // rythme, meme quand le moodlet est parti. Les durees et les forces sont dans GriefCore.cs.
    public static class Grief
    {
        private const int kMax = 6;          // deuils suivis a la fois
        private const float kHelpEvery = 6f; // heures entre deux gestes qui aident

        // { deni, colere, tristesse, paix } : au-dessus de 1, l'etape dure plus longtemps.
        private struct Temper
        {
            public readonly TraitNames Trait;
            public readonly float[] Factors;
            public Temper(TraitNames trait, params float[] factors) { Trait = trait; Factors = factors; }
        }

        private static readonly Temper[] sTempers = new Temper[]
        {
            new Temper(TraitNames.HotHeaded, 0.5f, 2f, 1f, 1f),
            new Temper(TraitNames.MeanSpirited, 1f, 1.5f, 0.7f, 1f),
            new Temper(TraitNames.Evil, 1f, 1.5f, 0.4f, 0.5f),
            new Temper(TraitNames.Grumpy, 1f, 1.5f, 1.2f, 0.6f),
            new Temper(TraitNames.Good, 1f, 0.5f, 1f, 1.2f),
            new Temper(TraitNames.Carefree, 0.7f, 0.5f, 0.6f, 1f),
            new Temper(TraitNames.OverEmotional, 0.5f, 1.3f, 1.4f, 1f),
            new Temper(TraitNames.Neurotic, 1.3f, 1.2f, 1.4f, 1f),
            new Temper(TraitNames.Loner, 1.5f, 1f, 1.2f, 1f),
            new Temper(TraitNames.Coward, 1.6f, 1f, 1f, 1f),
            new Temper(TraitNames.Brave, 0.6f, 1f, 0.8f, 1f),
            new Temper(TraitNames.GoodSenseOfHumor, 1.3f, 0.7f, 0.8f, 1.2f),
            new Temper(TraitNames.FamilyOriented, 1f, 1f, 1.3f, 1.3f)
        };

        public static float Hours(Sim sim, GriefStage stage, int bond)
        {
            if (stage <= GriefStage.None || stage >= GriefStage.Done) return 0f;
            SimDescription d = sim.SimDescription;
            float traits = 1f;
            if (sim.TraitManager != null) foreach (Temper t in sTempers) if (sim.TraitManager.HasElement(t.Trait)) traits *= t.Factors[(int)stage - 1];
            return GriefRules.Hours(stage, bond, EmotionResolver.AgeLinger(d.Child, d.Teen, d.Elder), traits, Main.kGriefLength);
        }

        // Le disparu dont parle ce moodlet ; null si ce n'est pas un deuil. Un coeur brise vient aussi d'une rupture.
        private static IMiniSimDescription Missed(BuffInstance buff)
        {
            BuffMourning.BuffInstanceMourning mourning = buff as BuffMourning.BuffInstanceMourning;
            if (mourning != null) return mourning.MissedSim;
            BuffHeartBroken.BuffInstanceHeartBroken broken = buff as BuffHeartBroken.BuffInstanceHeartBroken;
            return broken != null && broken.BuffOrigin == Origin.FromWitnessingDeath ? broken.MissedSim : null;
        }

        private static bool Consoled(BuffInstance buff)
        {
            BuffMourning.BuffInstanceMourning mourning = buff as BuffMourning.BuffInstanceMourning;
            if (mourning != null) return mourning.HasBeenConsoled;
            BuffHeartBroken.BuffInstanceHeartBroken broken = buff as BuffHeartBroken.BuffInstanceHeartBroken;
            return broken != null && broken.HasBeenConsoled;
        }

        private static GriefEntry Find(SimState s, ulong id) { return s.Griefs.Find(delegate(GriefEntry g) { return g.OtherId == id; }); }

        // Ce moodlet est remplace par l'etape en cours. Un deuil termine le fait taire jusqu'a ce que le jeu le retire.
        public static bool Covers(SimState s, BuffInstance buff)
        {
            if (!Main.kGriefStages || s.Griefs.Count == 0) return false;
            IMiniSimDescription missed = Missed(buff);
            return missed != null && Find(s, missed.SimDescriptionId) != null;
        }

        // Avant chaque calcul. Le jeu ne remplit le nom du defunt qu'apres l'evenement : on lit donc les moodlets installes.
        public static void Follow(Sim sim, SimState s, float now)
        {
            BuffInstance mourning = sim.BuffManager.GetElement(BuffNames.Mourning), broken = sim.BuffManager.GetElement(BuffNames.HeartBroken);
            IMiniSimDescription first = Missed(mourning), second = Missed(broken);
            if (Main.kGriefStages)
            {
                if (first != null) Lost(sim, s, first, mourning, now);
                if (second != null) Lost(sim, s, second, broken, now);
                s.GriefKnown = true;
            }
            // Apres : un souvenir deja la veut dire que le deuil date d'une version precedente.
            if (first != null) Memories.Add(sim, MemoryKind.Death, first.SimDescriptionId, first.FirstName);
            if (second != null) Memories.Add(sim, MemoryKind.Death, second.SimDescriptionId, second.FirstName);
            if (Main.kGriefStages && s.Griefs.Count > 0) Advance(sim, s, now, first == null ? 0 : first.SimDescriptionId, second == null ? 0 : second.SimDescriptionId);
        }

        private static void Lost(Sim sim, SimState s, IMiniSimDescription missed, BuffInstance buff, float now)
        {
            GriefEntry g = Find(s, missed.SimDescriptionId);
            if (g == null)
            {
                g = new GriefEntry();
                g.OtherId = missed.SimDescriptionId;
                g.OtherName = missed.FirstName;
                g.Bond = BondWith(sim, missed.SimDescriptionId, buff is BuffHeartBroken.BuffInstanceHeartBroken);
                g.Stage = (int)GriefStage.Denial;
                g.Since = now;
                g.Until = now + Hours(sim, GriefStage.Denial, g.Bond);
                g.Consoled = Consoled(buff);
                if (!s.GriefKnown) Resume(sim, s, g, buff, now);
                s.Griefs.Add(g);
                if (sim.IsSelectable && g.Stage == (int)GriefStage.Denial) Tell(sim, g);
            }
            else if (!g.Consoled && Consoled(buff))
            {
                g.Consoled = true;
                Shorten(g, now, 12f);
            }
        }

        // Une sauvegarde d'avant les etapes : ce Sim pleure deja, il ne retourne pas au deni. Il garde au moins une demi-journee de tristesse.
        private static void Resume(Sim sim, SimState s, GriefEntry g, BuffInstance buff, float now)
        {
            MemoryEntry m = s.Memories.Find(delegate(MemoryEntry x) { return x.Kind == (int)MemoryKind.Death && x.OtherId == g.OtherId; });
            if (m == null && (Emotions.Base((Emotion)s.Emotion) != Emotion.Sad || string.IsNullOrEmpty(s.Cause) || s.Cause != EmotionText.Moodlet(sim, buff))) return;
            float left = m == null ? 0f : m.Hour - now;
            for (GriefStage stage = GriefStage.Denial; stage <= GriefStage.Sorrow; stage++) left += Hours(sim, stage, g.Bond);
            g.Stage = (int)GriefStage.Sorrow;
            g.Until = now + Math.Max(12f, Math.Min(left, Hours(sim, GriefStage.Sorrow, g.Bond)));
        }

        private static int BondWith(Sim sim, ulong id, bool partner)
        {
            if (partner) return GriefRules.Partner;
            SimDescription me = sim.SimDescription, d = SimDescription.Find(id);
            if (d == null) return GriefRules.Distant;
            Genealogy mine = me.Genealogy, theirs = d.Genealogy;
            if (mine != null && theirs != null && mine.IsBloodRelated(theirs)) return GriefRules.Close;
            Relationship rel = Relationship.Get(me, d, false);
            return rel != null && rel.LTR.Liking >= 60f ? GriefRules.Close : GriefRules.Distant;
        }

        // first, second : les disparus dont le moodlet est encore la, ou 0.
        private static void Advance(Sim sim, SimState s, float now, ulong first, ulong second)
        {
            // Le plus ancien s'efface, mais jamais celui dont le moodlet est la : il recommencerait au deni.
            while (s.Griefs.Count > kMax) s.Griefs.RemoveAt(s.Griefs.FindIndex(delegate(GriefEntry x) { return x.OtherId != first && x.OtherId != second; }));
            bool told = false; // plusieurs pertes le meme jour : une seule notification a la fois
            for (int i = s.Griefs.Count - 1; i >= 0; i--)
            {
                GriefEntry g = s.Griefs[i];
                bool here = g.OtherId == first || g.OtherId == second;
                if (!here && (g.Stage >= (int)GriefStage.Done || g.Stage <= 0)) { s.Griefs.RemoveAt(i); continue; }
                if (!here && Returned(g.OtherId))
                {
                    s.Griefs.RemoveAt(i);
                    string back = EmotionText.Get("GriefBack", sim.FirstName, g.OtherName);
                    Feelings.Add(s, Emotion.Relieved, 4f, 12f, EmotionText.Get("GriefBackLabel", g.OtherName));
                    if (sim.IsSelectable && !told) { Main.Notify(sim, back, EmotionStyle.Icon(Emotion.Relieved, 2)); told = true; }
                    continue;
                }
                int before = g.Stage;
                // Une nuit, ou un Sim de la ville rarement calcule : plusieurs etapes ont pu passer.
                while (g.Stage < (int)GriefStage.Done && now >= g.Until)
                {
                    g.Stage++;
                    g.Since = g.Until;
                    g.Until += Hours(sim, (GriefStage)g.Stage, g.Bond);
                }
                if (g.Stage == before) continue;
                // Le poids qui s'en va. Un chagrin ne soulage pas en disparaissant, mais parce qu'il a ete traverse.
                if (g.Stage == (int)GriefStage.Peace) Feelings.Add(s, Emotion.Relieved, 3.2f, 8f, EmotionText.Get("GriefReliefLabel", g.OtherName));
                if (g.Stage < (int)GriefStage.Done && sim.IsSelectable && !told) { Tell(sim, g); told = true; }
            }
        }

        // Ressuscite, sauve de justesse, ou revenu vivre ici en fantome. Introuvable ne veut rien dire : il a pu rester dans l'autre monde.
        private static bool Returned(ulong id)
        {
            SimDescription d = SimDescription.Find(id);
            return d != null && (!d.IsDead || d.IsPlayableGhost);
        }

        private static void Tell(Sim sim, GriefEntry g)
        {
            Emotion[] shown = new Emotion[] { Emotion.Fine, Emotion.Dazed, Emotion.Angry, Emotion.Sad, Emotion.Relieved };
            Main.Notify(sim, EmotionText.Get("GriefStep" + g.Stage, sim.FirstName, g.OtherName), EmotionStyle.Icon(shown[g.Stage], 2));
        }

        public static void AddContributions(SimState s, float now, List<Contribution> list)
        {
            if (!Main.kGriefStages) return;
            foreach (GriefEntry g in s.Griefs)
            {
                float length = g.Until - g.Since;
                GriefRules.Feel((GriefStage)g.Stage, g.Bond, length <= 0f ? 0f : (now - g.Since) / length, Label(g), list);
            }
        }

        private static string Label(GriefEntry g) { return EmotionText.Get("GriefLabel", g.OtherName, EmotionText.Get("GriefStage" + g.Stage)); }

        // ----- Ce qui aide -----

        // Etre entoure, parler, se recueillir : on avance plus vite vers la paix, qui, elle, n'est jamais raccourcie.
        // id : le disparu dont il s'agit, 0 = tous.
        public static void Help(SimState s, ulong id, float hours)
        {
            if (s == null || !Main.kGriefStages) return;
            float now = EmotionEngine.Now();
            foreach (GriefEntry g in s.Griefs)
            {
                if (id != 0 && g.OtherId != id || now - g.LastHelp < kHelpEvery) continue;
                g.LastHelp = now;
                Shorten(g, now, hours);
            }
        }

        private static void Shorten(GriefEntry g, float now, float hours)
        {
            if (g.Stage < (int)GriefStage.Peace) g.Until = Math.Max(now, g.Until - hours);
        }

        // Un calin ou un mot gentil accepte.
        public static void OnReceived(SimState s, string social)
        {
            ActionKind kind;
            if (ActionRules.FromSocial(social, out kind) && (kind == ActionKind.Hug || kind == ActionKind.CheerUp)) Help(s, 0, 4f);
        }

        public static void Listen() { EventTracker.AddListener(EventTypeId.kMournedSim, new ProcessEventDelegate(OnMourned)); }

        private static ListenerAction OnMourned(Event e)
        {
            try
            {
                Sim sim = e.Actor as Sim;
                Urnstone grave = e.TargetObject as Urnstone;
                if (!Store.sDisabled && EmotionEngine.CanFeel(sim) && grave != null && grave.DeadSimsDescription != null)
                    Help(Store.Find(sim.SimDescription.SimDescriptionId), grave.DeadSimsDescription.SimDescriptionId, 12f);
            }
            catch (Exception ex) { Main.Error(ex); }
            return ListenerAction.Keep;
        }

        public static string Journal(SimState s)
        {
            string text = "";
            if (Main.kGriefStages) foreach (GriefEntry g in s.Griefs) if (g.Stage < (int)GriefStage.Done) text += "\n" + Label(g);
            return text;
        }
    }
}
