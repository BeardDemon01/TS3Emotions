using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.RabbitHoles;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Interactions propres a une emotion. Les regles sont dans MoveCore.cs. Le geste vient du jeu, l'effet vient du mod.
    public static class Moves
    {
        // Socials du jeu a essayer dans l'ordre ; null = pas d'interaction pour cette emotion.
        // Une liste par emotion de base, construite au premier appel : elles ne changent jamais.
        private static readonly string[][] sSocials = new string[EmotionResolver.Count][];

        public static string[] Socials(Emotion e)
        {
            int i = (int)Emotions.Base(e);
            if (i < 1 || i >= sSocials.Length) return null;
            return sSocials[i] != null ? sSocials[i] : sSocials[i] = Build((Emotion)i);
        }

        private static string[] Build(Emotion e)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Angry: return new string[] { "Yell At", "Argue" };
                case Emotion.Jealous: return new string[] { "Argue", "Chat" };
                case Emotion.Sad:
                case Emotion.Scared: return new string[] { "Friendly Hug", "Reveal Secret", "Chat" };
                case Emotion.Embarrassed:
                case Emotion.Tense: return new string[] { "Reveal Secret", "Chat" };
                case Emotion.Playful: return new string[] { "Tell Inside Joke", "Tell Joke" };
                case Emotion.Confident: return new string[] { "Compliment", "Chat" };
                case Emotion.Happy: return new string[] { "Friendly Hug", "Chat" };
                case Emotion.Energized: return new string[] { "Cheer Up", "Chat" };
                case Emotion.Inspired: return new string[] { "Chat" };
                case Emotion.Flirty: return new string[] { "Flirt", "Compliment Appearance" };
                case Emotion.Desire:
                case Emotion.Craving: return new string[] { "Whisper in Ear", "Confess Attraction", "Flirt" };
                case Emotion.InLove: return new string[] { "Gaze Into Eyes", "Confess Attraction", "Flirt" };
                case Emotion.Fulfilled: return new string[] { "Cuddle", "Friendly Hug" };
                case Emotion.Proud: return new string[] { "Brag", "Chat" };
                case Emotion.Nostalgic: return new string[] { "Tell Dramatic Story", "Chat" };
                case Emotion.Curious: return new string[] { "Chat" };
                case Emotion.Relieved:
                case Emotion.Lonely: return new string[] { "Friendly Hug", "Chat" };
                case Emotion.Guilty: return new string[] { "Reveal Secret", "Chat" };
            }
            return null;
        }

        private static bool Romantic(Emotion e) { return Emotions.Base(e) == Emotion.Flirty || Emotions.IsAdult(e); }

        public static bool Allowed(Sim actor, Sim target)
        {
            if (!Main.kMoves || Store.sDisabled || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target)) return false;
            SimState s = Store.Find(actor.SimDescription.SimDescriptionId);
            if (s == null || s.Level < 2 || target.IsSleeping || Socials((Emotion)s.Emotion) == null) return false;
            Emotion e = Emotions.Base((Emotion)s.Emotion);
            if (e == Emotion.Jealous) return actor.SimDescription.Partner == target.SimDescription;
            if (Romantic(e)) return Intimacy.Compatible(actor, target);
            return e != Emotion.Angry || actor.SimDescription.TeenOrAbove && target.SimDescription.TeenOrAbove;
        }

        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        // Une horloge par interaction et par Sim vise.
        private static int Key(int id, Sim target) { return id + 100 * (int)(target.SimDescription.SimDescriptionId % 20000000); }

        private static bool Grown(Sim a, Sim b) { return a.SimDescription.TeenOrAbove && b.SimDescription.TeenOrAbove; }

        // Memes regles d'age, de couple et d'orientation que l'interaction d'origine.
        private static bool Suitable(Sim actor, Sim target, MoveRule r)
        {
            if (r.Tone == MoveTone.Heat || Romantic(r.Mood) && r.Mood != Emotion.Jealous) return Intimacy.Compatible(actor, target);
            if (r.Mood == Emotion.Jealous) return Intimacy.Adult(actor) && Intimacy.Adult(target) && actor.SimDescription.Partner == target.SimDescription;
            if (r.Id == MoveRules.Pardon) return Echoes.Wronged(actor, target);
            return r.Id != 46 || Grown(actor, target);
        }

        // Tout ce que l'acteur peut faire avec l'autre : selon sa propre humeur, puis selon celle de l'autre.
        // Le menu appelle Find pour chaque entree, puis Test encore : la liste tient jusqu'a ce que l'humeur
        // de l'un change, celle de l'autre, son sommeil, ses griefs, la minute de jeu (la nuit, les refus
        // qui expirent), ou qu'un geste soit accomplit (ActionClock.Version).
        private static readonly List<MoveRule> sFound = new List<MoveRule>();
        private static ulong sActorId, sTargetId;
        private static int sActorEmotion, sActorLevel, sTargetEmotion, sTargetLevel, sVersion, sMinute, sTargetGrievances;
        private static bool sTargetAsleep;

        public static List<MoveRule> Find(Sim actor, Sim target)
        {
            if (actor != null && target != null && actor.SimDescription != null && target.SimDescription != null
                && actor != target && EmotionEngine.CanFeel(actor) && EmotionEngine.CanFeel(target))
            {
                SimState sa = Store.Find(actor.SimDescription.SimDescriptionId), so = Store.Find(target.SimDescription.SimDescriptionId);
                int se = sa == null ? 0 : sa.Emotion, sl = sa == null ? 0 : sa.Level;
                int oe = so == null ? 0 : so.Emotion, ol = so == null ? 0 : so.Level;
                bool asleep = target.IsSleeping;
                int grievances = so == null ? 0 : so.Memories.Count; // un pardon demande un grief : leur nombre suffit
                int minute = (int)(EmotionEngine.Now() * 60f);
                if (actor.SimDescription.SimDescriptionId == sActorId && target.SimDescription.SimDescriptionId == sTargetId
                    && se == sActorEmotion && sl == sActorLevel && oe == sTargetEmotion && ol == sTargetLevel
                    && asleep == sTargetAsleep && grievances == sTargetGrievances && minute == sMinute
                    && ActionClock.Version == sVersion) return sFound;
                sFound.Clear();
                Fill(actor, target, sFound);
                sActorId = actor.SimDescription.SimDescriptionId; sTargetId = target.SimDescription.SimDescriptionId;
                sActorEmotion = se; sActorLevel = sl; sTargetEmotion = oe; sTargetLevel = ol;
                sTargetAsleep = asleep; sTargetGrievances = grievances; sMinute = minute;
                sVersion = ActionClock.Version;
                return sFound;
            }
            List<MoveRule> all = new List<MoveRule>();
            Fill(actor, target, all);
            return all;
        }

        private static void Fill(Sim actor, Sim target, List<MoveRule> all)
        {
            if (!Main.kMoves || Store.sDisabled || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target) || target.IsSleeping) return;
            SimState s = Store.Find(actor.SimDescription.SimDescriptionId), o = Store.Find(target.SimDescription.SimDescriptionId);
            if (s != null && s.Level > 0)
            {
                Emotion mood = Emotions.Base((Emotion)s.Emotion);
                if (Allowed(actor, target))
                {
                    MoveRule basic = new MoveRule();
                    basic.Id = (int)mood; basic.Mood = mood; basic.MinLevel = 2; basic.Socials = Socials(mood);
                    all.Add(basic);
                }
                all.AddRange(MoveRules.For(mood, s.Level));
            }
            if (o != null && o.Level > 0 && Relationship.Get(actor, target, false) != null)
            {
                MoveRule care = MoveRules.ComfortFor(Emotions.Base((Emotion)o.Emotion));
                if (care != null) all.Add(care);
            }
            ulong id = actor.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            all.RemoveAll(delegate(MoveRule r) { return !r.Basic && !Suitable(actor, target, r) || !sClock.Ready(id, Key(r.Id, target), now); });
        }

        public static bool Push(Sim actor, Sim target, int id) { return Push(actor, target, id, false); }

        // De lui-meme : une interaction au hasard parmi celles que son humeur permet, ou un geste pour quelqu'un qui va mal.
        public static bool PushAutonomous(Sim actor, Sim target, bool care)
        {
            List<MoveRule> all = Find(actor, target).FindAll(delegate(MoveRule r) { return (r.Tone == MoveTone.Comfort) == care; });
            return all.Count > 0 && Push(actor, target, RandomUtil.GetRandomObjectFromList(all).Id, true);
        }

        private static bool Push(Sim actor, Sim target, int id, bool alone)
        {
            MoveRule rule = Find(actor, target).Find(delegate(MoveRule r) { return r.Id == id; });
            if (rule == null) return false;
            SimState s = Store.Get(actor.SimDescription.SimDescriptionId);
            foreach (string social in rule.Socials)
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(alone ? InteractionPriorityLevel.Autonomous : InteractionPriorityLevel.UserDirected), alone, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.TalkSocial = s.TasteSocial = s.FamilySocial = s.FeudSocial = s.ReadSocial = null;
                s.MoveSocial = social;
                s.MoveTarget = target.SimDescription.SimDescriptionId;
                s.MoveEmotion = s.Emotion;
                s.MoveRule = rule.Basic ? 0 : rule.Id;
                s.MoveUntil = EmotionEngine.Now() + 2f;
                return true;
            }
            if (!alone) Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
            return false;
        }

        // Le geste a eu lieu : a l'emotion de faire le reste. L'autre peut aussi l'avoir refuse.
        public static void OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (string.IsNullOrEmpty(s.MoveSocial) || s.MoveSocial != social || s.MoveTarget != target.SimDescription.SimDescriptionId) return;
            MoveRule rule = s.MoveRule == 0 ? null : MoveRules.Of(s.MoveRule);
            if (rule == null && !accepted) return;
            s.MoveSocial = null;
            s.MoveRule = 0;
            float now = EmotionEngine.Now();
            if (now > s.MoveUntil) return;
            sClock.Use(actor.SimDescription.SimDescriptionId, Key(rule == null ? (int)Emotions.Base((Emotion)s.MoveEmotion) : rule.Id, target), now, MoveRules.Cooldown);
            if (rule == null) { Effect(actor, s, target, (Emotion)s.MoveEmotion); return; }
            // Des excuses acceptees ont deja pu effacer le tort : ne plus le verifier.
            if (rule.Id == MoveRules.Pardon) { Apply(actor, s, target, rule, accepted); return; }
            if (!Suitable(actor, target, rule)) return;
            // Une dispute n'est jamais "acceptee" : seule la chance decide.
            bool well = (accepted || rule.Tone == MoveTone.Vent) && RandomUtil.RandomChance(ChanceOf(actor, target, rule));
            Apply(actor, s, target, rule, well);
        }

        private static float ChanceOf(Sim actor, Sim target, MoveRule r)
        {
            SimState o = Store.Find(target.SimDescription.SimDescriptionId);
            Relationship rel = Relationship.Get(actor, target, false);
            float liking = rel == null ? 0f : rel.LTR.Liking, nature = 0f;
            if (r.Tone == MoveTone.Heat && Main.kAttraction) liking = (Intimacy.Attraction(target, actor) - 50f) * 1.5f;
            TraitManager t = target.TraitManager;
            if (Tastes.Any(t, TraitNames.Good, TraitNames.Friendly)) nature += 10f;
            if (Tastes.Any(t, TraitNames.MeanSpirited, TraitNames.Grumpy, TraitNames.HotHeaded)) nature -= 15f;
            if (r.Tone == MoveTone.Tease && Tastes.Any(t, TraitNames.GoodSenseOfHumor)) nature += 20f;
            if (r.Tone == MoveTone.Tease && Tastes.Any(t, TraitNames.NoSenseOfHumor)) nature -= 25f;
            if (r.Tone == MoveTone.Heat && Tastes.Any(t, TraitNames.Unflirty)) nature -= 20f;
            if (Tastes.Any(actor.TraitManager, TraitNames.Charismatic)) nature += 10f;
            return MoveRules.Chance(r.Tone, liking, o == null || o.Level == 0 ? Emotion.Fine : Emotions.Base((Emotion)o.Emotion), nature);
        }

        // Donne le changement de la relation.
        public static float Apply(Sim actor, SimState s, Sim target, MoveRule r, bool well)
        {
            SimState o = Store.Get(target.SimDescription.SimDescriptionId);
            string mine = EmotionText.Get("MoveLabel", target.FirstName), theirs = EmotionText.Get("MoveLabel", actor.FirstName);
            bool same = s.Level > 0 && Emotions.Base((Emotion)s.Emotion) == r.Mood;
            Emotion shown = (Emotion)s.Emotion;
            float liking = 0f;
            switch (r.Tone)
            {
                case MoveTone.Share:
                    liking = well ? 4f : -2f;
                    break;
                case MoveTone.Tease:
                    if (well) Feelings.Add(s, shown = Emotion.Playful, 1.8f, 3f, mine);
                    liking = well ? 4f : -5f;
                    break;
                case MoveTone.Open:
                    if (well)
                    {
                        if (same) ActionEffects.Calm(s, 0.6f, 5f);
                        Drama.AddPressure(s, -20f);
                    }
                    else Feelings.Add(s, shown = Emotion.Sad, 1.5f, 3f, mine);
                    liking = well ? 5f : -2f;
                    break;
                case MoveTone.Vent:
                    if (same) ActionEffects.Calm(s, well ? 0.5f : 0.8f, 5f);
                    Drama.AddPressure(s, well ? -25f : -10f);
                    liking = well ? 0f : -6f;
                    break;
                case MoveTone.Heat:
                    if (!well) Feelings.Add(s, shown = Emotion.Embarrassed, 2f, 3f, EmotionText.Get("ColdLabel", target.FirstName));
                    liking = well ? 6f : -1f;
                    break;
                case MoveTone.Comfort:
                    if (well)
                    {
                        if (o.Level > 0 && Emotions.Base((Emotion)o.Emotion) == r.Mood) ActionEffects.Calm(o, 0.5f, 5f);
                        Drama.AddPressure(o, -15f);
                        Feelings.Add(s, shown = Emotion.Happy, 1.5f, 3f, mine);
                    }
                    else Feelings.Add(s, shown = Emotion.Embarrassed, 1.5f, 2f, mine);
                    liking = well ? 7f : -3f;
                    break;
            }
            if (r.Doubt != 0f) s.Doubt = Math.Max(0f, Math.Min(100f, s.Doubt + (well ? r.Doubt : 5f)));
            Emotion gets = well ? r.Gives : r.Hurts;
            if (gets != Emotion.Fine) Feelings.Add(o, gets, well ? 2.5f : 2f, 4f, theirs);
            liking += r.Liking;
            Relationship rel = Relationship.Get(actor, target, true);
            if (rel != null && liking != 0f) rel.LTR.UpdateLiking(liking);
            if (actor.IsSelectable || target.IsSelectable)
                Main.Notify(actor, EmotionText.Get((well ? "MoveGood" : "MoveBad") + (int)r.Tone, actor.FirstName, target.FirstName), EmotionStyle.Icon(shown, 1));
            return liking;
        }

        public static void Effect(Sim actor, SimState s, Sim target, Emotion e)
        {
            SimState o = Store.Get(target.SimDescription.SimDescriptionId);
            Relationship rel = Relationship.Get(actor, target, true);
            float now = EmotionEngine.Now();
            string result = "MoveOk";
            Emotion like = Emotions.Base(e);
            if (like == Emotion.Jealous) { Intimacy.Confront(actor, s, target); return; }
            if (Romantic(e))
            {
                if (!Intimacy.Compatible(actor, target)) return;
                float back = Intimacy.Attraction(target, actor);
                if (back >= 50f || like == Emotion.Fulfilled)
                {
                    Feelings.Add(o, like == Emotion.InLove || like == Emotion.Fulfilled ? Emotion.InLove : Emotion.Desire, 2.5f + (back - 50f) / 25f, 4f, EmotionText.Get("DesireLabel", actor.FirstName));
                    if (rel != null) rel.LTR.UpdateLiking(6f);
                    result = "MoveHot";
                }
                else
                {
                    Feelings.Add(s, Emotion.Embarrassed, 3f, 4f, EmotionText.Get("ColdLabel", target.FirstName));
                    result = "MoveCold";
                }
            }
            else switch (like)
            {
                case Emotion.Angry:
                    Drama.AddPressure(s, -25f);
                    s.DampEmotion = (int)e; s.DampFactor = 0.5f; s.DampUntil = now + 6f;
                    result = "MoveVent";
                    break;
                case Emotion.Sad:
                case Emotion.Scared:
                case Emotion.Tense:
                case Emotion.Guilty:
                case Emotion.Lonely:
                case Emotion.Embarrassed:
                    Drama.AddPressure(s, -20f);
                    s.DampEmotion = (int)e; s.DampFactor = 0.5f; s.DampUntil = now + 6f;
                    if (rel != null) rel.LTR.UpdateLiking(5f);
                    result = "MoveRelief";
                    break;
                default:
                    // On se rejouit pour quelqu'un de fier ou de soulage, sans l'etre soi-meme.
                    Feelings.Add(o, like == Emotion.Proud || like == Emotion.Relieved ? Emotion.Happy : e, 2.8f, 4f, EmotionText.Get("ContagionLabel", actor.FirstName));
                    if (rel != null) rel.LTR.UpdateLiking(4f);
                    break;
            }
            if (actor.IsSelectable || target.IsSelectable) Main.Notify(actor, EmotionText.Get(result, actor.FirstName, target.FirstName), EmotionStyle.Icon(e, 2));
        }
    }

    public class MoveAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, MoveAction>, IFeltAction
        {
            public readonly int Id;
            private readonly string mMenu = "", mName = "";
            private readonly Emotion mFeeling = Emotion.Fine;

            public Definition() { }
            private Definition(int id, string menu, string name, Emotion feeling) { Id = id; mMenu = menu; mName = name; mFeeling = feeling; }

            public Emotion Feeling { get { return mFeeling; } }

            // Au clic : ce que l'humeur permet, range dans les categories du jeu (Amical, Drole, Romantique, Mechant).
            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                foreach (MoveRule r in Moves.Find(a, target))
                {
                    string menu = EmotionMenu.Category(MoveRules.MenuOf(r)) ?? EmotionMenu.Path(a, Store.Get(a.SimDescription.SimDescriptionId));
                    Emotion feeling = EmotionMenu.FeelingOf(r.Tone == MoveTone.Comfort ? target : a); // un geste pour l'autre porte la couleur de l'autre
                    results.Add(new InteractionObjectPair(new Definition(r.Id, menu, EmotionText.Get("Move" + r.Id, target.FirstName), feeling), target, iop.Tuning));
                }
            }

            public override string[] GetPath(bool isFemale) { return mMenu.Length == 0 ? new string[0] : new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return mName; }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && Id > 0 && Moves.Find(a, target).Exists(delegate(MoveRule r) { return r.Id == Id; }); }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) Moves.Push(Actor, Target, d.Id);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    // A l'hopital : deux heures pour poser ce qui pese.
    public class TherapyAction : RabbitHole.RabbitHoleInteraction<Sim, Hospital>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        // Meme methode que NRaas : reprendre le reglage de la visite normale du batiment.
        public static void AddToWorld()
        {
            if (!Main.kTherapy) return;
            string name = typeof(Definition).FullName, place = typeof(Hospital).FullName;
            if (AutonomyTuning.GetTuning(name, place) == null)
            {
                Type visit = typeof(RabbitHole.VisitRabbitHole.Definition);
                InteractionTuning tuning = AutonomyTuning.GetTuning(visit, visit.FullName, typeof(RabbitHole));
                if (tuning == null) return; // batiment sans reglage de visite
                AutonomyTuning.AddTuning(name, place, tuning);
            }
            foreach (Hospital h in Sims3.Gameplay.Queries.GetObjects<Hospital>()) h.AddInteraction(Singleton, true);
        }

        public override void ConfigureInteraction()
        {
            base.ConfigureInteraction();
            TimedStage stage = new TimedStage(GetInteractionName(), 120f, false, false, true);
            Stages = new List<Stage>(new Stage[] { stage });
            ActiveStage = stage;
        }

        public override bool InRabbitHole()
        {
            float begin = EmotionEngine.Now();
            StartStages();
            bool done = false;
            BeginCommodityUpdates();
            try
            {
                DoLoop(ExitReason.Default);
                done = EmotionEngine.Now() - begin >= 1.9f; // seance interrompue : ni effet, ni facture
            }
            finally { EndCommodityUpdates(done); }
            if (!done) return false;
            try { Complete(Actor); }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }

        public static void Complete(Sim sim)
        {
            if (Store.sDisabled || !EmotionEngine.CanFeel(sim)) return;
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            if (sim.Household != null) sim.Household.ModifyFamilyFunds(-Main.kTherapyCost);
            s.Sessions++;
            s.Doubt *= 0.5f;
            Drama.AddPressure(s, -60f);
            MemoryEntry worst = null;
            foreach (MemoryEntry m in s.Memories)
            {
                if ((Memories.IsBad(m) || m.Kind == (int)MemoryKind.Death || m.Nature == (int)MemoryNature.Painful) && (worst == null || m.Current(now) > worst.Current(now))) worst = m;
            }
            if (worst != null) worst.Strength *= 0.6f;
            Feelings.Add(s, Emotion.Happy, 2.5f, 8f, EmotionText.Get("TherapyLabel"));
            Main.Notify(sim, worst == null ? EmotionText.Get("TherapyDone", sim.FirstName)
                : EmotionText.Get("TherapyMemory", sim.FirstName, EmotionText.Memory(worst)), EmotionStyle.Icon(Emotion.Happy, 1));
        }

        public sealed class Definition : InteractionDefinition<Sim, Hospital, TherapyAction>
        {
            public override string GetInteractionName(Sim a, Hospital target, InteractionObjectPair iop) { return EmotionText.Get("MenuTherapy", Main.kTherapyCost.ToString()); }
            public override bool Test(Sim a, Hospital target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                return !isAutonomous && !Store.sDisabled && EmotionEngine.CanFeel(a) && a.SimDescription.TeenOrAbove && a.FamilyFunds >= Main.kTherapyCost;
            }
        }
    }

    // Demarches : seulement celles que le jeu du joueur possede.
    public static class Walks
    {
        private static bool Has(BuffNames sign)
        {
            BuffInstance b;
            Dictionary<ulong, BuffInstance> all = GenericManager<BuffNames, BuffInstance, BuffInstance>.sDictionary;
            return all != null && all.TryGetValue((ulong)sign, out b) && b != null && b.mBuff != null && GameUtils.IsInstalled(b.mBuff.mInfo.mProductVersion);
        }

        // L'allure d'une emotion assez forte, ou null. Elle donne aussi le nom des animations d'escalier (Attitudes.cs).
        public static string Style(Emotion e, int level)
        {
            if (level < 2) return null;
            switch (Emotions.Base(e))
            {
                case Emotion.Sad:
                case Emotion.Guilty:
                case Emotion.Embarrassed: return "Sad";
                case Emotion.Confident:
                case Emotion.Proud:
                case Emotion.Fulfilled: return "Proud";
                case Emotion.Angry:
                case Emotion.Jealous:
                case Emotion.Energized: return "Fast";
            }
            return null;
        }

        public static Sim.WalkStyle For(Emotion e, int level)
        {
            switch (Style(e, level))
            {
                // La demarche trainante du jeu est lente et sa vitesse ne se regle pas : des pas ordinaires, et le haut du corps triste (Attitudes.cs).
                case "Sad":
                    if (Main.kSadPace == 1) return Sim.WalkStyle.Walk;
                    if (Main.kSadPace > 1) return Sim.WalkStyle.FastWalk;
                    return Has(BuffNames.WalkOfShame) ? Sim.WalkStyle.WalkOfShameWalk : Sim.WalkStyle.AutoSelect;
                case "Proud": return Has(BuffNames.StrideOfPride) ? Sim.WalkStyle.StrideOfPrideWalk : Sim.WalkStyle.AutoSelect;
                case "Fast": return Sim.WalkStyle.FastWalk;
            }
            return Sim.WalkStyle.AutoSelect;
        }

        public static bool Fits(SimDescription d) { return Main.kWalkStyles && d.IsHuman && d.TeenOrAbove && !d.Elder && !d.IsPregnant; }

        public static void Clear(Sim sim, SimState state)
        {
            if (state.Walk == 0) return;
            SimRoutingComponent r = sim.SimRoutingComponent;
            Sim.WalkStyle old = (Sim.WalkStyle)state.Walk;
            state.Walk = 0;
            if (r != null && r.mWalkStyleRequests != null && r.mWalkStyleRequests.ContainsKey(old) && r.IsWalkStyleRequested(old)) r.UnrequestWalkStyle(old);
        }

        public static void Apply(Sim sim, SimState state)
        {
            SimDescription d = sim.SimDescription;
            Sim.WalkStyle want = Fits(d) ? For((Emotion)state.Emotion, state.Level) : Sim.WalkStyle.AutoSelect;
            SimRoutingComponent r = sim.SimRoutingComponent;
            if (r == null || r.mWalkStyleRequests == null) return;
            // Apres un chargement, le jeu a oublie la demande : la refaire.
            if ((int)want == state.Walk && (state.Walk == 0 || r.mWalkStyleRequests.ContainsKey(want) && r.IsWalkStyleRequested(want))) return;
            Clear(sim, state);
            if (want == Sim.WalkStyle.AutoSelect || !r.mWalkStyleRequests.ContainsKey(want)) return;
            r.RequestWalkStyle(want);
            state.Walk = (int)want;
        }
    }

    // Morts emotionnelles : coupees par defaut (kEmotionalDeaths).
    public static class Extremes
    {
        public static void Check(Sim sim, SimState state, float now)
        {
            Emotion e = Emotions.Base((Emotion)state.Emotion);
            bool risky = Main.kEmotionalDeaths && state.Level == 3 && sim.IsSelectable && Intimacy.Adult(sim)
                && (e == Emotion.Angry || e == Emotion.Embarrassed || e == Emotion.Playful);
            if (!risky) { state.ExtremeSince = 0f; state.ExtremeWarned = false; state.ExtremeRolled = false; return; }
            if (state.ExtremeSince <= 0f) { state.ExtremeSince = Math.Max(0.01f, now); return; }
            float hours = now - state.ExtremeSince;
            if (hours >= 3f && !state.ExtremeWarned)
            {
                state.ExtremeWarned = true;
                Main.Notify(sim, EmotionText.Get("ExtremeWarning", sim.FirstName), EmotionStyle.Icon((Emotion)state.Emotion, 3));
            }
            if (hours < 6f || sim.SimDescription.IsPregnant || !sim.CanBeKilled() || state.ExtremeRolled) return;
            // Un seul tirage par episode : chaque mise a jour ne rejoue pas la die, sinon six heures de jeu tuent presque surement.
            state.ExtremeRolled = true;
            if (!RandomUtil.RandomChance(sim.SimDescription.Elder ? 8f : 4f)) return;
            state.ExtremeSince = 0f;
            state.ExtremeWarned = false;
            sim.Kill(SimDescription.DeathType.OldAge);
        }
    }
}
