using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Attirance, desir et jalousie. REGLE : les deux Sims doivent etre adultes (jeune adulte et plus),
    // sans lien de sang, et le jeu doit autoriser la romance entre eux. Tout passe par Adult et Compatible.
    public static class Intimacy
    {
        private const int kTastes = 13;

        public static bool Adult(Sim sim)
        {
            return EmotionEngine.CanFeel(sim) && sim.SimDescription.YoungAdultOrAbove;
        }

        public static bool Compatible(Sim a, Sim b)
        {
            if (a == b || !Adult(a) || !Adult(b)) return false;
            SimDescription x = a.SimDescription, y = b.SimDescription;
            if (x.Genealogy != null && y.Genealogy != null && x.Genealogy.IsBloodRelated(y.Genealogy)) return false;
            if (!x.CanHaveRomanceWith(y)) return false;
            return x.Partner == y || x.CheckAutonomousGenderPreference(y);
        }

        // Chez les plus jeunes, on revient aux emotions tout public d'avant.
        public static void KeepSuitable(List<Contribution> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i].Emotion = EmotionResolver.Public(list[i].Emotion);
                if (list[i].Emotion == Emotion.Fine) list.RemoveAt(i);
            }
        }

        // ----- Gouts : deux choses qui plaisent, une qui refroidit -----

        public static void Tastes(ulong id, out int first, out int second, out int turnOff)
        {
            first = (int)(EmotionResolver.Mix(id, 1) % kTastes);
            second = (first + 1 + (int)(EmotionResolver.Mix(id, 2) % (kTastes - 1))) % kTastes;
            // Ce qui refroidit est toujours un trait de caractere, jamais un physique.
            turnOff = 3 + (int)(EmotionResolver.Mix(id, 3) % (kTastes - 3));
            while (turnOff == first || turnOff == second) turnOff = turnOff == kTastes - 1 ? 3 : turnOff + 1;
        }

        public static string TasteName(int taste) { return EmotionText.Get("Taste" + taste); }

        private static bool Any(TraitManager t, params TraitNames[] names)
        {
            if (t == null) return false;
            foreach (TraitNames n in names) if (t.HasElement(n)) return true;
            return false;
        }

        private static bool Skilled(Sim sim, params SkillNames[] names)
        {
            if (sim.SkillManager == null) return false;
            foreach (SkillNames n in names) if (sim.SkillManager.GetSkillLevel(n) >= 5) return true;
            return false;
        }

        public static bool Has(Sim sim, int taste)
        {
            TraitManager t = sim.TraitManager;
            SimDescription d = sim.SimDescription;
            switch (taste)
            {
                case 0: return Any(t, TraitNames.Athletic) || Skilled(sim, SkillNames.Athletic);
                case 1: return d.Weight >= 0.3f;
                case 2: return d.Weight <= -0.3f;
                case 3: return Any(t, TraitNames.GoodSenseOfHumor, TraitNames.PartyAnimal, TraitNames.Childish);
                case 4: return Any(t, TraitNames.Genius, TraitNames.BookWorm) || Skilled(sim, SkillNames.Logic);
                case 5: return Any(t, TraitNames.Artistic) || Skilled(sim, SkillNames.Painting, SkillNames.Guitar, SkillNames.Writing);
                case 6: return Any(t, TraitNames.MeanSpirited, TraitNames.HotHeaded, TraitNames.Rebellious, TraitNames.Daredevil);
                case 7: return Any(t, TraitNames.Good, TraitNames.Friendly, TraitNames.Nurturing);
                case 8: return Any(t, TraitNames.Charismatic) || Skilled(sim, SkillNames.Charisma);
                case 9: return Any(t, TraitNames.NaturalCook) || Skilled(sim, SkillNames.Cooking);
                case 10: return Any(t, TraitNames.Ambitious, TraitNames.Workaholic, TraitNames.Perfectionist);
                case 11: return Any(t, TraitNames.Shy, TraitNames.Loner);
                case 12: return Any(t, TraitNames.Flirty, TraitNames.GreatKisser, TraitNames.HopelessRomantic);
            }
            return false;
        }

        // Parente, gouts, traits et competences changent lentement : une heure de memoire par couple.
        private struct Known { public float Value; public float Hour; }
        private static readonly Dictionary<ulong, Dictionary<ulong, Known>> sKnown = new Dictionary<ulong, Dictionary<ulong, Known>>();

        public static void Reset() { sKnown.Clear(); }

        // 0 a 100 : ce que a ressent pour b. L'inverse peut etre tres different.
        public static float Attraction(Sim a, Sim b)
        {
            // L'age est verifie a chaque fois, jamais memorise.
            if (!Main.kAttraction || a == b || !Adult(a) || !Adult(b)) return 0f;
            ulong from = a.SimDescription.SimDescriptionId, to = b.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            Dictionary<ulong, Known> mine;
            if (!sKnown.TryGetValue(from, out mine))
            {
                mine = new Dictionary<ulong, Known>();
                sKnown[from] = mine;
            }
            Known k;
            if (mine.TryGetValue(to, out k) && now >= k.Hour && now - k.Hour < 1f) return k.Value;
            k.Value = Measure(a, b);
            k.Hour = now;
            mine[to] = k;
            return k.Value;
        }

        private static float Measure(Sim a, Sim b)
        {
            if (!Compatible(a, b)) return 0f;
            ulong id = a.SimDescription.SimDescriptionId;
            int one, two, off;
            Tastes(id, out one, out two, out off);
            Relationship rel = Relationship.Get(a, b, false);
            float chemistry = (EmotionResolver.Mix(id, b.SimDescription.SimDescriptionId) % 1000) / 1000f;
            return EmotionResolver.Attraction(chemistry, rel != null && rel.AreAttracted,
                (Has(b, one) ? 1 : 0) + (Has(b, two) ? 1 : 0), Has(b, off) ? 1 : 0,
                rel == null ? 0f : rel.LTR.Liking, rel != null && rel.AreRomantic());
        }

        public static Sim PartnerOf(Sim sim)
        {
            SimDescription p = sim.SimDescription.Partner;
            return p == null ? null : p.CreatedSim;
        }

        // ----- Ce que cela fait ressentir -----

        public static void AddContributions(Sim sim, SimState state, float now, float hours, List<Contribution> list)
        {
            if (!Adult(sim)) { state.Libido = 0f; state.Doubt = 0f; return; }
            Sim partner = PartnerOf(sim);
            if (state.LastUpdate < 0f) state.Libido = EmotionResolver.Mix(sim.SimDescription.SimDescriptionId, 5) % 50; // tout le monde ne part pas du meme point
            if (Main.kLibido) Grow(sim, state, hours); else state.Libido = 0f;

            Sim best = null;
            float strongest = 0f;
            bool together = false, rival = false;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                if (other.SimDescription.SimDescriptionId == state.RivalId) rival = true;
                if (other == partner) together = true;
                float a = Attraction(sim, other);
                if (partner != null && other != partner && !sim.TraitManager.HasElement(TraitNames.CommitmentIssues)) a -= 10f;
                if (a > strongest) { strongest = a; best = other; }
            }
            float w = EmotionResolver.DesireWeight(strongest);
            float need = EmotionResolver.LibidoWeight(state.Libido);
            if (w > 0f)
            {
                // En manque et en bonne compagnie : le manque devient du desir.
                list.Add(new Contribution(EmotionText.Get("DesireLabel", best.FirstName), Emotion.Desire, w + need * 0.6f, false));
            }
            else if (need > 0f) list.Add(new Contribution(EmotionText.Get("CravingLabel"), Emotion.Craving, need, false));

            if (together)
            {
                Relationship rel = Relationship.Get(sim, partner, false);
                float liking = rel == null ? 0f : rel.LTR.Liking;
                if (liking >= 40f) list.Add(new Contribution(EmotionText.Get("LoveLabel", partner.FirstName), Emotion.InLove, liking / 100f * 1.6f, false));
            }
            if (partner == null || state.DoubtId != partner.SimDescription.SimDescriptionId) state.Doubt = 0f;
            float j = EmotionResolver.JealousWeight(state.Doubt);
            if (j > 0f) list.Add(new Contribution(EmotionText.Get("JealousLabel", string.IsNullOrEmpty(state.RivalName) ? EmotionText.Get("SomeoneElse") : state.RivalName), Emotion.Jealous, rival ? j * 1.4f : j, false));
        }

        // Le manque met trois a six jours a s'installer, selon le temperament.
        private static void Grow(Sim sim, SimState state, float hours)
        {
            float rate = 0.5f + (EmotionResolver.Mix(sim.SimDescription.SimDescriptionId, 4) % 100) / 200f;
            if (sim.TraitManager.HasElement(TraitNames.Flirty)) rate *= 1.4f;
            if (sim.TraitManager.HasElement(TraitNames.Unflirty)) rate *= 0.3f;
            if (sim.SimDescription.Elder) rate *= 0.6f;
            state.Libido = Math.Min(100f, state.Libido + rate * Math.Max(0f, Math.Min(24f, hours)));
        }

        // ----- Crac-crac -----

        public static void OnWoohoo(Sim sim, Sim other)
        {
            if (!Adult(sim) || !Adult(other)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            ulong otherId = other.SimDescription.SimDescriptionId;
            // Le jeu envoie parfois l'evenement deux fois.
            if (state.LastNightWith == otherId && now - state.LastNight < 1f && now >= state.LastNight) return;
            state.LastNight = now;
            state.LastNightWith = otherId;

            Relationship rel = Relationship.Get(sim, other, false);
            bool mood = state.Level > 0 && ((Emotion)state.Emotion == Emotion.Desire || (Emotion)state.Emotion == Emotion.InLove || (Emotion)state.Emotion == Emotion.Flirty);
            int quality = EmotionResolver.NightQuality(Math.Max(40f, Attraction(sim, other)), // ils l'ont voulu tous les deux, meme si l'attirance est coupee
                rel == null ? 0f : rel.LTR.Liking, mood, RandomUtil.GetFloat(0f, 1f));
            Finish(sim, state, other, quality, now);
        }

        public static void Finish(Sim sim, SimState state, Sim other, int quality, float now)
        {
            state.Libido = quality == 0 ? state.Libido * 0.6f : 0f;
            string text = EmotionText.Get("Night" + quality, other.FirstName);
            if (quality == 0) Feelings.Add(state, Emotion.Craving, 2f, 5f, text);
            else Feelings.Add(state, Emotion.Fulfilled, quality == 2 ? 6.5f : 3.5f, quality == 2 ? 10f : 6f, text);
            if (quality == 2) { state.GreatNights++; Drama.AddPressure(state, -30f); }
            else if (quality == 1) Drama.AddPressure(state, -15f);
            if (sim.IsSelectable) Main.Notify(sim, sim.FirstName + "\n" + text, EmotionStyle.Icon(quality == 0 ? Emotion.Craving : Emotion.Fulfilled, quality + 1));

            bool known = false;
            foreach (MemoryEntry m in state.Memories) if (m.Kind == (int)MemoryKind.FirstNight && m.OtherId == other.SimDescription.SimDescriptionId) known = true;
            if (!known) Memories.Add(sim, MemoryKind.FirstNight, other.SimDescription.SimDescriptionId, other.FirstName);

            Sim partner = PartnerOf(sim);
            if (sim.SimDescription.Partner != null && partner != other)
            {
                state.LastAffair = now;
                bool careless = sim.TraitManager.HasElement(TraitNames.CommitmentIssues) || sim.TraitManager.HasElement(TraitNames.MeanSpirited);
                if (!careless) Feelings.Add(state, Emotion.Embarrassed, 3f, 24f, EmotionText.Get("GuiltLabel", sim.SimDescription.Partner.FirstName));
            }
            Wishes.Done(sim, state, WishKind.Intimate);
        }

        // ----- Jalousie : un doute, puis une question, puis une crise -----

        public static bool IsAmorous(string social)
        {
            return !string.IsNullOrEmpty(social) && ActionData.Get(social) != null && ActionData.IntendedCommodity(social) == CommodityTypes.Amorous;
        }

        // a drague b : que voient les autres ?
        public static void NoticeFlirt(Sim a, Sim b)
        {
            if (!Main.kJealousy || !Adult(a) || !Adult(b)) return;
            if (a.SimDescription.Partner != null && a.SimDescription.Partner != b.SimDescription) Store.Get(a.SimDescription.SimDescriptionId).LastAffair = EmotionEngine.Now();
            if (b.SimDescription.Partner != null && b.SimDescription.Partner != a.SimDescription) Store.Get(b.SimDescription.SimDescriptionId).LastAffair = EmotionEngine.Now();
            foreach (Sim w in Drama.RoomMates(a))
            {
                if (w == b) continue;
                if (a.SimDescription.Partner == w.SimDescription) Suspect(w, a, b, 30f);
                else if (b.SimDescription.Partner == w.SimDescription) Suspect(w, b, a, 20f);
            }
        }

        public static void Suspect(Sim sim, Sim partner, Sim rival, float amount)
        {
            if (!Main.kJealousy || !Adult(sim) || sim.IsSleeping || sim.TraitManager.HasElement(TraitNames.NoJealousy)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            ulong id = partner.SimDescription.SimDescriptionId;
            if (state.DoubtId != id) { state.DoubtId = id; state.Doubt = 0f; }
            float old = state.Doubt;
            state.Doubt = Math.Min(100f, old + amount);
            if (rival != null) { state.RivalId = rival.SimDescription.SimDescriptionId; state.RivalName = rival.FirstName; }
            if (old < 40f && state.Doubt >= 40f && sim.IsSelectable)
            {
                Main.Notify(sim, EmotionText.Get("DoubtStart", sim.FirstName, partner.FirstName, state.RivalName), EmotionStyle.Icon(Emotion.Jealous, 1));
            }
        }

        public static void CheckDoubt(Sim sim, SimState state, float now)
        {
            if (state.Doubt < 70f || !Adult(sim) || now - state.LastDoubtTalk < 24f && now >= state.LastDoubtTalk) return;
            Sim partner = PartnerOf(sim);
            if (partner == null || !Drama.RoomMates(sim).Contains(partner)) return;
            state.LastDoubtTalk = now;
            if (sim.IsSelectable && Main.kChoices) { Simulator.AddObject(new DoubtTask(sim, partner)); return; }
            // Les autres reagissent selon leur caractere.
            if (Any(sim.TraitManager, TraitNames.HotHeaded, TraitNames.MeanSpirited, TraitNames.Dramatic, TraitNames.Neurotic) || state.Doubt >= 95f) Confront(sim, state, partner);
            else Drama.AddPressure(state, 20f);
        }

        // Renvoie true si le partenaire avait vraiment quelque chose a se reprocher.
        public static bool Confront(Sim sim, SimState state, Sim partner)
        {
            float now = EmotionEngine.Now();
            SimState other = Store.Get(partner.SimDescription.SimDescriptionId);
            bool guilty = other.LastAffair > 0f && now - other.LastAffair < 7f * 24f;
            Relationship rel = Relationship.Get(sim, partner, true);
            state.Doubt = guilty ? 60f : 10f;
            if (guilty)
            {
                other.LastAffair = 0f; // l'histoire est sortie
                Memories.Add(sim, MemoryKind.Betrayal, partner.SimDescription.SimDescriptionId, partner.FirstName);
                Memories.SpreadGrudge(sim, partner);
                Feelings.Add(other, Emotion.Embarrassed, 4f, 12f, EmotionText.Get("ExposedLabel", sim.FirstName));
                if (rel != null) rel.LTR.UpdateLiking(-25f);
                HomeMood.Change(sim, -20f);
                Rumors.Witnessed(partner, sim, RumorKind.Betrayal, 7f);
            }
            else
            {
                Memories.Add(partner, MemoryKind.Dispute, sim.SimDescription.SimDescriptionId, sim.FirstName);
                Feelings.Add(state, Emotion.Embarrassed, 2f, 4f, EmotionText.Get("WrongLabel", partner.FirstName));
                if (rel != null) rel.LTR.UpdateLiking(-10f);
                HomeMood.Change(sim, -6f);
            }
            if (sim.IsSelectable || partner.IsSelectable)
            {
                Main.Notify(sim, EmotionText.Get(guilty ? "ConfrontTrue" : "ConfrontFalse", sim.FirstName, partner.FirstName), EmotionStyle.Icon(Emotion.Jealous, guilty ? 3 : 1));
            }
            return guilty;
        }

        public static string Journal(Sim sim, SimState state)
        {
            if (!Adult(sim)) return "";
            string text = "";
            if (Main.kAttraction)
            {
                int one, two, off;
                Tastes(sim.SimDescription.SimDescriptionId, out one, out two, out off);
                text += "\n" + EmotionText.Get("Tastes", TasteName(one), TasteName(two), TasteName(off));
                Sim best = null;
                float strongest = 0f;
                foreach (Sim other in Drama.RoomMates(sim)) { float a = Attraction(sim, other); if (a > strongest) { strongest = a; best = other; } }
                if (best != null) text += "\n" + EmotionText.Get("AttractionNow", best.FirstName, ((int)strongest).ToString());
            }
            if (Main.kLibido) text += "\n" + EmotionText.Get("LibidoNow", ((int)state.Libido).ToString());
            if (state.Doubt >= 10f) text += "\n" + EmotionText.Get("DoubtNow", ((int)state.Doubt).ToString());
            return text;
        }
    }

    public class DoubtTask : Task
    {
        private readonly Sim mSim, mPartner;

        public DoubtTask() { }
        public DoubtTask(Sim sim, Sim partner) { mSim = sim; mPartner = partner; }

        public override void Simulate()
        {
            try
            {
                if (!Store.sDisabled && GameStates.IsLiveState && Intimacy.Adult(mSim) && Intimacy.Adult(mPartner))
                {
                    SimState state = Store.Get(mSim.SimDescription.SimDescriptionId);
                    ThreeButtonDialog.ButtonPressed choice = ThreeButtonDialog.Show(
                        EmotionText.Get("AskDoubt", mSim.FirstName, mPartner.FirstName, string.IsNullOrEmpty(state.RivalName) ? EmotionText.Get("SomeoneElse") : state.RivalName),
                        EmotionText.Get("DoubtConfront"), EmotionText.Get("DoubtTrust"), EmotionText.Get("DoubtSilent"));
                    if (!Store.sDisabled && Intimacy.Adult(mSim) && Intimacy.Adult(mPartner))
                    {
                        if (choice == ThreeButtonDialog.ButtonPressed.FirstButton) Intimacy.Confront(mSim, state, mPartner);
                        else if (choice == ThreeButtonDialog.ButtonPressed.SecondButton)
                        {
                            state.Doubt = 15f;
                            Relationship rel = Relationship.Get(mSim, mPartner, true);
                            if (rel != null) rel.LTR.UpdateLiking(4f);
                        }
                        else Drama.AddPressure(state, 25f);
                        EmotionEngine.Update(mSim);
                    }
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            Simulator.DestroyObject(ObjectId);
        }
    }
}
