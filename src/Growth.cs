using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Caractere d'un enfant ou d'un ado : cinq valeurs qui bougent avec ce qu'il fait et ce qu'on lui repond. Regles dans GrowthCore.cs.
    public static class Growth
    {
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        public static bool On { get { return Main.kFamilyBonds && Main.kGrowth; } }

        // Un bambin n'a pas encore d'emotion dans le mod, mais son caractere commence deja.
        public static bool Young(Sim sim)
        {
            return On && sim != null && !sim.HasBeenDestroyed && sim.SimDescription != null && sim.SimDescription.IsHuman && !sim.SimDescription.IsEP11Bot
                && (sim.SimDescription.Toddler || sim.SimDescription.Child || sim.SimDescription.Teen);
        }

        // Son caractere peut se voir : encore jeune, ou adulte avec au moins un trait venu de l'enfance.
        public static bool Shown(Sim sim)
        {
            if (Young(sim)) return true;
            if (!On || !EmotionEngine.CanFeel(sim)) return false;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            return s != null && s.Growth.Exists(delegate(float v) { return GrowthRules.Side(v) != 0; });
        }

        // ----- Ce qui le fait bouger -----

        public static void Listen()
        {
            if (!On) return;
            Hear(EventTypeId.kFinishedHomework, Deed.Homework, 12f);
            Hear(EventTypeId.kCopiedHomework, Deed.Copied, 12f);
            Hear(EventTypeId.kCleanedObject, Deed.Chore, 3f);
            Hear(EventTypeId.kDidLaundry, Deed.Chore, 3f);
            Hear(EventTypeId.kTookOutTrash, Deed.Chore, 3f);
            Hear(EventTypeId.kTeenBreakingCurfew, Deed.Curfew, 12f);
            Hear(EventTypeId.kPullPrank, Deed.Prank, 6f);
            Hear(EventTypeId.kPrankedASim, Deed.Prank, 6f);
            Hear(EventTypeId.kFought, Deed.Fight, 6f);
            // Bambins. Le jeu declare des evenements pour la marche, la parole et le pot, mais ne les envoie jamais : suivre la competence.
            Later.Listen(EventTypeId.kSkillLevelUp, new ProcessEventDelegate(delegate(Event e)
            {
                HasGuidEvent<SkillNames> skill = e as HasGuidEvent<SkillNames>;
                if (skill == null) return ListenerAction.Keep;
                if (skill.Guid == SkillNames.PottyTrain) return Note(e.Actor as Sim, Deed.Potty, 1f);
                if (skill.Guid == SkillNames.LearnToWalk) return Note(e.Actor as Sim, Deed.Walk, 1f);
                return skill.Guid == SkillNames.LearnToTalk ? Note(e.Actor as Sim, Deed.Speak, 1f) : ListenerAction.Keep;
            }));
            // Ici, l'acteur est l'adulte.
            Teach(EventTypeId.kBabyToddlerSnuggle, Deed.Cuddle, 6f);
            Teach(EventTypeId.kToddlerChat, Deed.Cuddle, 6f);
            Teach(EventTypeId.kToddlerTickle, Deed.Cuddle, 6f);
            Teach(EventTypeId.kToddlerTossInAir, Deed.Cuddle, 6f);
            // Ici, l'acteur est la victime.
            Later.Listen(EventTypeId.kRecievedMeanSocial, new ProcessEventDelegate(delegate(Event e) { return Note(e.TargetObject as Sim, Deed.Mean, 3f); }));
        }

        private static void Hear(EventTypeId id, Deed deed, float pause)
        {
            Later.Listen(id, new ProcessEventDelegate(delegate(Event e) { return Note(e.Actor as Sim, deed, pause); }));
        }

        private static void Teach(EventTypeId id, Deed deed, float pause)
        {
            Later.Listen(id, new ProcessEventDelegate(delegate(Event e)
            {
                Sim small = e.TargetObject as Sim;
                if (small == null || small.SimDescription == null || !small.SimDescription.Toddler) return ListenerAction.Keep;
                Family.WithToddler(e.Actor as Sim, small);
                return Note(small, deed, pause);
            }));
        }

        private static ListenerAction Note(Sim sim, Deed deed, float pause)
        {
            try { Did(sim, deed, pause); }
            catch (Exception ex) { Main.Error(ex); }
            return ListenerAction.Keep;
        }

        // pause : heures pendant lesquelles le meme acte ne compte plus.
        public static void Did(Sim sim, Deed deed, float pause)
        {
            if (Store.sDisabled || !Young(sim)) return;
            ulong id = sim.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            if (!sClock.Ready(id, (int)deed, now)) return;
            sClock.Use(id, (int)deed, now, pause);
            Add(sim, GrowthRules.Of(deed));
        }

        // Renvoie ce qui a change, a montrer au joueur : "Empathie +3, Manieres -2". Vide si rien.
        public static string Add(Sim sim, GrowthMark m)
        {
            if (m == null || !Young(sim)) return "";
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            if (!s.Growing && sim.IsSelectable) Main.Notify(sim, EmotionText.Get("GrowthHint", sim.FirstName), EmotionStyle.Icon(Emotion.Curious, 1));
            s.Growing = true;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < GrowthRules.Count; i++)
            {
                if (m.By[i] == 0f) continue;
                float old = s.Growth[i], now = s.Growth[i] = GrowthRules.Move(old, m.By[i]);
                int shown = (int)Math.Round(now) - (int)Math.Round(old);
                if (shown != 0) sb.Append(sb.Length == 0 ? "" : ", ").Append(EmotionText.Get("Value" + i)).Append(' ').Append(Signed(shown));
                int side = GrowthRules.Side(now);
                if (side != 0 && side != GrowthRules.Side(old) && sim.IsSelectable)
                    Main.Notify(sim, EmotionText.Get("GrowthStep", sim.FirstName, EmotionText.Get((side > 0 ? "MarkHigh" : "MarkLow") + i)), EmotionStyle.Icon(side > 0 ? Emotion.Confident : Emotion.Tense, 1));
            }
            return sb.ToString();
        }

        public static string Signed(int n) { return n > 0 ? "+" + n : n.ToString(); }
        private static string Word(int i, int side) { return EmotionText.Get((side > 0 ? "ValueHigh" : "ValueLow") + i); }

        // ----- Ce qu'il change -----

        public static float Feel(Sim sim, SimState s, Emotion e) { return s == null || !On ? 1f : GrowthRules.Feel(s.Growth, e, sim.SimDescription.YoungAdultOrAbove); }

        public static float Contagion(Sim sim)
        {
            SimState s = On ? Store.Find(sim.SimDescription.SimDescriptionId) : null;
            return s == null ? 1f : GrowthRules.Contagion(s.Growth, sim.SimDescription.YoungAdultOrAbove);
        }

        // Il devient adulte : les valeurs s'arretent la. La plus marquee peut devenir un trait du jeu, si le joueur le veut.
        private static readonly TraitNames[] sHigh = new TraitNames[] { TraitNames.Charismatic, TraitNames.Ambitious, TraitNames.Good, TraitNames.Carefree, TraitNames.Friendly };
        private static readonly TraitNames[] sLow = new TraitNames[] { TraitNames.Inappropriate, TraitNames.Slob, TraitNames.MeanSpirited, TraitNames.HotHeaded, TraitNames.Grumpy };

        public static TraitNames TraitOf(int value, bool high) { return (high ? sHigh : sLow)[value]; }

        public static void GrowUp(Sim sim, SimState s)
        {
            s.Growing = false;
            if (On && sim.IsSelectable)
            {
                string kept = "";
                for (int i = 0; i < GrowthRules.Count; i++)
                {
                    int side = GrowthRules.Side(s.Growth[i]);
                    if (side != 0) kept += (kept.Length == 0 ? "" : ", ") + EmotionText.Get((side > 0 ? "MarkHigh" : "MarkLow") + i);
                }
                if (kept.Length > 0) Main.Notify(sim, EmotionText.Get("GrowthEarned", sim.FirstName, kept), EmotionStyle.Icon(Emotion.Proud, 1));
            }
            int best = GrowthRules.Strongest(s.Growth);
            if (!On || !Main.kEvolution || best < 0 || !sim.IsSelectable) return;
            bool high = s.Growth[best] > 0f;
            TraitNames replaced;
            if (!Character.Plan(sim, TraitOf(best, high), out replaced)) return;
            s.LastEvolution = Math.Max(0.01f, EmotionEngine.Now());
            Simulator.AddObject(new EvolutionTask(sim, (high ? "High" : "Low") + best, TraitOf(best, high), replaced));
        }

        // ----- Fenetre de l'etat -----

        public static string Journal(Sim sim, SimState s)
        {
            if (!On) return "";
            StringBuilder all = new StringBuilder(Lines(s, sim.SimDescription.YoungAdultOrAbove, ""));
            // Un bambin n'a pas de plaque : son caractere se lit chez ses parents.
            if (sim.SimDescription.YoungAdultOrAbove && sim.Household != null) foreach (Sim small in sim.Household.Sims)
                if (Young(small) && small.SimDescription.Toddler && Family.Raises(sim, small)) all.Append(Lines(Store.Get(small.SimDescription.SimDescriptionId), false, small.FirstName));
            return all.ToString();
        }

        public static string Lines(SimState s, bool grown, string who)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < GrowthRules.Count; i++)
            {
                int side = GrowthRules.Side(s.Growth[i]);
                if (grown && side == 0) continue;
                sb.Append("\n- ").Append(EmotionText.Get("Value" + i));
                if (!grown) sb.Append(' ').Append(Signed((int)Math.Round(s.Growth[i])));
                if (side != 0) sb.Append(" (").Append(Word(i, side)).Append(')');
            }
            return sb.Length == 0 ? "" : "\n" + (who.Length > 0 ? EmotionText.Get("GrowthOf", who) : EmotionText.Get(grown ? "GrowthKept" : "GrowthNow")) + sb;
        }
    }

    // Un enfant ou un ado du foyer joue vient demander quelque chose a son parent, au fil de la journee.
    public static class Questions
    {
        private const float kFrom = 7f, kTo = 22f, kPhoneFrom = 9f;
        private const float kChance = 2f;   // a chaque passage, toutes les dix minutes

        public static bool sOpen;           // une seule question a la fois

        public static void Reset() { sOpen = false; }

        public static void Consider(Sim kid)
        {
            if (sOpen || Main.kQuestionDays <= 0f || !Ready(kid) || !GameStates.IsLiveState || !RandomUtil.RandomChance(kChance)) return;
            bool phone;
            Sim parent = ParentFor(kid, SimClock.HoursPassedOfDay, out phone);
            if (parent == null) return;
            List<Question> all = QuestionRules.Find(View(kid, parent, SimClock.HoursPassedOfDay), Store.Get(kid.SimDescription.SimDescriptionId).Asked);
            if (phone) all.RemoveAll(delegate(Question q) { return q.Id == 2 || q.Id == 7 || q.Id == 16; }); // il faut etre la
            if (all.Count == 0) return;
            sOpen = true;
            Simulator.AddObject(new QuestionTask(kid, parent, RandomUtil.GetRandomObjectFromList(all).Id, phone));
        }

        public static QuestionView View(Sim kid, Sim parent, float hour)
        {
            FamilyView f = Family.View(parent, kid);
            QuestionView v = new QuestionView();
            v.Teen = f.Teen; v.Toddler = kid.SimDescription.Toddler; v.Hour = hour; v.Phase = f.Phase; v.KidMood = f.KidMood; v.ParentMood = f.ParentMood; v.Trust = f.Trust;
            return v;
        }

        // Le foyer joue, et pas trop souvent, tous enfants confondus.
        public static bool Ready(Sim kid)
        {
            if (Store.sDisabled || !Growth.Young(kid) || !kid.IsSelectable || kid.IsSleeping || kid.Household == null) return false;
            float now = EmotionEngine.Now(), gap = QuestionRules.Gap(Main.kQuestionDays);
            foreach (Sim other in kid.Household.Sims)
            {
                SimState s = other.SimDescription == null ? null : Store.Find(other.SimDescription.SimDescriptionId);
                if (s != null && s.LastQuestion > 0f && now >= s.LastQuestion && now - s.LastQuestion < gap) return false;
            }
            return true;
        }

        // De preference un parent qui est la. Un ado peut aussi appeler.
        private static Sim ParentFor(Sim kid, float hour, out bool phone)
        {
            phone = false;
            if (hour < kFrom || hour >= kTo) return null;
            List<Sim> here = new List<Sim>(), away = new List<Sim>();
            foreach (Sim p in kid.Household.Sims)
            {
                if (!p.IsSelectable || p.IsSleeping || !Family.Raises(p, kid)) continue;
                if (p.LotCurrent != null && !p.LotCurrent.IsWorldLot && p.LotCurrent == kid.LotCurrent) here.Add(p); else away.Add(p);
            }
            if (here.Count > 0) return RandomUtil.GetRandomObjectFromList(here);
            if (away.Count == 0 || !kid.SimDescription.Teen || hour < kPhoneFrom) return null;
            phone = true;
            return RandomUtil.GetRandomObjectFromList(away);
        }

        public static void Asked(Sim kid, int id)
        {
            SimState s = Store.Get(kid.SimDescription.SimDescriptionId);
            s.LastQuestion = Math.Max(0.01f, EmotionEngine.Now());
            s.Asked.Add(id);
            while (s.Asked.Count > QuestionRules.Memory) s.Asked.RemoveAt(0);
        }
    }

    public class QuestionTask : Task
    {
        private readonly Sim mKid, mParent;
        private readonly int mId;
        private readonly bool mPhone;

        public QuestionTask() { }
        public QuestionTask(Sim kid, Sim parent, int id, bool phone) { mKid = kid; mParent = parent; mId = id; mPhone = phone; }

        public override void Simulate()
        {
            try
            {
                if (GameStates.IsLiveState && Questions.Ready(mKid) && Family.Raises(mParent, mKid))
                {
                    Questions.Asked(mKid, mId);
                    string kid = mKid.FirstName, parent = mParent.FirstName, key = "KidAsk" + mId;
                    ThreeButtonDialog.ButtonPressed choice = ThreeButtonDialog.Show(
                        (mPhone ? EmotionText.Get("KidAskPhone", kid, parent) + "\n\n" : "") + EmotionText.Get(key, kid, parent),
                        EmotionText.Get(key + "A"), EmotionText.Get(key + "B"), EmotionText.Get(key + "C"));
                    // Ils ont pu disparaitre, ou le mod etre coupe, pendant que la boite etait ouverte.
                    if (!Store.sDisabled && Family.Raises(mParent, mKid)) Family.Answer(mKid, mParent, QuestionRules.Of(mId), (int)choice);
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            Questions.sOpen = false;
            Simulator.DestroyObject(ObjectId);
        }
    }
}
