using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Deux Sims qui se disputent sans cesse deviennent rivaux : ils s'evitent, et il faut un vrai geste pour faire la paix.
    // La rancune elle-meme reste dans les souvenirs (Memories.cs). Ici, seulement l'etat entre les deux, ecrit chez chacun.
    // Entre parent et enfant, la rancoeur a deja sa place (Family.cs) ; dans un couple, la jalousie et la rupture (Intimacy.cs).
    public static class Feuds
    {
        private const float kPending = 2f;      // heures pour que le geste ait lieu

        private static ulong IdOf(Sim sim) { return sim.SimDescription.SimDescriptionId; }

        // ----- L'etat entre deux Sims -----

        private static Feud Own(SimState s, ulong other)
        {
            return s == null ? null : s.Feuds.Find(delegate(Feud f) { return f.OtherId == other; });
        }

        // Apres un voyage, les deux copies peuvent differer : la plus recente compte.
        private static Feud Find(ulong a, ulong b)
        {
            Feud x = Own(Store.Find(a), b), y = Own(Store.Find(b), a);
            return x == null ? y : y == null || x.Touched >= y.Touched ? x : y;
        }

        private static void Save(SimDescription a, SimDescription b, Feud f)
        {
            f.Touched = EmotionEngine.Now();
            Write(Store.Get(a.SimDescriptionId), b, f);
            Write(Store.Get(b.SimDescriptionId), a, f);
        }

        private static void Write(SimState s, SimDescription other, Feud from)
        {
            Feud f = Own(s, other.SimDescriptionId);
            if (f == null)
            {
                if (s.Feuds.Count >= FeudRules.Max)
                {
                    // Une simple dispute laisse la place a une autre ; une rivalite, jamais.
                    int weakest = -1;
                    for (int i = 0; i < s.Feuds.Count; i++)
                        if (s.Feuds[i].Stage == 0 && (weakest < 0 || s.Feuds[i].Clashes < s.Feuds[weakest].Clashes)) weakest = i;
                    if (weakest < 0) return;
                    s.Feuds.RemoveAt(weakest);
                }
                f = new Feud();
                f.OtherId = other.SimDescriptionId;
                s.Feuds.Add(f);
            }
            f.OtherName = other.FirstName;
            f.Take(from);
        }

        private static void Remove(ulong a, ulong b)
        {
            SimState x = Store.Find(a), y = Store.Find(b);
            if (x != null) x.Feuds.RemoveAll(delegate(Feud f) { return f.OtherId == b; });
            if (y != null) y.Feuds.RemoveAll(delegate(Feud f) { return f.OtherId == a; });
        }

        private static bool Possible(SimDescription a, SimDescription b)
        {
            return Main.kFeuds && !Store.sDisabled && a != null && b != null && a != b && a.IsHuman && b.IsHuman && a.ChildOrAbove && b.ChildOrAbove
                && a.Partner != b && !Family.IsParent(a, b) && !Family.IsParent(b, a);
        }

        public static FeudStage StageOf(SimDescription a, SimDescription b)
        {
            if (!Possible(a, b)) return FeudStage.None;
            Feud f = Find(a.SimDescriptionId, b.SimDescriptionId);
            return f == null ? FeudStage.None : (FeudStage)f.Stage;
        }

        public static bool Rivals(SimDescription a, SimDescription b) { return StageOf(a, b) == FeudStage.Rival; }
        public static bool OnTruce(SimDescription a, SimDescription b) { return StageOf(a, b) == FeudStage.Truce; }

        // Des excuses ordinaires ou un ami commun : la paix sera plus facile a obtenir.
        public static void Soothe(SimDescription a, SimDescription b)
        {
            if (!Rivals(a, b)) return;
            Feud f = Find(a.SimDescriptionId, b.SimDescriptionId);
            f.Eased = Math.Min(30f, f.Eased + 10f);
            Save(a, b, f);
        }

        // Ce que les deux se reprochent, d'apres leurs souvenirs.
        private static float Grudge(ulong holder, ulong other)
        {
            SimState s = Store.Find(holder);
            float total = 0f, now = EmotionEngine.Now();
            if (s != null) foreach (MemoryEntry m in s.Memories) if (m.OtherId == other && Memories.IsBad(m)) total += m.Current(now);
            return total;
        }

        private static void Ease(ulong holder, ulong other, float left)
        {
            SimState s = Store.Find(holder);
            if (s != null) foreach (MemoryEntry m in s.Memories) if (m.OtherId == other && Memories.IsBad(m)) m.Strength *= left;
        }

        private static float Liking(SimDescription a, SimDescription b)
        {
            Relationship r = Relationship.Get(a, b, false);
            return r == null ? 0f : r.LTR.Liking;
        }

        private static void Like(SimDescription a, SimDescription b, float by)
        {
            Relationship r = Relationship.Get(a, b, true);
            if (r != null) r.LTR.UpdateLiking(by);
        }

        private static void Feel(SimDescription d, Emotion e, float weight, float hours, string key, string other)
        {
            if (EmotionEngine.CanFeel(d.CreatedSim)) Feelings.Add(Store.Get(d.SimDescriptionId), e, weight, hours, EmotionText.Get(key, other));
        }

        private static void Tell(SimDescription a, SimDescription b, string key, Emotion icon)
        {
            Sim x = a.CreatedSim, y = b.CreatedSim;
            bool mine = EmotionEngine.CanFeel(x) && x.IsSelectable, theirs = EmotionEngine.CanFeel(y) && y.IsSelectable;
            if (mine) Main.Notify(x, EmotionText.Get(key, a.FirstName, b.FirstName), EmotionStyle.Icon(icon, 2));
            else if (theirs) Main.Notify(y, EmotionText.Get(key, b.FirstName, a.FirstName), EmotionStyle.Icon(icon, 2));
        }

        // ----- Ce qui fait naitre ou casse -----

        // Appele par Memories, une fois le tort note : une dispute, une bagarre ou une trahison.
        public static void Clash(Sim victim, ulong culpritId, float worth)
        {
            if (!Main.kFeuds || culpritId == 0 || !EmotionEngine.CanFeel(victim)) return;
            SimDescription a = victim.SimDescription, b = SimDescription.Find(culpritId);
            if (!Possible(a, b)) return;
            float now = EmotionEngine.Now();
            Feud f = Find(a.SimDescriptionId, culpritId) ?? new Feud();
            FeudStage was = (FeudStage)f.Stage;
            float gap = f.LastClash <= 0f ? 1000f : now - f.LastClash;
            f.Clashes = Math.Min(20f, FeudRules.Count(f.Clashes, worth, gap, ref f.LastWorth));
            f.LastClash = Math.Max(0.01f, now);
            bool start = was == FeudStage.None && FeudRules.Starts(f.Clashes, Grudge(a.SimDescriptionId, culpritId) + Grudge(culpritId, a.SimDescriptionId), Liking(a, b));
            bool broken = was == FeudStage.Truce;
            if (start || broken)
            {
                f.Stage = (int)FeudStage.Rival;
                f.Since = Math.Max(0.01f, now);
                f.Eased = 0f;
                if (broken) f.Broken = Math.Min(3, f.Broken + 1);
            }
            Save(a, b, f);
            if (!start && !broken) return;
            Feel(a, Emotion.Angry, 2.5f, 6f, "FeudLabel", b.FirstName);
            Feel(b, Emotion.Angry, 2.5f, 6f, "FeudLabel", a.FirstName);
            Tell(a, b, broken ? "FeudBroken" : "FeudStart", Emotion.Angry);
            if (start)
            {
                Timeline.Add(a.CreatedSim, "LifeRival", b.FirstName, b.SimDescriptionId);
                Timeline.Add(b.CreatedSim, "LifeRival", a.FirstName, a.SimDescriptionId);
            }
            Like(a, b, -10f);
        }

        private static void Pause(SimDescription a, SimDescription b)
        {
            Feud f = Find(a.SimDescriptionId, b.SimDescriptionId);
            if (f == null) return;
            f.Stage = (int)FeudStage.Truce;
            f.Since = Math.Max(0.01f, EmotionEngine.Now());
            f.Clashes = 0f;
            Save(a, b, f);
            Like(a, b, 5f);
        }

        private static void Peace(SimDescription a, SimDescription b, bool gesture)
        {
            Remove(a.SimDescriptionId, b.SimDescriptionId);
            float w = gesture ? 3f : 2f;
            Feel(a, Emotion.Relieved, w, 12f, "FeudPeaceLabel", b.FirstName);
            Feel(b, Emotion.Relieved, w, 12f, "FeudPeaceLabel", a.FirstName);
            Timeline.Add(a.CreatedSim, "LifeMended", b.FirstName, b.SimDescriptionId);
            Timeline.Add(b.CreatedSim, "LifeMended", a.FirstName, a.SimDescriptionId);
            if (!gesture) Tell(a, b, "FeudOver", Emotion.Relieved);
            Like(a, b, FeudRules.PeaceLiking(Liking(a, b)));
        }

        // Une fois par jour et par Sim. La paire n'est traitee que du cote qui a le plus petit numero.
        public static void Daily(ulong id, SimState s, float now)
        {
            if (!Main.kFeuds || s.Feuds.Count == 0) return;
            SimDescription a = SimDescription.Find(id);
            foreach (Feud own in new List<Feud>(s.Feuds))
            {
                SimDescription b = SimDescription.Find(own.OtherId);
                if (own.OtherId == id || b != null && b.IsDead || b == null && Store.Find(own.OtherId) == null) { Remove(id, own.OtherId); continue; }
                if (a == null || b == null) continue; // en voyage
                if (!Possible(a, b)) { Remove(id, own.OtherId); continue; } // en couple depuis
                Feud f = Find(id, own.OtherId);
                if (Own(Store.Find(own.OtherId), id) != null && id > own.OtherId) continue;
                if (f.Stage == (int)FeudStage.None)
                {
                    f.Clashes = FeudRules.Fade(f.Clashes);
                    if (f.Clashes <= 0f) Remove(id, own.OtherId); else Save(a, b, f);
                }
                else if (f.Stage == (int)FeudStage.Truce)
                {
                    if (now - f.Since >= FeudRules.TruceDays * 24f) Peace(a, b, false);
                }
                else if (now - f.LastClash >= 240f && !Played(a) && !Played(b) && RandomUtil.RandomChance(8f)) Peace(a, b, false); // hors champ, la ville finit par passer a autre chose
            }
        }

        private static bool Played(SimDescription d) { return d.Household != null && d.Household == Household.ActiveHousehold; }

        // ----- Ce que chacun ressent -----

        public static void AddContributions(Sim sim, SimState s, List<Contribution> list)
        {
            if (!Main.kFeuds || s.Feuds.Count == 0) return;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                Feud f = Own(s, IdOf(other));
                if (f == null || f.Stage == 0) continue;
                FeudStage stage = StageOf(sim.SimDescription, other.SimDescription);
                if (stage == FeudStage.Rival)
                    list.Add(new Contribution(EmotionText.Get("FeudLabel", other.FirstName), Hot(sim) ? Emotion.Angry : Emotion.Tense, 1.7f, false));
                else if (stage == FeudStage.Truce) list.Add(new Contribution(EmotionText.Get("FeudTruceLabel", other.FirstName), Emotion.Tense, 0.7f, false));
            }
        }

        private static bool Hot(Sim sim) { return Tastes.Any(sim.TraitManager, TraitNames.HotHeaded, TraitNames.MeanSpirited, TraitNames.Grumpy); }

        private static float Nature(Sim sim)
        {
            float n = 0f;
            if (Tastes.Any(sim.TraitManager, TraitNames.Good, TraitNames.Friendly)) n += 15f;
            if (Hot(sim)) n -= 15f;
            return n;
        }

        // ----- Interactions -----

        public static List<FeudRule> Find(Sim actor, Sim target)
        {
            List<FeudRule> all = new List<FeudRule>();
            if (!Main.kFeuds || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target) || target.IsSleeping) return all;
            FeudStage stage = StageOf(actor.SimDescription, target.SimDescription);
            if (stage == FeudStage.None) return all;
            Feud mine = Own(Store.Find(IdOf(actor)), IdOf(target));
            float now = EmotionEngine.Now();
            bool ready = mine == null || mine.LastTry <= 0f || now - mine.LastTry >= FeudRules.Retry;
            foreach (FeudRule r in FeudRules.All)
            {
                if (r.When != stage || !ready) continue;
                if (r.Id == FeudRules.Taunt && !(actor.SimDescription.TeenOrAbove && target.SimDescription.TeenOrAbove)) continue;
                if (r.Id == FeudRules.Gift && !(actor.SimDescription.YoungAdultOrAbove && actor.Household != null && actor.FamilyFunds >= Main.kPeaceGiftCost)) continue;
                all.Add(r);
            }
            return all;
        }

        public static bool Push(Sim actor, Sim target, int id, bool alone)
        {
            FeudRule rule = Find(actor, target).Find(delegate(FeudRule r) { return r.Id == id; });
            if (rule == null) return false;
            SimState s = Store.Get(IdOf(actor));
            foreach (string social in rule.Socials)
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(alone ? InteractionPriorityLevel.Autonomous : InteractionPriorityLevel.UserDirected), alone, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.MoveSocial = s.TalkSocial = s.TasteSocial = s.FamilySocial = s.ReadSocial = null; // un seul geste du mod a la fois
                s.FeudSocial = social;
                s.FeudTarget = IdOf(target);
                s.FeudRule = id;
                s.FeudUntil = EmotionEngine.Now() + kPending;
                return true;
            }
            if (!alone) Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
            return false;
        }

        public static bool Pending(SimState s, ulong target, string social)
        {
            return s != null && !string.IsNullOrEmpty(s.FeudSocial) && s.FeudSocial == social && s.FeudTarget == target && EmotionEngine.Now() <= s.FeudUntil;
        }

        // Le geste a eu lieu. Faux si ce n'est pas le notre.
        public static bool OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (!Pending(s, IdOf(target), social)) return false;
            s.FeudSocial = null;
            FeudRule rule = FeudRules.Of(s.FeudRule);
            if (rule == null || StageOf(actor.SimDescription, target.SimDescription) != rule.When) return false; // tout a pu changer entre-temps
            Apply(actor, target, rule, rule.Id == FeudRules.Taunt || accepted && RandomUtil.RandomChance(FeudRules.Chance(rule, View(actor, target))));
            return true;
        }

        private static FeudView View(Sim actor, Sim target)
        {
            Feud f = Find(IdOf(actor), IdOf(target));
            SimState o = Store.Find(IdOf(target));
            FeudView v = new FeudView();
            v.Liking = Liking(actor.SimDescription, target.SimDescription);
            v.Grudge = Grudge(IdOf(target), IdOf(actor));
            v.QuietDays = (EmotionEngine.Now() - f.LastClash) / 24f;
            v.Eased = f.Eased;
            v.Broken = f.Broken;
            v.Nature = Nature(target);
            v.Mood = o == null || o.Level == 0 ? Emotion.Fine : Emotions.Base((Emotion)o.Emotion);
            return v;
        }

        public static void Apply(Sim actor, Sim target, FeudRule r, bool well)
        {
            SimDescription a = actor.SimDescription, b = target.SimDescription;
            SimState s = Store.Get(a.SimDescriptionId), o = Store.Get(b.SimDescriptionId);
            Feud f = Find(a.SimDescriptionId, b.SimDescriptionId);
            if (f == null) return;
            Save(a, b, f);
            Feud mine = Own(s, b.SimDescriptionId);
            if (mine != null) mine.LastTry = Math.Max(0.01f, EmotionEngine.Now());
            if (r.Id == FeudRules.Gift && actor.Household != null) actor.Household.ModifyFamilyFunds(-Main.kPeaceGiftCost);
            if (actor.IsSelectable || target.IsSelectable)
                Main.Notify(actor, EmotionText.Get((well ? "FeudGood" : "FeudBad") + r.Id, actor.FirstName, target.FirstName),
                    EmotionStyle.Icon(r.Id == FeudRules.Taunt ? Emotion.Angry : well ? Emotion.Relieved : Emotion.Embarrassed, 1));
            if (r.Id == FeudRules.Taunt)
            {
                // Le geste mechant du jeu laisse deja une dispute : ne rien compter de plus.
                Drama.AddPressure(s, -20f);
                Feelings.Add(o, Emotion.Angry, 2.2f, 4f, EmotionText.Get("FeudLabel", actor.FirstName));
                return;
            }
            if (!well)
            {
                Feelings.Add(s, Emotion.Embarrassed, 2f, 4f, EmotionText.Get("FeudLabel", target.FirstName));
                return;
            }
            Ease(a.SimDescriptionId, b.SimDescriptionId, r.Ease);
            Ease(b.SimDescriptionId, a.SimDescriptionId, r.Ease);
            Echoes.Ease(s, target.FirstName);
            if (r.Id == FeudRules.Bury)
            {
                HomeMood.Change(actor, 8f);
                Peace(a, b, true);
            }
            else Pause(a, b);
        }

        // ----- D'eux-memes -----

        // Un rival dans la piece : le provoquer, tenter la paix, ou s'en aller.
        public static bool Spontaneous(Sim sim, SimState s, float now)
        {
            if (!Main.kFeuds || s.Feuds.Count == 0) return false;
            foreach (Sim other in Drama.RoomMates(sim))
            {
                Feud f = other.IsSleeping ? null : Own(s, IdOf(other));
                if (f == null || f.Stage == 0) continue;
                FeudStage stage = StageOf(sim.SimDescription, other.SimDescription);
                float quiet = now - f.LastClash;
                if (stage == FeudStage.Truce) return now - f.Since >= 24f && !Hot(sim) && RandomUtil.RandomChance(20f) && Push(sim, other, FeudRules.Bury, true);
                if (stage != FeudStage.Rival) continue;
                Emotion mood = s.Level == 0 ? Emotion.Fine : Emotions.Base((Emotion)s.Emotion);
                if ((Hot(sim) || mood == Emotion.Angry) && RandomUtil.RandomChance(20f)) return Push(sim, other, FeudRules.Taunt, true);
                bool gentle = mood == Emotion.Guilty || Tastes.Any(sim.TraitManager, TraitNames.Good, TraitNames.Friendly);
                if (gentle && quiet >= 48f && RandomUtil.RandomChance(20f)) return Push(sim, other, mood == Emotion.Guilty ? FeudRules.Sorry : FeudRules.Offer, true);
                return RandomUtil.RandomChance(60f) && Leave(sim);
            }
            return false;
        }

        // Les pieces voisines ou aucun rival ne se trouve. 0 : dehors, trop vague pour s'y rendre.
        public static int[] Exits(Sim sim)
        {
            List<int> rooms = new List<int>();
            if (sim.LotCurrent == null || sim.LotCurrent.IsWorldLot || sim.RoomId == 0) return rooms.ToArray();
            foreach (Door door in sim.LotCurrent.GetObjectsInRoom<Door>(sim.RoomId))
            {
                int room = door.GetAdjoiningRoom(sim.RoomId);
                if (room != 0 && room != sim.RoomId && !rooms.Contains(room)) rooms.Add(room);
            }
            if (rooms.Count == 0) return rooms.ToArray();
            foreach (Sim other in sim.LotCurrent.GetSims())
                if (other != null && other != sim && rooms.Contains(other.RoomId) && Rivals(sim.SimDescription, other.SimDescription)) rooms.Remove(other.RoomId);
            return rooms.ToArray();
        }

        private static bool Leave(Sim sim)
        {
            if (Exits(sim).Length == 0) return false;
            InteractionInstance i = FeudLeaveAction.Singleton.CreateInstance(sim, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }

        // ----- Fenetre de l'etat -----

        public static string Journal(Sim sim, SimState s)
        {
            if (!Main.kFeuds) return "";
            StringBuilder sb = new StringBuilder();
            foreach (Feud f in s.Feuds)
            {
                FeudStage stage = StageOf(sim.SimDescription, SimDescription.Find(f.OtherId));
                if (stage != FeudStage.None) sb.Append("\n- ").Append(EmotionText.Get(stage == FeudStage.Rival ? "FeudNow" : "FeudTruceNow", f.OtherName));
            }
            return sb.Length == 0 ? "" : "\n" + sb;
        }
    }

    public class FeudAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, FeudAction>
        {
            public readonly int Id;
            private readonly string mMenu = "", mName = "";

            public Definition() { }
            private Definition(int id, string menu, string name) { Id = id; mMenu = menu; mName = name; }

            // Au clic : rien si ces deux Sims ne sont pas rivaux. Range dans Amical ou Mechant, comme les actions d'humeur.
            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                foreach (FeudRule r in Feuds.Find(a, target))
                    results.Add(new InteractionObjectPair(new Definition(r.Id, EmotionMenu.Category(r.Menu) ?? "", EmotionText.Get("Feud" + r.Id, target.FirstName, Main.kPeaceGiftCost.ToString())), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return mMenu.Length == 0 ? new string[0] : new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return mName; }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && Id > 0 && Feuds.Find(a, target).Exists(delegate(FeudRule r) { return r.Id == Id; }); }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) Feuds.Push(Actor, Target, d.Id, false);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    // Quitter la piece parce qu'un rival s'y trouve. Jamais dans un menu : le Sim le fait de lui-meme.
    public class FeudLeaveAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, Sim, FeudLeaveAction>
        {
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("FeudLeave"); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return a == target && !Store.sDisabled; }
        }

        public override bool Run()
        {
            try
            {
                int[] rooms = Feuds.Exits(Actor);
                return rooms.Length > 0 && Actor.Wander(1f, 20f, RouteDistancePreference.PreferNearestToRouteOrigin, rooms, false);
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
