using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Beds;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace EmotionsTS3
{
    // Activites en solo de chaque emotion, avec un effet propre et un petit risque. Regles dans AloneCore.cs.
    public static class AloneActs
    {
        private const int kDoors = 3;
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        private static bool Suits(Sim sim, Emotion e)
        {
            return Intimacy.Adult(sim) || e != Emotion.Flirty && EmotionResolver.Public(e) == e;
        }

        // Le menu appelle Find pour chaque entree, puis Test encore : la liste tient jusqu'a ce que l'emotion
        // change, son niveau, la minute de jeu (la nuit tombe, la pluie se met a tomber), ou qu'une activite
        // soit accomplie (ActionClock.Version).
        private static readonly List<AloneRule> sFound = new List<AloneRule>();
        private static ulong sSimId;
        private static int sEmotion, sLevel, sVersion, sMinute;

        public static List<AloneRule> Find(Sim sim)
        {
            if (sim != null && sim.SimDescription != null && EmotionEngine.CanFeel(sim))
            {
                SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
                int emotion = s == null ? 0 : s.Emotion, level = s == null ? 0 : s.Level;
                int minute = (int)(EmotionEngine.Now() * 60f);
                if (sim.SimDescription.SimDescriptionId == sSimId && emotion == sEmotion && level == sLevel
                    && minute == sMinute && ActionClock.Version == sVersion) return sFound;
                sFound.Clear();
                Fill(sim, sFound);
                sSimId = sim.SimDescription.SimDescriptionId; sEmotion = emotion; sLevel = level; sMinute = minute;
                sVersion = ActionClock.Version;
                return sFound;
            }
            List<AloneRule> all = new List<AloneRule>();
            Fill(sim, all);
            return all;
        }

        private static void Fill(Sim sim, List<AloneRule> all)
        {
            if (!Main.kEmotionActions || Store.sDisabled || !EmotionEngine.CanFeel(sim) || sim.IsSleeping) return;
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState s = Store.Find(id);
            if (s == null || s.Level == 0 || !Suits(sim, SoloActs.Kind(s))) return;
            foreach (AloneRule r in AloneRules.For(SoloActs.Kind(s), s.Level))
                if (sClock.Ready(id, r.Id, EmotionEngine.Now()) && Possible(sim, r.Place)) all.Add(r);
        }

        public static AloneRule Get(Sim sim, int id) { return Find(sim).Find(delegate(AloneRule r) { return r.Id == id; }); }

        private static bool Possible(Sim sim, AlonePlace place)
        {
            switch (place)
            {
                case AlonePlace.Anywhere: return true;
                case AlonePlace.Night: return SimClock.IsNightTime();
                case AlonePlace.Counter: return Kitchen.Usable(sim) || !sim.SimDescription.TeenOrAbove && Near(sim, AlonePlace.Fridge).Count > 0; // un enfant ne cuisine pas
                case AlonePlace.Rain: return SeasonsManager.Enabled && SeasonsManager.CurrentWeather == Weather.Rain;
            }
            return Near(sim, place).Count > 0;
        }

        // Les objets utilisables, du plus proche au plus loin. Le miroir sert partout ; le reste, chez soi.
        internal static List<GameObject> Near(Sim sim, AlonePlace place)
        {
            List<GameObject> all = new List<GameObject>();
            Lot lot = sim.LotCurrent;
            if (lot == null || lot.IsWorldLot || place != AlonePlace.Mirror && lot != sim.LotHome) return all;
            GameObject[] found = place == AlonePlace.Mirror ? (GameObject[])lot.GetObjects<Mirror>()
                : place == AlonePlace.Fridge ? (GameObject[])lot.GetObjects<Fridge>()
                : place == AlonePlace.Bed ? (GameObject[])lot.GetObjects<Bed>() : (GameObject[])lot.GetObjects<Door>();
            foreach (GameObject o in found)
                if (o != null && !o.Charred && !o.InInventory && (place == AlonePlace.Doors || !o.InUse)) all.Add(o);
            Vector3 from = sim.Position;
            all.Sort(delegate(GameObject a, GameObject b) { return (a.Position - from).LengthSqr().CompareTo((b.Position - from).LengthSqr()); });
            return all;
        }

        // false : le Sim n'a pas pu y aller. Le mod ne reserve rien, mais Mirror.Route et Fridge.RouteToOpen mettent le Sim dans la file de l'objet : voir Leave.
        private static bool Go(Sim sim, AloneAction action, AlonePlace place, out GameObject used)
        {
            used = null;
            if (place == AlonePlace.Anywhere || place == AlonePlace.Night || place == AlonePlace.Rain) return true;
            List<GameObject> all = Near(sim, place);
            if (place != AlonePlace.Doors)
            {
                if (all.Count == 0) return false;
                used = all[0];
                Mirror mirror = all[0] as Mirror;
                if (mirror != null) return mirror.Route(action);
                Fridge fridge = all[0] as Fridge;
                return fridge != null ? fridge.RouteToOpen(action, false) : sim.RouteToObjectRadius(all[0], 1.2f);
            }
            int seen = 0;
            for (int i = 0; i < all.Count && i < kDoors && !sim.HasExitReason(ExitReason.UserCanceled); i++)
                if (sim.RouteToObjectRadius(all[i], 1.2f)) { seen++; sim.LoopIdle(); }
            return seen > 0;
        }

        // Le jeu ne retire un Sim de la file que pour l'objet vise par l'interaction. La notre vise le Sim lui-meme :
        // sans ceci, il resterait premier de la file et plus personne ne pourrait se servir du miroir ou du frigo.
        internal static void Leave(Sim sim, GameObject used)
        {
            if (used != null && !used.HasBeenDestroyed && used.SimLine != null) used.SimLine.RemoveFromQueue(sim);
        }

        // Les files bloquees par les versions d'avant sont dans la sauvegarde. Garder les Sims qui se servent vraiment de l'objet.
        public static void FreeLines()
        {
            try
            {
                foreach (Mirror o in Sims3.Gameplay.Queries.GetObjects<Mirror>()) FreeLine(o);
                foreach (Fridge o in Sims3.Gameplay.Queries.GetObjects<Fridge>()) FreeLine(o);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        internal static void FreeLine(GameObject o)
        {
            if (o == null || o.SimLine == null || o.SimLine.mQueue == null) return;
            o.SimLine.mQueue.RemoveAll(delegate(SimQueue.QueueRecord q)
            {
                if (q == null || q.Sim == null || q.Sim.HasBeenDestroyed) return true;
                if (o.IsActorUsingMe(q.Sim)) return false;
                InteractionInstance now = q.Sim.CurrentInteraction;
                return now == null || now.Target != o && !(now.Target is ServingContainer); // une portion va aussi au frigo
            });
        }

        internal static void Play(Sim sim, int id, params string[] gestures)
        {
            string clip = Clips.Alone(sim, id);
            if (clip != null) { HandProps.Play(sim, clip, id); return; }
            if (sim.IdleManager == null) return;
            int played = 0;
            foreach (string name in gestures)
            {
                if (played == 2 || sim.HasExitReason(ExitReason.UserCanceled)) return;
                ReactionTypes g = (ReactionTypes)Enum.Parse(typeof(ReactionTypes), name);
                if (!sim.IdleManager.TestReactionAnimation(g, false, false)) continue;
                Idles.Leave(sim);
                sim.LoopIdle();
                if (sim.IdleManager.PlayReactionAnimation(g)) played++;
            }
        }

        public static bool Perform(Sim sim, AloneAction action, int id)
        {
            AloneRule r = Get(sim, id);
            if (r == null) return false;
            Counter counter = null;
            GameObject used = null;
            try
            {
                if (r.Place == AlonePlace.Counter && sim.SimDescription.TeenOrAbove)
                {
                    counter = Kitchen.Reach(sim);
                    if (counter == null) return false;
                }
                else if (!Go(sim, action, r.Place == AlonePlace.Counter ? AlonePlace.Fridge : r.Place, out used)) return false;
                action.StandardEntry();
                try
                {
                    if (counter != null) Kitchen.Prepare(sim, counter);
                    if (!sim.HasExitReason(ExitReason.UserCanceled)) Play(sim, r.Id, r.Gestures);
                }
                finally { action.StandardExit(); }
            }
            finally { Leave(sim, used); }
            if (sim.HasExitReason(ExitReason.UserCanceled)) return false;
            bool watched = Drama.RoomMates(sim).Exists(delegate(Sim other) { return !other.IsSleeping; });
            Complete(sim, id, r.GoesWrong(watched, RandomUtil.GetFloat(0f, 100f)));
            return true;
        }

        private static void Change(Sim sim, AloneNeed need, float by)
        {
            if (need == AloneNeed.None || sim.Motives == null) return;
            CommodityKind kind = need == AloneNeed.Hunger ? CommodityKind.Hunger : need == AloneNeed.Energy ? CommodityKind.Energy
                : need == AloneNeed.Hygiene ? CommodityKind.Hygiene : need == AloneNeed.Fun ? CommodityKind.Fun : CommodityKind.Bladder;
            if (sim.Motives.HasMotive(kind)) sim.Motives.ChangeValue(kind, by);
        }

        public static void Complete(Sim sim, int id, bool wrong)
        {
            AloneRule r = AloneRules.Of(id);
            ulong me = sim.SimDescription.SimDescriptionId;
            SimState s = Store.Find(me);
            if (r == null || s == null || !Suits(sim, r.Mood) || SoloActs.Kind(s) != r.Mood) return; // l'emotion est passee entre-temps
            Emotion felt = (Emotion)s.Emotion;
            sClock.Use(me, id, EmotionEngine.Now(), AloneRules.Cooldown);
            Change(sim, r.Need, r.NeedBy);
            Change(sim, r.Cost, -r.CostBy);
            // Rate : l'emotion n'est apaisee qu'a moitie.
            if (r.Calm < 1f) ActionEffects.Calm(s, wrong ? (1f + r.Calm) / 2f : r.Calm, 5f);
            if (!wrong && r.Pressure != 0f) Drama.AddPressure(s, r.Pressure);
            if (r.Doubt != 0f) s.Doubt = Math.Max(0f, Math.Min(100f, s.Doubt + (wrong ? r.Doubt : -r.Doubt)));
            Emotion gives = wrong ? r.Hurts : r.Gives;
            if (gives != Emotion.Fine) Feelings.Add(s, gives == r.Mood ? felt : gives, AloneRules.Weight, AloneRules.Hours, EmotionText.Get("Alone" + id));
            if (!wrong && r.Room != Emotion.Fine)
                foreach (Sim other in Drama.RoomMates(sim))
                    if (!other.IsSleeping) Feelings.Add(Store.Get(other.SimDescription.SimDescriptionId), r.Room, 1.5f, 2f, EmotionText.Get("ContagionLabel", sim.FirstName));
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get((wrong ? "AloneOops" : "AloneDone") + id, sim.FirstName), EmotionStyle.Icon(gives == Emotion.Fine ? felt : gives, 1));
            if (id == Letters.Written) Letters.Write(sim, s, !wrong);
            EmotionEngine.Update(sim);
        }

        public static bool PushAutonomous(Sim sim)
        {
            List<AloneRule> all = Find(sim);
            if (all.Count == 0) return false;
            InteractionInstance i = new AloneAction.Definition(RandomUtil.GetRandomObjectFromList(all).Id, "", Emotion.Fine).CreateInstance(sim, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }
    }

    public class AloneAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, Sim, AloneAction>, IFeltAction
        {
            public readonly int Id;
            private readonly string mMenu = "";
            private readonly Emotion mFeeling = Emotion.Fine;

            public Definition() { }
            public Definition(int id, string menu, Emotion feeling) { Id = id; mMenu = menu; mFeeling = feeling; }

            public Emotion Feeling { get { return mFeeling; } }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (a != target) return;
                foreach (AloneRule r in AloneActs.Find(a))
                    results.Add(new InteractionObjectPair(new Definition(r.Id, EmotionMenu.Path(a, Store.Get(a.SimDescription.SimDescriptionId)), EmotionMenu.FeelingOf(a)), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get(Id == 0 ? "Title" : "Alone" + Id); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return a == target && AloneActs.Get(a, Id) != null; }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                return d != null && AloneActs.Perform(Actor, this, d.Id);
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
