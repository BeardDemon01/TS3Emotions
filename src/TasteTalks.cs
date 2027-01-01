using System;
using System.Collections.Generic;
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
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum TasteTalk { None = 0, Ask, Praise, Confess, Open }

    // Interactions sociales sur les attirances, entre adultes. Le geste vient du jeu, l'effet vient du mod, comme dans MemoryTalks.
    // Un refus reste toujours respectueux, et parler de son orientation est toujours bien recu.
    public static class TasteTalks
    {
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        private static int Key(ulong other, TasteTalk talk) { return (int)(EmotionResolver.Mix(other, (ulong)talk) & 0x7FFFFFFF); }

        private static float Liking(Sim a, Sim b)
        {
            Relationship r = Relationship.Get(a, b, false);
            return r == null ? 0f : r.LTR.Liking;
        }

        // Ce que ces deux Sims peuvent se dire a ce sujet. Rien a dire : pas de menu.
        public static List<TasteTalk> Find(Sim actor, Sim target)
        {
            List<TasteTalk> all = new List<TasteTalk>();
            if (!Main.kTasteTalks || !Main.kAttraction || Store.sDisabled || actor == target || !Intimacy.Adult(actor) || !Intimacy.Adult(target) || target.IsSleeping) return all;
            SimDescription a = actor.SimDescription, t = target.SimDescription;
            SimState s = Tastes.StateOf(a);
            if (s == null) return all;
            Relationship rel = Relationship.Get(actor, target, false);
            float liking = rel == null ? 0f : rel.LTR.Liking, now = EmotionEngine.Now();
            ulong id = a.SimDescriptionId, to = t.SimDescriptionId;

            // Age et famille : regles du jeu. Demander est aussi une affaire d'amis, quelle que soit l'orientation.
            if (liking >= 10f && !s.KnownTastes.Contains(to) && a.CanHaveRomanceWith(t) && sClock.Ready(id, Key(to, TasteTalk.Ask), now)) all.Add(TasteTalk.Ask);
            if (rel != null && Intimacy.Compatible(actor, target))
            {
                if (Tastes.Charm(actor, target) >= 0 && sClock.Ready(id, Key(to, TasteTalk.Praise), now)) all.Add(TasteTalk.Praise);
                if (a.Partner != t && !rel.AreRomantic() && Intimacy.Attraction(actor, target) >= 50f && sClock.Ready(id, Key(to, TasteTalk.Confess), now)) all.Add(TasteTalk.Confess);
            }
            // Ce n'est pas une avance : possible aussi en famille. Seulement si le joueur a choisi une orientation.
            if (Orientation.Chosen(s) && (liking >= 20f || actor.Household != null && actor.Household == target.Household)
                && !Store.Get(to).KnownOrientation.Contains(id)) all.Add(TasteTalk.Open);
            return all;
        }

        public static string NameOf(TasteTalk talk, Sim actor, Sim target)
        {
            return EmotionText.Get("TasteTalk" + (int)talk, talk == TasteTalk.Praise ? Tastes.Name(Tastes.Charm(actor, target)) : target.FirstName);
        }

        private static string[] Socials(TasteTalk talk)
        {
            switch (talk)
            {
                case TasteTalk.Praise: return new string[] { "Compliment Appearance", "Compliment", "Flirt", "Chat" };
                case TasteTalk.Confess: return new string[] { "Confess Attraction", "Flirt", "Chat" };
                case TasteTalk.Open: return new string[] { "Reveal Secret", "Chat" };
            }
            return new string[] { "Chat" };
        }

        public static void Push(Sim actor, Sim target, TasteTalk talk)
        {
            if (!Find(actor, target).Contains(talk)) return;
            SimState s = Store.Get(actor.SimDescription.SimDescriptionId);
            foreach (string social in Socials(talk))
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.MoveSocial = s.TalkSocial = s.FamilySocial = s.FeudSocial = s.ReadSocial = null; // un seul geste du mod a la fois
                s.TasteSocial = social;
                s.TasteTarget = target.SimDescription.SimDescriptionId;
                s.TasteTalk = (int)talk;
                s.TasteUntil = EmotionEngine.Now() + 2f;
                return;
            }
            Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
        }

        // Le geste a eu lieu. Faux si ce n'est pas le notre.
        public static bool OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (string.IsNullOrEmpty(s.TasteSocial) || s.TasteSocial != social || s.TasteTarget != target.SimDescription.SimDescriptionId) return false;
            s.TasteSocial = null;
            TasteTalk talk = (TasteTalk)s.TasteTalk;
            // Tout a pu changer entre-temps. Un aveu accepte, lui, a deja rendu la relation romantique : le menu ne le propose plus.
            bool still = talk == TasteTalk.Confess ? Main.kTasteTalks && Main.kAttraction && Intimacy.Compatible(actor, target) : Find(actor, target).Contains(talk);
            if (EmotionEngine.Now() > s.TasteUntil || !still) return false;
            bool well = accepted && (talk == TasteTalk.Open || talk == TasteTalk.Praise
                || (talk == TasteTalk.Confess ? TasteRules.Shares(Intimacy.Attraction(target, actor)) : RandomUtil.RandomChance(TasteRules.AskChance(Liking(actor, target)))));
            Effect(actor, s, target, talk, well);
            return true;
        }

        public static void Effect(Sim actor, SimState s, Sim target, TasteTalk talk, bool well)
        {
            ulong id = actor.SimDescription.SimDescriptionId, to = target.SimDescription.SimDescriptionId;
            SimState o = Store.Get(to);
            float now = EmotionEngine.Now(), liking = 0f;
            Emotion shown = Emotion.Happy;
            string label = EmotionText.Get("TalkLabel", target.FirstName), back = EmotionText.Get("TalkLabel", actor.FirstName);
            string one = "", two = "";
            sClock.Use(id, Key(to, talk), now, talk == TasteTalk.Confess ? 48f : 12f);
            switch (talk)
            {
                case TasteTalk.Ask:
                    if (!well) break;
                    Know(s.KnownTastes, to);
                    one = Tastes.LikesText(target.SimDescription);
                    two = Tastes.OffText(target.SimDescription);
                    liking = 3f;
                    break;
                case TasteTalk.Praise:
                    one = Tastes.Name(Tastes.Charm(actor, target));
                    if (!well) break;
                    Feelings.Add(o, shown = Emotion.Confident, 2.5f, 5f, EmotionText.Get("PraisedLabel", actor.FirstName, one));
                    liking = 5f;
                    break;
                case TasteTalk.Confess:
                    if (well)
                    {
                        // Orientation.KeepSuitable adapte ces sentiments a chacun.
                        Feelings.Add(s, Emotion.InLove, 3f, 8f, label);
                        Feelings.Add(o, Emotion.InLove, 3f, 8f, back);
                        shown = Emotion.InLove;
                        liking = 10f;
                    }
                    else
                    {
                        // Pas partage, mais dit avec tact : la relation ne recule pas.
                        Feelings.Add(s, shown = Emotion.Embarrassed, 2f, 4f, label);
                        Drama.AddPressure(s, -10f);
                    }
                    break;
                case TasteTalk.Open:
                    if (!well) break; // conversation interrompue : rien n'est dit
                    Know(o.KnownOrientation, id);
                    Drama.AddPressure(s, -20f);
                    Feelings.Add(s, shown = Emotion.Confident, 3f, 8f, label);
                    one = Orientation.Describe(s);
                    liking = 6f;
                    break;
            }
            Relationship rel = Relationship.Get(actor, target, true);
            if (rel != null && liking != 0f) rel.LTR.UpdateLiking(liking);
            Main.Notify(actor, EmotionText.Get((well ? "TasteGood" : "TasteBad") + (int)talk, actor.FirstName, target.FirstName, one, two), EmotionStyle.Icon(shown, 1));
        }

        private static void Know(List<ulong> list, ulong id)
        {
            if (list.Contains(id)) return;
            list.Add(id);
            if (list.Count > 40) list.RemoveAt(0);
        }

        // Drague ordinaire du jeu : celui qui la recoit y est plus ou moins sensible, selon ses gouts.
        public static void OnFlirt(Sim from, Sim to)
        {
            if (!Main.kAttraction || !Intimacy.Compatible(from, to)) return;
            ulong id = to.SimDescription.SimDescriptionId;
            float now = EmotionEngine.Now();
            int likes, dislikes, key = Key(from.SimDescription.SimDescriptionId, TasteTalk.None);
            Tastes.Compare(to, from, out likes, out dislikes);
            if (likes == dislikes || !sClock.Ready(id, key, now)) return;
            sClock.Use(id, key, now, 6f);
            SimState s = Store.Get(id);
            Relationship rel = Relationship.Get(to, from, true);
            if (likes > dislikes)
            {
                Feelings.Add(s, Emotion.Flirty, 1.5f + Math.Min(likes - dislikes, 2), 3f, EmotionText.Get("DesireWhy", EmotionText.Get("DesireLabel", from.FirstName), Tastes.Name(Tastes.Charm(to, from))));
                if (rel != null) rel.LTR.UpdateLiking(2f * Math.Min(likes - dislikes, 2));
            }
            else
            {
                Feelings.Add(s, Emotion.Uncomfortable, 1.5f, 2f, EmotionText.Get("TurnOffLabel", from.FirstName, Tastes.Name(Tastes.Chill(to, from))));
                if (rel != null) rel.LTR.UpdateLiking(-2f);
            }
        }
    }

    public class TasteTalkAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, TasteTalkAction>
        {
            public readonly TasteTalk Talk = TasteTalk.None;
            private readonly string mName = "";

            public Definition() { }
            private Definition(TasteTalk talk, string name) { Talk = talk; mName = name; }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                foreach (TasteTalk talk in TasteTalks.Find(a, target)) results.Add(new InteractionObjectPair(new Definition(talk, TasteTalks.NameOf(talk, a, target)), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("TasteMenu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return mName; }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && a != target && Talk != TasteTalk.None; }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) TasteTalks.Push(Actor, Target, d.Talk);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }
}
