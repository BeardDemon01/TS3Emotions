using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Resort;
using Sims3.Gameplay.Objects.Seating;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Groupes de conversation : quand plusieurs Sims parlent ensemble, s'asseoir ou manger tous ensemble.
    // Rien ne tourne en continu et rien n'est garde dans la sauvegarde : tout se decide au clic.
    public static class Groups
    {
        private const float FoodRadius = 20f;
        private const float MemoryHours = 3f;   // apres s'etre assis, le groupe peut encore decider de manger

        private static List<Sim> sLast = new List<Sim>();   // le dernier groupe vu, pour quand la conversation s'est arretee
        private static float sLastUntil;
        private static InteractionInstance sStarter;        // l'action de celui qui a propose, tant qu'il n'est pas installe
        private static readonly List<InteractionInstance> sOthers = new List<InteractionInstance>();

        public static void Reset()
        {
            sLast = new List<Sim>();
            sLastUntil = 0f;
            sStarter = null;
            sOthers.Clear();
        }

        // Un humain assez grand pour s'asseoir et porter une assiette.
        private static bool Fits(Sim sim)
        {
            return sim != null && !sim.HasBeenDestroyed && sim.SimDescription != null && sim.SimDescription.IsHuman && sim.SimDescription.ChildOrAbove && sim.InWorld;
        }

        private static void Gather(List<Sim> group, IEnumerable<Sim> talking)
        {
            foreach (Sim s in talking) if (Fits(s) && !group.Contains(s) && group.Count < GroupRules.MaxMembers) group.Add(s);
        }

        // Le groupe ou ces deux Sims sont ensemble, celui qui propose en premier ; null s'ils ne se parlent pas.
        public static List<Sim> Find(Sim actor, Sim target)
        {
            if (!Main.kGroupActions || Store.sDisabled || actor == target || !Fits(actor) || !Fits(target)) return null;
            List<Sim> group = new List<Sim>();
            group.Add(actor);
            group.Add(target); // avant les autres : toujours dans la limite de huit
            bool together = false;
            Conversation talk = actor.Conversation;
            if (talk != null && talk.ContainsSim(target)) { together = true; Gather(group, talk.Members); }
            if (actor.GroupTalkIsValid && actor.GroupTalkMembers.Contains(target)) { together = true; Gather(group, actor.GroupTalkMembers); }
            if (together)
            {
                sLast = group;
                sLastUntil = EmotionEngine.Now() + MemoryHours;
                return group;
            }
            if (EmotionEngine.Now() > sLastUntil || !sLast.Contains(actor) || !sLast.Contains(target)) return null;
            if (actor.LotCurrent != target.LotCurrent || actor.GetDistanceToObject(target) > FoodRadius) return null;
            foreach (Sim s in sLast)
            {
                if (group.Contains(s) || !Fits(s) || s.LotCurrent != actor.LotCurrent || s.GetDistanceToObject(actor) > FoodRadius) continue;
                group.Add(s);
            }
            return group;
        }

        private static GroupAnswer Ask(Sim sim, Sim starter)
        {
            bool own = sim == starter || sim.IsSelectable;
            bool working = !own && (sim.Service != null || sim.SimDescription.HasActiveRole);
            SimState s = own ? null : Store.Find(sim.SimDescription.SimDescriptionId);
            return GroupRules.Answer(sim.LotCurrent == starter.LotCurrent, sim.IsSleeping,
                working || sim.InteractionQueue == null || sim.InteractionQueue.HasInteractionOfPriorityOrAbove(new InteractionPriority(InteractionPriorityLevel.High)),
                own, !own && (GroupingSituation.ShouldHardReject(sim, starter) || Feuds.Rivals(sim.SimDescription, starter.SimDescription)), s != null && s.Level == 3 && Emotions.Base((Emotion)s.Emotion) == Emotion.Angry);
        }

        // Les plats servis autour dont au moins un du groupe peut manger, le plus proche d'abord.
        public static List<ServingContainerGroup> Food(List<Sim> group)
        {
            Sim sim = group[0];
            List<ServingContainerGroup> all = new List<ServingContainerGroup>();
            foreach (ServingContainerGroup f in Sims3.Gameplay.Queries.GetObjects<ServingContainerGroup>(sim.Position, FoodRadius))
            {
                if (f.InWorld && f.LotCurrent == sim.LotCurrent && f.BeingUsedAsServingContainer && f.CanCallToMeal && !(f.Parent is BakeSaleTable) && group.Exists(delegate(Sim s) { return Eats(s, f); })) all.Add(f);
            }
            all.Sort(delegate(ServingContainerGroup a, ServingContainerGroup b) { return a.GetDistanceToObject(sim).CompareTo(b.GetDistanceToObject(sim)); });
            return all;
        }

        // Le test du jeu pour se servir : parts restantes, robots, vampires, buffet payant...
        private static bool Eats(Sim sim, ServingContainerGroup food)
        {
            GreyedOutTooltipCallback tip = null;
            return new ServingContainerGroup.ServingContainerGroup_GrabAServing.Definition().Test(sim, food, true, ref tip);
        }

        // Un vrai siege : ni toilettes, ni baignoire, ni jacuzzi.
        private static bool IsSeat(GameObject o)
        {
            return o is MultiSeatObject || o is ChairDining || o is ChairBarStool || o is PicnicTable || o is FountainSittable;
        }

        // Les places ou un Sim du groupe peut s'asseoir, et le siege de chacune.
        private static void Look(List<Sim> group, Vector3 centre, float radius, List<SeatSpot> spots, List<GameObject> seats, List<IEatingSurface> tables)
        {
            Lot lot = group[0].LotCurrent;
            bool outside = false; // pas encore invites a entrer : rester dehors
            if (lot != null && lot.IsResidentialLot) foreach (Sim s in group) if (!s.IsGreetedOnLot(lot)) outside = true;
            foreach (GameObject o in Sims3.Gameplay.Queries.GetObjects<GameObject>(centre, radius))
            {
                if (!IsSeat(o) || !o.InWorld || o.LotCurrent != lot || o.Charred || outside && !o.IsOutside) continue;
                ISittable sittable = SittingHelpers.CastToSittable(o);
                if (sittable == null || sittable.PartComponent == null) continue;
                IEatingSurface table = (o as IEatingSurface) ?? (o.Parent as IEatingSurface);
                int rank = -1;
                if (table != null)
                {
                    rank = tables.IndexOf(table);
                    if (rank < 0) { rank = tables.Count; tables.Add(table); }
                }
                foreach (PartData part in sittable.PartComponent.PartDataList.Values)
                {
                    SitData place = part as SitData;
                    if (place == null || place.Container != o) continue;
                    int sitter = place.ContainedSim == null ? -1 : group.IndexOf(place.ContainedSim);
                    if (sitter < 0 && (place.InUse || sittable.BeingUsed && !(o is IHasSeatingGroup))) continue;
                    Vector3 at = Slots.GetPositionOfSlot(o.ObjectId, (uint)place.ContainmentSlot);
                    SeatSpot spot = new SeatSpot();
                    spot.X = at.x; spot.Y = at.y; spot.Z = at.z;
                    spot.Room = o.RoomId;
                    spot.Table = rank;
                    spot.Sitter = sitter;
                    spots.Add(spot);
                    seats.Add(o);
                }
            }
        }

        private static GroupSpot Spot(Vector3 at, int room)
        {
            GroupSpot s = new GroupSpot();
            s.X = at.x; s.Y = at.y; s.Z = at.z;
            s.Room = room;
            return s;
        }

        private static Vector3 At(SeatSpot s) { return new Vector3(s.X, s.Y, s.Z); }

        // Une autre place libre tout pres, si la sienne a ete prise entre-temps.
        public static GameObject Another(Sim sim, Vector3 near, int room, out Vector3 at)
        {
            at = near;
            List<Sim> alone = new List<Sim>();
            alone.Add(sim);
            List<SeatSpot> spots = new List<SeatSpot>();
            List<GameObject> seats = new List<GameObject>();
            Look(alone, near, GroupRules.Spread, spots, seats, new List<IEatingSurface>());
            GameObject best = null;
            float far = float.MaxValue;
            for (int i = 0; i < spots.Count; i++)
            {
                float d = (At(spots[i]) - near).LengthSqr();
                if (spots[i].Room != room || d >= far) continue;
                far = d;
                best = seats[i];
                at = At(spots[i]);
            }
            return best;
        }

        public static void Start(Sim starter, Sim target, bool eating)
        {
            List<Sim> group = Find(starter, target);
            if (group == null) return;
            string asleep = "", busy = "", refuses = "";
            for (int i = group.Count - 1; i > 0; i--) // celui qui propose vient toujours
            {
                GroupAnswer answer = Ask(group[i], starter);
                if (answer == GroupAnswer.Comes) continue;
                if (answer == GroupAnswer.Asleep) Name(ref asleep, group[i]);
                else if (answer == GroupAnswer.Busy) Name(ref busy, group[i]);
                else if (answer == GroupAnswer.Refuses) Name(ref refuses, group[i]);
                group.RemoveAt(i);
            }
            string news = Line("GrpAsleep", asleep) + Line("GrpBusy", busy) + Line("GrpRefuses", refuses);
            if (group.Count < 2) { Tell(starter, news + EmotionText.Get("GrpNobody")); return; }

            List<ServingContainerGroup> food = eating ? Food(group) : new List<ServingContainerGroup>();
            if (eating && food.Count == 0) { Tell(starter, EmotionText.Get("GrpNoFood")); return; }

            // Les places.
            Vector3 middle = Vector3.Zero;
            if (eating) middle = food[0].Position;
            else
            {
                foreach (Sim s in group) middle += s.Position;
                middle = middle / (float)group.Count;
            }
            List<SeatSpot> spots = new List<SeatSpot>();
            List<GameObject> seats = new List<GameObject>();
            List<IEatingSurface> tables = new List<IEatingSurface>();
            Look(group, middle, GroupRules.SearchRadius, spots, seats, tables);
            if (!eating && spots.Count == 0) { Tell(starter, news + EmotionText.Get("GrpNoSeat")); return; }
            List<GroupSpot> members = new List<GroupSpot>();
            foreach (Sim s in group) members.Add(Spot(s.Position, s.RoomId));
            int[] seat = GroupRules.Seat(spots, members, Spot(middle, eating ? food[0].RoomId : starter.RoomId), eating);
            int first = -1; // autour de quoi rester debout
            foreach (int i in seat) if (i >= 0 && first < 0) first = i;

            // Les parts.
            int[] servings = new int[food.Count];
            bool[][] eats = new bool[group.Count][];
            for (int f = 0; f < servings.Length; f++) servings[f] = food[f].NumServingsLeft;
            for (int m = 0; m < eats.Length; m++)
            {
                eats[m] = new bool[food.Count];
                for (int f = 0; f < servings.Length; f++) eats[m][f] = Eats(group[m], food[f]);
            }
            int[] plate = GroupRules.Serve(servings, eats);

            sStarter = null;
            sOthers.Clear();
            string standing = "", hungry = "";
            for (int m = 0; m < group.Count; m++)
            {
                Sim sim = group[m];
                InteractionInstance act;
                InteractionPriority priority = new InteractionPriority(InteractionPriorityLevel.UserDirected);
                GameObject place = seat[m] < 0 ? null : seats[seat[m]];
                if (plate[m] >= 0)
                {
                    act = GroupServe.Singleton.CreateInstance(food[plate[m]], sim, priority, false, true);
                    GroupServe serve = act as GroupServe;
                    if (serve != null && place != null)
                    {
                        serve.Place = place;
                        serve.Spot = At(spots[seat[m]]);
                        serve.Table = spots[seat[m]].Table < 0 ? null : tables[spots[seat[m]].Table] as GameObject;
                    }
                }
                else
                {
                    if (eating) Name(ref hungry, sim);
                    if (place != null)
                    {
                        act = GroupSit.Singleton.CreateInstance(place, sim, priority, false, true);
                        GroupSit sit = act as GroupSit;
                        if (sit != null)
                        {
                            sit.Point = At(spots[seat[m]]);
                            if (spots[seat[m]].Sitter == m) sit.Stay();
                        }
                    }
                    else
                    {
                        GameObject near = first >= 0 ? seats[first] : eating ? (GameObject)food[0] : null;
                        act = near == null ? null : GroupStand.Singleton.CreateInstance(near, sim, priority, false, true);
                        if (!eating) Name(ref standing, sim);
                    }
                }
                if (act == null) continue;
                // D'abord noter, puis ajouter : annuler aussitot doit deja prevenir les autres.
                if (m == 0) sStarter = act; else sOthers.Add(act);
                if (sim.InteractionQueue.AddNext(act)) continue;
                if (m == 0) { sStarter = null; sOthers.Clear(); Name(ref busy, sim); Tell(starter, Line("GrpBusy", busy)); return; }
                sOthers.Remove(act); // sa file est pleine
                news += Line("GrpBusy", sim.FirstName);
            }
            Tell(starter, news + Line("GrpStanding", standing) + Line("GrpNoPlate", hungry));
        }

        private static void Name(ref string names, Sim sim) { names = names.Length == 0 ? sim.FirstName : names + ", " + sim.FirstName; }
        private static string Line(string key, string names) { return names.Length == 0 ? "" : EmotionText.Get(key, names) + "\n"; }
        private static void Tell(Sim sim, string text)
        {
            text = text.Trim();
            if (text.Length > 0) Main.Notify(sim, text, null);
        }

        // Installe, ou en train de manger : son annulation ne concerne plus que lui.
        public static void Settled(InteractionInstance act)
        {
            if (act == sStarter) { sStarter = null; sOthers.Clear(); }
            else sOthers.Remove(act);
        }

        // Celui qui a propose a change d'avis avant d'etre installe : ceux qui ne le sont pas encore s'arretent aussi.
        public static void CalledOff(InteractionInstance act)
        {
            if (act != sStarter) { sOthers.Remove(act); return; }
            sStarter = null;
            InteractionInstance[] others = sOthers.ToArray();
            sOthers.Clear();
            foreach (InteractionInstance o in others)
            {
                try
                {
                    Sim sim = o.InstanceActor;
                    if (sim != null && !sim.HasBeenDestroyed && sim.InteractionQueue != null && sim.InteractionQueue.HasInteraction(o)) sim.InteractionQueue.CancelInteraction(o, false);
                }
                catch (Exception ex) { Main.Error(ex); }
            }
        }

        // Une action qui se termine sans etre arrivee au bout. Un chemin bloque n'arrete pas les autres, une annulation si.
        public static void Ended(InteractionInstance act, bool ran)
        {
            try
            {
                Sim sim = act.InstanceActor;
                if (!ran || act.Cancelled || sim != null && sim.HasExitReason(ExitReason.UserCanceled)) CalledOff(act);
                else Settled(act);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        // Rester avec le groupe et parler, jusqu'a l'ordre suivant. Le jeu ne fait parler que les Sims en manque de compagnie ;
        // ici ils se sont reunis pour ca.
        public static void Talk(Sim sim, float minutes)
        {
            DateAndTime begin = SimClock.CurrentTime();
            int alone = 0;
            if (!(sim.Posture is SittingPosture)) sim.LoopIdle();
            sim.RegisterGroupTalk();
            try
            {
                while (sim.InteractionQueue.GetNextInteraction() == null && !sim.WaitForExitReason(Sim.kWaitForExitReasonDefaultTime, ExitReason.Default)
                    && SimClock.ElapsedTime(TimeUnit.Minutes, begin) < minutes)
                {
                    if (!ChildUtils.SimCanTalk(sim)) continue;
                    if (sim.GroupTalkIsValid)
                    {
                        alone = 0;
                        if (sim.mGroupTalk.CanMemberBeSeenBy(sim)) sim.DoGroupTalk(null, null, true);
                    }
                    else if (++alone % 5 == 0) // les autres viennent peut-etre d'arriver
                    {
                        sim.UnregisterGroupTalk();
                        sim.RegisterGroupTalk();
                    }
                }
            }
            finally { sim.UnregisterGroupTalk(); }
        }
    }

    // Aller a sa place et parler avec les autres.
    public class GroupSit : Sit
    {
        public static readonly new InteractionDefinition Singleton = new Definition();
        private bool mRan, mStays;

        [DoesntRequireTuning]
        private new sealed class Definition : InteractionDefinition<Sim, GameObject, GroupSit>
        {
            public override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair iop) { return EmotionText.Get("GrpSit"); }
            public override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !Store.sDisabled && SittingHelpers.CastToSittable(target) != null; }
        }

        public override bool Run()
        {
            mRan = true;
            int room = Target.RoomId;
            bool seated = mStays && Actor.Posture is SittingPosture && Actor.Posture.Container == Target || base.Run();
            if (!seated && !Gone())
            {
                // La place a ete prise, ou le chemin est bloque : une autre a cote, sinon debout pres des autres.
                Actor.ClearExitReasons();
                Vector3 at;
                GameObject other = Groups.Another(Actor, Point, room, out at);
                if (other != null && other != Target)
                {
                    Sit sit = Sit.Singleton.CreateInstance(other, Actor, GetPriority(), false, CancellableByPlayer) as Sit;
                    if (sit != null) { sit.Point = at; seated = sit.RunInteraction(); }
                }
                if (!seated && !Gone())
                {
                    Actor.ClearExitReasons();
                    Actor.RouteToPointRadialRange(Target.Position, 1f, 3f);
                }
            }
            if (Gone()) { Groups.Ended(this, true); return false; }
            Actor.ClearExitReasons();
            Groups.Settled(this);
            BeginCommodityUpdates();
            try { Groups.Talk(Actor, 120f); }
            finally { EndCommodityUpdates(true); }
            return true;
        }

        // Deja assis a la bonne place : sans cette condition, le jeu le ferait se lever puis se rasseoir.
        public void Stay()
        {
            mStays = true;
            ChildUtils.SetPosturePrecondition(this, CommodityKind.Sitting, CommodityKind.IsTarget);
        }

        // Annule, ou appele ailleurs : ne pas insister.
        private bool Gone() { return Cancelled || Actor.HasExitReason(ExitReason.UserCanceled | ExitReason.CanceledByScript | ExitReason.HigherPriorityNext); }

        public override void Cleanup()
        {
            Groups.Ended(this, mRan);
            base.Cleanup();
        }
    }

    // Plus de siege : rester debout pres des autres.
    public class GroupStand : Interaction<Sim, GameObject>
    {
        public static readonly InteractionDefinition Singleton = new Definition();
        private bool mRan;

        [DoesntRequireTuning]
        private sealed class Definition : InteractionDefinition<Sim, GameObject, GroupStand>
        {
            public override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair iop) { return EmotionText.Get("GrpStand"); }
            public override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !Store.sDisabled; }
        }

        public override bool Run()
        {
            mRan = true;
            if (!Actor.RouteToPointRadialRange(Target.Position, 1f, 3f)) return false;
            Actor.RouteTurnToFace(Target.Position);
            Groups.Settled(this);
            StandardEntry(false);
            BeginCommodityUpdates();
            try { Groups.Talk(Actor, 120f); }
            finally { EndCommodityUpdates(true); }
            StandardExit(false);
            return true;
        }

        public override void Cleanup()
        {
            Groups.Ended(this, mRan);
            base.Cleanup();
        }
    }

    // Prendre une part, aller a la place prevue avec l'assiette, puis manger comme d'habitude.
    public class GroupServe : ServingContainerGroup.ServingContainerGroup_GrabAServing
    {
        public static readonly new InteractionDefinition Singleton = new Definition();
        public GameObject Place, Table;
        public Vector3 Spot;
        private bool mRan;

        [DoesntRequireTuning]
        private new sealed class Definition : InteractionDefinition<Sim, ServingContainerGroup, GroupServe>
        {
            public override string GetInteractionName(Sim a, ServingContainerGroup target, InteractionObjectPair iop) { return EmotionText.Get("GrpEat"); }
            public override bool Test(Sim a, ServingContainerGroup target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !Store.sDisabled && target.HasFoodLeft(); }
        }

        private bool Gone() { return Cancelled || Actor.HasExitReason(ExitReason.UserCanceled | ExitReason.CanceledByScript | ExitReason.HigherPriorityNext); }

        public override bool Run()
        {
            mRan = true;
            bool resort = Target.Parent is ResortBuffetTable;
            bool served = base.Run();
            // A huit devant le meme plat, l'attente permise par le jeu peut etre trop courte.
            for (int i = 0; i < 3 && !served && !StandardEntryCalled && !Gone() && Target.HasFoodLeft(); i++)
            {
                Actor.ClearExitReasons();
                served = base.Run();
            }
            if (!served)
            {
                if (Gone()) { Groups.Ended(this, true); return false; }
                Groups.Settled(this);
                // Le plat est vide ou hors d'atteinte : rejoindre quand meme les autres.
                if (Place != null && !Place.HasBeenDestroyed)
                {
                    GroupSit sit = GroupSit.Singleton.CreateInstance(Place, Actor, GetPriority(), false, true) as GroupSit;
                    if (sit != null) { sit.Point = Spot; Actor.InteractionQueue.PushAsContinuation(sit, false); }
                }
                return false;
            }
            Groups.Settled(this);
            IEdible plate = Actor.GetObjectInRightHand() as IEdible;
            if (plate == null) return true;
            if (Place != null && !Place.HasBeenDestroyed) Settle();
            if (Gone()) return false; // le jeu lui fait poser son assiette
            Actor.ClearExitReasons();
            // Sans place, le jeu en choisit une, comme pour un repas normal.
            Actor.InteractionQueue.PushAsContinuation(resort ? EatHeldFood.EatResortFoodSingleton : EatHeldFood.Singleton, plate, false);
            return true;
        }

        private void Settle()
        {
            InteractionInstance go;
            if (Table != null && !Table.HasBeenDestroyed) go = SitHereForEating.Singleton.CreateInstance(Table, Actor, GetPriority(), true, CancellableByPlayer);
            else
            {
                go = Sit.Singleton.CreateInstance(Place, Actor, GetPriority(), true, CancellableByPlayer);
                Sit sit = go as Sit;
                if (sit != null) sit.Point = Spot;
            }
            if (go != null) go.RunInteraction();
        }

        public override void Cleanup()
        {
            Groups.Ended(this, mRan);
            base.Cleanup();
        }
    }

    // Clic sur un Sim avec qui on parle > Amical > S'asseoir en groupe, Manger en groupe.
    public class GroupAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, GroupAction>
        {
            public readonly bool Offered, Eating;
            private readonly string mMenu = "";

            public Definition() { }
            private Definition(bool eating, string menu) { Offered = true; Eating = eating; mMenu = menu; }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (Groups.Find(a, target) == null) return;
                string menu = EmotionMenu.Category(MoveMenu.Friendly) ?? "";
                results.Add(new InteractionObjectPair(new Definition(false, menu), target, iop.Tuning));
                results.Add(new InteractionObjectPair(new Definition(true, menu), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return mMenu.Length == 0 ? new string[0] : new string[] { mMenu }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get(Eating ? "GrpEat" : "GrpSit"); }

            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip)
            {
                List<Sim> group = isAutonomous || !Offered ? null : Groups.Find(a, target);
                if (group == null) return false;
                if (!Eating || Groups.Food(group).Count > 0) return true;
                tip = CreateTooltipCallback(EmotionText.Get("GrpNoFood"));
                return false;
            }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) Groups.Start(Actor, Target, d.Eating);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }
}
