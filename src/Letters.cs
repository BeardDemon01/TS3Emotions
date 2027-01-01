using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // La lettre qu'un Sim en colere ecrit sans l'envoyer (activite 2) : un Sim de la maison peut en retrouver les morceaux.
    // Les regles sont dans LetterCore.cs.
    public static class Letters
    {
        public const int Written = 2;       // activite en solo
        public const int Reading = 60;      // animation de la lecture, hors des activites

        private static bool sAsking;        // une seule question a la fois

        public static void Reset() { sAsking = false; }

        private static float Liking(SimDescription a, SimDescription b)
        {
            Relationship r = a == null || b == null ? null : Relationship.Get(a, b, false);
            return r == null ? 0f : r.LTR.Liking;
        }

        private static Sim Body(ulong id)
        {
            SimDescription d = id == 0 ? null : SimDescription.Find(id);
            return d == null || !EmotionEngine.CanFeel(d.CreatedSim) ? null : d.CreatedSim;
        }

        // ----- L'auteur -----

        // A qui il en veut le plus : 0 si la lettre ne vise personne.
        public static void Write(Sim sim, SimState s, bool torn)
        {
            if (Main.kLetterChance <= 0f) return;
            float now = EmotionEngine.Now(), lowest = -0.5f;
            SimDescription me = sim.SimDescription, to = null;
            List<ulong> ids = new List<ulong>();
            foreach (MemoryEntry m in s.Memories) if (m.OtherId != 0 && Memories.IsBad(m)) ids.Add(m.OtherId);
            if (sim.Household != null) foreach (SimDescription d in sim.Household.SimDescriptions) ids.Add(d.SimDescriptionId);
            foreach (ulong id in ids)
            {
                SimDescription d = id == me.SimDescriptionId ? null : SimDescription.Find(id);
                if (d == null || !d.IsHuman || !d.ChildOrAbove) continue;
                float score = Memories.Bias(s, id, now) + Math.Min(0f, Liking(me, d) / 10f);
                if (score < lowest) { lowest = score; to = d; }
            }
            s.LetterHour = Math.Max(0.01f, now);
            s.LetterTorn = torn;
            s.LetterTo = to == null ? 0 : to.SimDescriptionId;
            s.LetterCause = 0;
            float worst = 0f;
            foreach (MemoryEntry m in s.Memories)
                if (to != null && m.OtherId == s.LetterTo && Memories.IsBad(m) && m.Current(now) > worst) { worst = m.Current(now); s.LetterCause = m.Kind + 1; }
        }

        // Quelques mots de la lettre, selon ce que l'auteur reproche.
        public static string Words(ulong to, int cause)
        {
            string key = to == 0 ? "Nobody" : cause == (int)MemoryKind.Dispute + 1 ? "Dispute" : cause == (int)MemoryKind.Betrayal + 1 ? "Betrayal"
                : cause == (int)MemoryKind.Fight + 1 ? "Fight" : "Other";
            return EmotionText.Get("LetterWords" + key);
        }

        // ----- La trouvaille -----

        // La lettre d'un autre Sim de la maison, s'il n'est pas dans la piece.
        private static SimDescription Lost(Sim sim, float now)
        {
            if (sim.Household == null || sim.LotCurrent == null || sim.LotCurrent != sim.LotHome) return null;
            foreach (SimDescription d in sim.Household.SimDescriptions)
            {
                if (d == null || d == sim.SimDescription) continue;
                SimState s = Store.Find(d.SimDescriptionId);
                if (s == null || !LetterRules.Findable(s.LetterHour, now)) continue;
                if (d.CreatedSim != null && d.CreatedSim.LotCurrent == sim.LotCurrent && d.CreatedSim.RoomId == sim.RoomId) continue;
                return d;
            }
            return null;
        }

        // Un Sim libre, chez lui, tombe parfois dessus.
        public static bool Consider(Sim sim, SimState state, float now)
        {
            if (Main.kLetterChance <= 0f || state.ReadChoice != 0) return false;
            SimDescription writer = Lost(sim, now);
            if (writer == null) return false;
            TraitManager t = writer.TraitManager;
            float chance = LetterRules.FindChance(Main.kLetterChance, Store.Get(writer.SimDescriptionId).LetterTorn,
                Tastes.Any(t, TraitNames.AbsentMinded, TraitNames.Slob), Tastes.Any(t, TraitNames.Neat, TraitNames.Perfectionist));
            if (!RandomUtil.RandomChance(chance)) return false;
            InteractionInstance i = new ReadLetterAction.Definition(writer.SimDescriptionId).CreateInstance(sim, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }

        public static bool Waits(ulong writer)
        {
            SimState s = Store.Find(writer);
            return !Store.sDisabled && s != null && s.LetterHour > 0f;
        }

        // La lettre est lue : elle ne peut plus etre trouvee par un autre.
        public static void Read(Sim reader, ulong writer)
        {
            SimState w = Store.Find(writer);
            if (w == null || w.LetterHour <= 0f || SimDescription.Find(writer) == null) return;
            w.LetterHour = 0f;
            Receive(reader, writer, w.LetterTo, w.LetterCause);
        }

        private static void Receive(Sim reader, ulong writer, ulong to, int cause)
        {
            SimState s = Store.Get(reader.SimDescription.SimDescriptionId);
            s.ReadFrom = writer; s.ReadTo = to; s.ReadCause = cause;
            s.ReadChoice = 0; s.ReadSocial = null; s.ReadUntil = 0f;
            LetterView v = View(reader, s);
            if (reader.IsSelectable && Main.kChoices && !sAsking) { sAsking = true; Simulator.AddObject(new LetterTask(reader)); return; }
            Choose(reader, LetterRules.Decide(v, RandomUtil.GetFloat(0f, 1f)));
        }

        public static LetterView View(Sim sim, SimState s)
        {
            LetterView v = new LetterView();
            SimDescription me = sim.SimDescription, writer = SimDescription.Find(s.ReadFrom), to = s.ReadTo == 0 ? null : SimDescription.Find(s.ReadTo);
            v.Mine = s.ReadTo == me.SimDescriptionId;
            v.CanGive = !v.Mine && Body(s.ReadTo) != null && Relationship.Get(me, to, false) != null;
            v.Liking = Liking(me, writer);
            TraitManager t = sim.TraitManager;
            v.Kind = Tastes.Any(t, TraitNames.Good, TraitNames.Friendly);
            v.Hot = Tastes.Any(t, TraitNames.HotHeaded);
            v.Mean = Tastes.Any(t, TraitNames.MeanSpirited, TraitNames.Evil);
            v.Shy = Tastes.Any(t, TraitNames.Loner, TraitNames.Coward);
            v.Angry = s.Level > 0 && Emotions.Base((Emotion)s.Emotion) == Emotion.Angry;
            return v;
        }

        // ----- La suite -----

        public static void Choose(Sim sim, LetterChoice c)
        {
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            if (!LetterRules.NeedsTalk(c)) { Apply(sim, s, c, true); return; }
            s.ReadChoice = (int)c;
            s.ReadUntil = EmotionEngine.Now() + LetterRules.Patience;
            Follow(sim);
        }

        private static ulong TargetOf(SimState s) { return s.ReadChoice == (int)LetterChoice.Give ? s.ReadTo : s.ReadFrom; }

        private static string[] Socials(LetterChoice c)
        {
            switch (c)
            {
                case LetterChoice.Talk: return new string[] { "Reveal Secret", "Chat" };
                case LetterChoice.Confront: return new string[] { "Argue", "Complain", "Chat" };
                case LetterChoice.Comfort: return new string[] { "Friendly Hug", "Cheer Up", "Chat" };
                default: return new string[] { "Gossip", "Chat" };
            }
        }

        // Le choix est fait : aller voir l'autre des qu'il est la et reveille, sans rien interrompre.
        public static void Follow(Sim sim)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            if (s == null || s.ReadChoice == 0) return;
            LetterChoice c = (LetterChoice)s.ReadChoice;
            ulong id = TargetOf(s);
            if (EmotionEngine.Now() > s.ReadUntil || SimDescription.Find(id) == null) { Apply(sim, s, LetterRules.GiveUp(c), true); return; }
            Sim target = Body(id);
            if (target == null || sim.IsSleeping || target.IsSleeping || sim.LotCurrent == null || sim.LotCurrent.IsWorldLot || sim.LotCurrent != target.LotCurrent
                || sim.InteractionQueue == null || sim.InteractionQueue.Count > 0) return;
            foreach (string social in Socials(c))
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
                if (i == null || !i.Test() || !sim.InteractionQueue.Add(i)) continue;
                s.MoveSocial = s.TalkSocial = s.TasteSocial = s.FamilySocial = s.FeudSocial = null; // un seul geste du mod a la fois
                s.ReadSocial = social;
                return;
            }
        }

        // La conversation a eu lieu. Faux si ce n'est pas la notre.
        public static bool OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (s.ReadChoice == 0 || string.IsNullOrEmpty(s.ReadSocial) || s.ReadSocial != social || TargetOf(s) != target.SimDescription.SimDescriptionId) return false;
            LetterChoice c = (LetterChoice)s.ReadChoice;
            SimState o = Store.Find(s.ReadFrom);
            bool angry = o != null && o.Level > 0 && Emotions.Base((Emotion)o.Emotion) == Emotion.Angry;
            Apply(actor, s, c, c == LetterChoice.Give || accepted && RandomUtil.RandomChance(LetterRules.Chance(c, View(actor, s), angry)));
            return true;
        }

        public static void Apply(Sim sim, SimState s, LetterChoice c, bool well)
        {
            ulong from = s.ReadFrom, to = s.ReadTo, me = sim.SimDescription.SimDescriptionId;
            int cause = s.ReadCause;
            s.ReadChoice = 0; s.ReadSocial = null; s.ReadFrom = 0; s.ReadTo = 0; s.ReadCause = 0;
            SimDescription writer = SimDescription.Find(from);
            if (writer == null) return;
            Sim author = Body(from), other = Body(to);
            LetterMark m = LetterRules.Mark(c, well);
            string label = EmotionText.Get("LetterLabel");
            if (m.Reader != Emotion.Fine) Feelings.Add(s, m.Reader, 2f, 6f, label);
            Drama.AddPressure(s, m.ReaderPressure);
            Relationship r = Relationship.Get(sim.SimDescription, writer, false);
            if (r != null && m.Liking != 0f) r.LTR.UpdateLiking(m.Liking);
            if (author != null)
            {
                SimState w = Store.Get(from);
                if (m.Writer != Emotion.Fine) Feelings.Add(w, m.Writer, 2f, 6f, label);
                Drama.AddPressure(w, m.WriterPressure);
                if (m.Forgives) { Memories.Forgive(w, me, EmotionEngine.Now()); Feuds.Soothe(sim.SimDescription, writer); }
                if (m.Dispute)
                {
                    Memories.Add(author, MemoryKind.Dispute, me, sim.FirstName);
                    Memories.Add(sim, MemoryKind.Dispute, from, author.FirstName);
                }
            }
            if (m.Home != 0f) HomeMood.Change(sim, m.Home);
            if (sim.IsSelectable || author != null && author.IsSelectable)
                Main.Notify(sim, EmotionText.Get("LetterDone" + (int)c + (well ? "" : "Bad"), sim.FirstName, writer.FirstName, other == null ? "" : other.FirstName),
                    EmotionStyle.Icon(m.Reader != Emotion.Fine ? m.Reader : m.Writer, 1));
            // Le destinataire a maintenant la lettre en main.
            if (c == LetterChoice.Give && other != null) Receive(other, from, to, cause);
        }

        // Dans sa propre tache, comme ChoiceTask.
        public class LetterTask : Task
        {
            private readonly Sim mSim;
            public LetterTask() { }
            public LetterTask(Sim sim) { mSim = sim; }

            public override void Simulate()
            {
                try
                {
                    SimState s = mSim == null || mSim.SimDescription == null ? null : Store.Find(mSim.SimDescription.SimDescriptionId);
                    SimDescription writer = s == null || s.ReadFrom == 0 ? null : SimDescription.Find(s.ReadFrom);
                    if (writer != null && !Store.sDisabled && GameStates.IsLiveState && EmotionEngine.CanFeel(mSim))
                    {
                        LetterChoice c = Ask(mSim, s, writer);
                        if (!Store.sDisabled && EmotionEngine.CanFeel(mSim)) Choose(mSim, c);
                    }
                }
                catch (Exception ex) { Main.Error(ex); }
                finally { sAsking = false; }
                Simulator.DestroyObject(ObjectId);
            }

            private static LetterChoice Ask(Sim sim, SimState s, SimDescription writer)
            {
                LetterView v = View(sim, s);
                SimDescription to = s.ReadTo == 0 ? null : SimDescription.Find(s.ReadTo);
                string words = Words(s.ReadTo, s.ReadCause);
                string text = EmotionText.Get(v.Mine ? "LetterAskMine" : to == null ? "LetterAskNobody" : "LetterAskOther", sim.FirstName, writer.FirstName, words, to == null ? "" : to.FirstName);
                string first = EmotionText.Get(v.Mine ? "Letter1" : "Letter4", writer.FirstName), last = EmotionText.Get(v.Mine ? "Letter3" : "Letter6");
                if (!v.Mine && !v.CanGive) return TwoButtonDialog.Show(text, first, last) ? LetterChoice.Comfort : LetterChoice.Secret;
                ThreeButtonDialog.ButtonPressed b = ThreeButtonDialog.Show(text, first, EmotionText.Get(v.Mine ? "Letter2" : "Letter5", to == null ? "" : to.FirstName), last);
                return b == ThreeButtonDialog.ButtonPressed.FirstButton ? v.Mine ? LetterChoice.Talk : LetterChoice.Comfort
                    : b == ThreeButtonDialog.ButtonPressed.SecondButton ? v.Mine ? LetterChoice.Confront : LetterChoice.Give
                    : v.Mine ? LetterChoice.Hide : LetterChoice.Secret;
            }
        }
    }

    // Ramasser les morceaux, les rapprocher et lire. Jamais dans un menu.
    public class ReadLetterAction : Interaction<Sim, Sim>
    {
        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, Sim, ReadLetterAction>
        {
            public readonly ulong Writer;
            public Definition() { }
            public Definition(ulong writer) { Writer = writer; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("LetterRead"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return a == target && Letters.Waits(Writer); }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d == null || !Letters.Waits(d.Writer)) return false;
                StandardEntry();
                try { AloneActs.Play(Actor, Letters.Reading, "Think", "Annoyed"); }
                finally { StandardExit(); }
                if (Actor.HasExitReason(ExitReason.UserCanceled)) return false; // la lettre reste a trouver
                Letters.Read(Actor, d.Writer);
                return true;
            }
            catch (ResetException) { throw; }
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
