using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    public enum TalkMode { None = -1, Mend = 0, Reproach, Confide, Recall, Tell }

    // Interactions sociales propres a chaque souvenir. Le geste vient du jeu, l'effet vient du mod, comme dans Moves.
    // Rien n'attend et rien ne bloque : l'effet est applique a la minute suivante (Later), quand le geste a eu lieu.
    public static class MemoryTalks
    {
        private const float kPending = 2f;       // heures pour que le geste ait lieu
        private const int kMaxTimes = 3;         // un sujet douloureux ne se rouvre pas sans fin
        private const float kRecallHours = 10f;  // entre deux souvenirs qui reviennent d'eux-memes
        private const float kCloseFriend = 30f;
        private const float kKnown = 10f;        // on ne raconte pas ses histoires a un inconnu

        public class Choice
        {
            public MemoryEntry Memory;
            public bool Direct;                  // avec le Sim du souvenir, sinon avec un proche
            public TalkMode Mode;
        }

        // Un souvenir ajoute par un autre mod : sa nature decide, si ce mod donne la phrase du menu.
        private static TalkMode ModeOf(MemoryEntry m, bool direct)
        {
            if (!CustomMemories.IsCustom(m.Kind)) return direct ? DirectMode(m.Kind) : CloseMode(m.Kind);
            CustomMemory c = CustomMemories.Find(m.Key);
            if (c == null || (direct ? c.TalkWith : c.TalkAbout) == null) return TalkMode.None;
            return c.Nature == MemoryNature.Good ? TalkMode.Recall : direct && c.Nature == MemoryNature.Grudge ? TalkMode.Reproach : TalkMode.Confide;
        }

        // Avec le Sim concerne.
        public static TalkMode DirectMode(int kind)
        {
            switch (kind)
            {
                case (int)MemoryKind.Dispute:
                case (int)MemoryKind.Fight:
                case MemoryBook.Quarrel:
                case MemoryBook.Burst: return TalkMode.Mend;
                case (int)MemoryKind.Betrayal:
                case (int)MemoryKind.FamilyGrudge: return TalkMode.Reproach;
                case (int)MemoryKind.FirstKiss:
                case (int)MemoryKind.Marriage:
                case (int)MemoryKind.FirstNight:
                case (int)MemoryKind.FamilyMarriage:
                case (int)MemoryKind.FamilyBirth:
                case (int)MemoryKind.FamilyGraduate: return TalkMode.Recall;
                case (int)MemoryKind.FamilyFired: return TalkMode.Confide;
            }
            return TalkMode.None;
        }

        // Avec un proche.
        public static TalkMode CloseMode(int kind)
        {
            switch (kind)
            {
                case (int)MemoryKind.Betrayal:
                case (int)MemoryKind.Death:
                case (int)MemoryKind.Fired:
                case (int)MemoryKind.FamilyFired:
                case MemoryBook.Strong:
                case MemoryBook.Trait: return TalkMode.Confide;
                case (int)MemoryKind.Birth:
                case (int)MemoryKind.GrewUp:
                case (int)MemoryKind.Graduated:
                case (int)MemoryKind.Promoted:
                case (int)MemoryKind.FamilyMarriage:
                case (int)MemoryKind.FamilyBirth:
                case (int)MemoryKind.FamilyGraduate:
                case MemoryBook.Work: return TalkMode.Recall;
            }
            return TalkMode.None;
        }

        // Force de l'histoire racontee a un tiers, comme une rumeur ; 0 = pas une histoire a raconter.
        public static float StoryOf(int kind)
        {
            switch (kind)
            {
                case (int)MemoryKind.Betrayal: return 9f;
                case (int)MemoryKind.Fight: return 6f;
                case (int)MemoryKind.Dispute: return 4f;
                case MemoryBook.Quarrel: return 3f; // sa propre version
            }
            return 0f;
        }

        // L'histoire telle que ce Sim la raconte : l'autre est toujours en tort.
        private static RumorEntry Story(Sim actor, MemoryEntry m)
        {
            RumorEntry r = new RumorEntry();
            r.Kind = (int)(m.Kind == (int)MemoryKind.Betrayal ? RumorKind.Betrayal : m.Kind == (int)MemoryKind.Fight ? RumorKind.Fight : RumorKind.Dispute);
            r.CulpritId = m.OtherId;
            r.CulpritName = m.OtherName;
            r.VictimId = actor.SimDescription.SimDescriptionId;
            r.VictimName = actor.FirstName;
            r.Strength = StoryOf(m.Kind);
            r.Hour = m.Hour;
            r.Hops = 1;
            return r;
        }

        private static bool CanTell(Sim actor, Sim target, MemoryEntry m)
        {
            return Main.kRumors && m.OtherId != 0 && StoryOf(m.Kind) > 0f && Rumors.Known(Store.Get(target.SimDescription.SimDescriptionId), Story(actor, m)) == null;
        }

        public static string NameOf(Choice c)
        {
            CustomMemory custom = CustomMemories.Find(c.Memory.Key);
            if (custom != null) return EmotionText.Fill(c.Direct ? custom.TalkWith : custom.TalkAbout, EmotionText.Other(c.Memory));
            return EmotionText.Get((c.Mode == TalkMode.Tell ? "TalkR" : c.Direct ? "TalkD" : "TalkC") + c.Memory.Kind, string.IsNullOrEmpty(c.Memory.OtherName) ? EmotionText.Get("SomeoneClose") : c.Memory.OtherName);
        }

        // Memes regles d'age que le reste du mod.
        private static bool Suitable(MemoryEntry m, Sim actor, Sim target)
        {
            if (CustomMemories.IsCustom(m.Kind)) return CustomMemories.Suitable((Emotion)m.Emotion, actor, target, m.OtherId == target.SimDescription.SimDescriptionId);
            switch (m.Kind)
            {
                case (int)MemoryKind.FirstNight: return Intimacy.Compatible(actor, target);
                case (int)MemoryKind.FirstKiss:
                case (int)MemoryKind.Marriage:
                case (int)MemoryKind.Betrayal:
                    // Entre eux deux, il faut encore que le jeu permette la romance : l'un a pu grandir avant l'autre.
                    if (m.OtherId == target.SimDescription.SimDescriptionId && !actor.SimDescription.CanHaveRomanceWith(target.SimDescription)) return false;
                    return actor.SimDescription.TeenOrAbove && target.SimDescription.TeenOrAbove;
            }
            return true;
        }

        private static float Liking(Sim a, Sim b)
        {
            if (a == null || b == null || a.SimDescription == null || b.SimDescription == null) return 0f;
            Relationship r = Relationship.Get(a, b, false);
            return r == null ? 0f : r.LTR.Liking;
        }

        private static bool Rested(MemoryEntry m, TalkMode mode, float now)
        {
            if (mode == TalkMode.Tell) return m.Told < kMaxTimes && (m.LastTold <= 0f || now - m.LastTold >= 4f);
            if (mode != TalkMode.Recall && m.Talks >= kMaxTimes) return false;
            return m.LastTalk <= 0f || now - m.LastTalk >= (mode == TalkMode.Recall ? 72f : 24f);
        }

        // Ce que ces deux Sims peuvent se dire, le plus grave d'abord : une seule entree par facon d'en parler.
        public static List<Choice> Find(Sim actor, Sim target) { return Find(actor, target, actor == target ? 0f : Liking(actor, target)); }

        public static List<Choice> Find(Sim actor, Sim target, float liking)
        {
            List<Choice> all = new List<Choice>();
            if (Main.kMemoryTalks <= 0 || Store.sDisabled || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target) || target.IsSleeping) return all;
            SimState s = Store.Find(actor.SimDescription.SimDescriptionId);
            if (s == null) return all;
            float now = EmotionEngine.Now();
            bool home = actor.Household != null && actor.Household == target.Household, known = home || liking >= kKnown;
            bool close = home || liking >= kCloseFriend;
            List<MemoryEntry> memories = new List<MemoryEntry>(s.Memories);
            memories.AddRange(s.Moments);
            foreach (MemoryEntry m in memories)
            {
                if (!Suitable(m, actor, target)) continue;
                bool direct = m.OtherId != 0 && m.OtherId == target.SimDescription.SimDescriptionId;
                Offer(all, m, direct, direct || close ? ModeOf(m, direct) : TalkMode.None, now);
                if (!direct && known && CanTell(actor, target, m)) Offer(all, m, false, TalkMode.Tell, now);
            }
            all.Sort(delegate(Choice a, Choice b) { return Weighs(b.Memory, a.Memory); });
            if (all.Count > Main.kMemoryTalks) all.RemoveRange(Main.kMemoryTalks, all.Count - Main.kMemoryTalks);
            return all;
        }

        private static void Offer(List<Choice> all, MemoryEntry m, bool direct, TalkMode mode, float now)
        {
            if (mode == TalkMode.None || !Rested(m, mode, now)) return;
            Choice c = new Choice();
            c.Memory = m; c.Direct = direct; c.Mode = mode;
            int same = all.FindIndex(delegate(Choice x) { return x.Mode == mode; });
            if (same < 0) all.Add(c);
            else if (Weighs(m, all[same].Memory) > 0) all[same] = c;
        }

        private static int Weighs(MemoryEntry a, MemoryEntry b)
        {
            int gap = MemoryBook.Gravity(a.Kind) - MemoryBook.Gravity(b.Kind);
            return gap != 0 ? gap : a.Hour.CompareTo(b.Hour);
        }

        // Gestes du jeu a essayer dans l'ordre.
        public static string[] Socials(TalkMode mode, bool partners)
        {
            switch (mode)
            {
                case TalkMode.Mend: return new string[] { "Apologize", "Chat" };
                case TalkMode.Reproach: return new string[] { "Argue", "Chat" };
                case TalkMode.Tell: return new string[] { "Gossip", "Chat" };
                case TalkMode.Confide: return new string[] { "Reveal Secret", "Chat" };
            }
            return partners ? new string[] { "Gaze Into Eyes", "Friendly Hug", "Chat" } : new string[] { "Friendly Hug", "Chat" };
        }

        // Comme dans Les Sims 2 : un souvenir revient de lui-meme. Le Sim en parle a quelqu'un de la piece, ou y repense seul.
        public static bool Spontaneous(Sim sim, SimState s, float now)
        {
            if (Main.kMemoryRecall <= 0f || s.Memories.Count == 0 && s.Moments.Count == 0) return false;
            if (now - s.LastRecall < kRecallHours && now >= s.LastRecall) return false;
            if (s.TalkSocial != null && now <= s.TalkUntil || !RandomUtil.RandomChance(Main.kMemoryRecall)) return false;
            s.LastRecall = now;
            if (RandomUtil.RandomChance(60f))
            {
                List<Sim> near = new List<Sim>();
                foreach (Sim other in Drama.RoomMates(sim)) if (Relationship.Get(sim, other, false) != null && !Feuds.Rivals(sim.SimDescription, other.SimDescription)) near.Add(other);
                if (near.Count > 0)
                {
                    Sim target = RandomUtil.GetRandomObjectFromList(near);
                    List<Choice> all = Find(sim, target);
                    if (all.Count > 0)
                    {
                        Choice c = RandomUtil.GetRandomObjectFromList(all);
                        if (Push(sim, target, c.Memory.Kind, c.Memory.Hour, c.Mode, true)) return true;
                    }
                }
            }
            Think(sim, s, now);
            return false; // penser n'occupe pas le Sim
        }

        public static bool Think(Sim sim, SimState s, float now)
        {
            List<MemoryEntry> alive = s.Memories.FindAll(delegate(MemoryEntry x) { return x.Current(now) >= 2f && now - x.Hour >= 12f && Memories.Fits(sim, x); });
            if (alive.Count == 0) return false;
            MemoryEntry m = RandomUtil.GetRandomObjectFromList(alive);
            Feelings.Add(s, Echoes.Felt(sim, m, now), 1.5f, 3f, EmotionText.Get("RecallLabel", EmotionText.Memory(m)));
            SimDescription d = m.OtherId == 0 ? null : SimDescription.Find(m.OtherId);
            Sim about = d == null ? null : d.CreatedSim;
            // La bulle du jeu, avec le visage du Sim auquel il pense : rien n'est garde.
            if (about != null && sim.ThoughtBalloonManager != null) sim.ThoughtBalloonManager.ShowBalloon(new ThoughtBalloonManager.BalloonData(about.GetThoughtBalloonThumbnailKey()));
            return true;
        }

        public static void Push(Sim actor, Sim target, int kind, float hour, TalkMode mode) { Push(actor, target, kind, hour, mode, false); }

        private static bool Push(Sim actor, Sim target, int kind, float hour, TalkMode mode, bool alone)
        {
            Choice c = Find(actor, target).Find(delegate(Choice x) { return x.Memory.Kind == kind && x.Memory.Hour == hour && x.Mode == mode; });
            if (c == null) return false;
            SimState s = Store.Get(actor.SimDescription.SimDescriptionId);
            foreach (string social in Socials(c.Mode, actor.SimDescription.Partner == target.SimDescription))
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(alone ? InteractionPriorityLevel.Autonomous : InteractionPriorityLevel.UserDirected), alone, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.MoveSocial = s.TasteSocial = s.FamilySocial = s.FeudSocial = s.ReadSocial = null; // un seul geste du mod a la fois
                s.TalkSocial = social;
                s.TalkTarget = target.SimDescription.SimDescriptionId;
                s.TalkKind = kind;
                s.TalkMode = (int)mode;
                s.TalkHour = hour;
                s.TalkUntil = EmotionEngine.Now() + kPending;
                return true;
            }
            if (!alone) Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
            return false;
        }

        // Ce geste est-il le notre ? Les excuses ordinaires ne doivent pas s'ajouter aux notres.
        public static bool IsTalk(SimState s, ulong target, string social)
        {
            return s != null && !string.IsNullOrEmpty(s.TalkSocial) && s.TalkSocial == social && s.TalkTarget == target && EmotionEngine.Now() <= s.TalkUntil;
        }

        // Le geste a eu lieu. Faux si ce n'est pas le notre.
        public static bool OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (!IsTalk(s, target.SimDescription.SimDescriptionId, social)) return false;
            s.TalkSocial = null;
            Choice c = Find(actor, target).Find(delegate(Choice x) { return x.Memory.Kind == s.TalkKind && x.Memory.Hour == s.TalkHour && (int)x.Mode == s.TalkMode; });
            if (c == null) return false;
            bool well = accepted && RandomUtil.RandomChance(c.Mode == TalkMode.Tell ? SideChance(Liking(actor, target), LikingOf(target, c.Memory.OtherId))
                : Chance(c.Mode, Liking(actor, target), Grudge(target, actor)));
            Effect(actor, s, target, c, well);
            return true;
        }

        private static float Grudge(Sim holder, Sim against)
        {
            SimState o = Store.Find(holder.SimDescription.SimDescriptionId);
            float total = 0f, now = EmotionEngine.Now();
            if (o != null) foreach (MemoryEntry m in o.Memories) if (Memories.IsBad(m) && m.OtherId == against.SimDescription.SimDescriptionId) total += m.Current(now);
            return Math.Min(10f, total);
        }

        // Chances que l'autre reponde bien : l'amitie aide, la rancune freine les excuses.
        private static float LikingOf(Sim sim, ulong other)
        {
            SimDescription d = SimDescription.Find(other);
            Relationship r = d == null ? null : Relationship.Get(sim.SimDescription, d, false);
            return r == null ? 0f : r.LTR.Liking;
        }

        // Prendre parti : celui des deux que l'on prefere a le plus de chances.
        public static float SideChance(float speaker, float absent) { return Math.Max(10f, Math.Min(95f, 50f + (speaker - absent) * 0.45f)); }

        public static float Chance(TalkMode mode, float liking, float grudge)
        {
            float c = mode == TalkMode.Mend ? 50f + liking * 0.4f - grudge * 4f
                : mode == TalkMode.Reproach ? 50f + liking * 0.3f
                : mode == TalkMode.Confide ? 65f + liking * 0.35f
                : 55f + liking * 0.45f;
            return Math.Max(10f, Math.Min(95f, c));
        }

        // Donne le changement de la relation.
        public static float Effect(Sim actor, SimState s, Sim target, Choice c, bool well)
        {
            SimState o = Store.Get(target.SimDescription.SimDescriptionId);
            Relationship rel = Relationship.Get(actor, target, true);
            MemoryEntry m = c.Memory;
            if (c.Mode == TalkMode.Tell) { m.LastTold = EmotionEngine.Now(); m.Told++; }
            else { m.LastTalk = EmotionEngine.Now(); m.Talks++; }
            string label = EmotionText.Get("TalkLabel", target.FirstName), back = EmotionText.Get("TalkLabel", actor.FirstName);
            Emotion shown = Emotion.Happy;
            float liking = 0f;
            switch (c.Mode)
            {
                case TalkMode.Mend:
                    if (well)
                    {
                        Ease(s, target);
                        Ease(o, actor);
                        Drama.AddPressure(s, -15f);
                        Feelings.Add(s, Emotion.Happy, 2f, 4f, label);
                        liking = 8f;
                    }
                    else
                    {
                        Feelings.Add(s, shown = Emotion.Embarrassed, 2.5f, 4f, label);
                        Feelings.Add(o, Emotion.Angry, 2f, 3f, back);
                        liking = -4f;
                    }
                    break;
                case TalkMode.Reproach:
                    if (well)
                    {
                        m.Strength *= 0.6f;
                        Drama.AddPressure(s, -25f);
                        Feelings.Add(o, Emotion.Embarrassed, 3f, 6f, back);
                        shown = Emotion.Confident;
                        liking = 4f;
                    }
                    else
                    {
                        Drama.AddPressure(s, -10f);
                        Feelings.Add(s, shown = Emotion.Angry, 3f, 5f, label);
                        liking = -8f;
                    }
                    break;
                case TalkMode.Confide:
                    if (well)
                    {
                        if (Memories.IsPainful(m)) m.Strength *= 0.85f;
                        if (s.Level > 0 && (Emotion)s.Emotion == (Emotion)m.Emotion && m.Kind != MemoryBook.Trait) ActionEffects.Calm(s, 0.5f, 6f);
                        Drama.AddPressure(s, -20f);
                        if (m.Kind == (int)MemoryKind.Death) Grief.Help(s, m.OtherId, 12f);
                        if (m.Kind == (int)MemoryKind.Death) Feelings.Add(o, Emotion.Sad, 1.5f, 3f, back);
                        if (m.Kind == (int)MemoryKind.FamilyFired && c.Direct) Feelings.Add(o, Emotion.Happy, 2.5f, 5f, back); // il se sent soutenu
                        liking = 6f;
                    }
                    else
                    {
                        Feelings.Add(s, shown = Emotion.Sad, 2f, 4f, label);
                        liking = -2f;
                    }
                    break;
                case TalkMode.Tell:
                    if (well)
                    {
                        // Il y croit : son opinion de l'absent baisse, et il pourra repeter l'histoire.
                        Rumors.Learn(target, Story(actor, m), false);
                        Drama.AddPressure(s, -15f);
                        Feelings.Add(s, shown = Emotion.Confident, 2f, 4f, label);
                        liking = 5f;
                    }
                    else
                    {
                        Feelings.Add(s, shown = Emotion.Angry, 2f, 3f, label);
                        liking = -5f;
                    }
                    break;
                default:
                    if (well)
                    {
                        shown = m.Kind == MemoryBook.Work ? Emotion.Inspired : (Emotion)m.Emotion;
                        if (EmotionResolver.Public(shown) != shown && !(Intimacy.Adult(actor) && Intimacy.Adult(target))) shown = Emotion.Happy;
                        Feelings.Add(s, shown, 2.5f, 5f, label);
                        Feelings.Add(o, shown, 2.5f, 5f, back);
                        liking = 6f;
                    }
                    else
                    {
                        Feelings.Add(s, shown = Emotion.Embarrassed, 2.5f, 4f, label);
                        liking = -2f;
                    }
                    break;
            }
            if (rel != null) rel.LTR.UpdateLiking(liking);
            if (actor.IsSelectable || target.IsSelectable) Main.Notify(actor, EmotionText.Get((well ? "TalkGood" : "TalkBad") + (int)c.Mode, actor.FirstName, target.FirstName, m.OtherName), EmotionStyle.Icon(shown, 1));
            return liking;
        }

        // Une dispute se pardonne vite, une bagarre un peu moins. Une trahison ne s'efface pas avec ces excuses-la.
        private static void Ease(SimState holder, Sim about)
        {
            foreach (MemoryEntry m in holder.Memories)
            {
                if (m.OtherId != about.SimDescription.SimDescriptionId) continue;
                if (m.Kind == (int)MemoryKind.Dispute) m.Strength *= 0.3f;
                else if (m.Kind == (int)MemoryKind.Fight) m.Strength *= 0.6f;
            }
        }

        // Les moments qui n'existent que dans le livre : gardes un temps pour pouvoir en parler.
        public static void Keep(Sim sim, int kind, Emotion e, ulong otherId, string otherName)
        {
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            s.Moments.RemoveAll(delegate(MemoryEntry x) { return now - x.Hour > 24f * 14f; });
            MemoryEntry m = new MemoryEntry();
            m.Kind = kind; m.OtherId = otherId; m.OtherName = otherName; m.Emotion = (int)e; m.Hour = now; m.Strength = 5f; m.Booked = true;
            s.Moments.Add(m);
            if (s.Moments.Count > 6) s.Moments.RemoveAt(0);
        }
    }

    public class MemoryTalkAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, MemoryTalkAction>
        {
            public readonly int Kind = -1;
            public readonly float Hour;
            public readonly TalkMode Mode = TalkMode.None;
            private readonly string mName = "";

            public Definition() { }
            private Definition(MemoryTalks.Choice c) { Kind = c.Memory.Kind; Hour = c.Memory.Hour; Mode = c.Mode; mName = MemoryTalks.NameOf(c); }

            // Au clic : rien si ces deux Sims n'ont pas de souvenir a partager.
            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                foreach (MemoryTalks.Choice c in MemoryTalks.Find(a, target)) results.Add(new InteractionObjectPair(new Definition(c), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("Memories") + "..." }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return mName; }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && a != target && Kind >= 0; }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) MemoryTalks.Push(Actor, Target, d.Kind, d.Hour, d.Mode);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }
}
