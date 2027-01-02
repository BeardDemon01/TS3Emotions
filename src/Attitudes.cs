using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;

namespace EmotionsTS3
{
    // L'attente debout de chaque emotion qui a sa demarche. Le jeu choisit lui-meme ses attentes, et il en connait
    // une liste par moodlet : celles du mod s'y ajoutent, et le jeu les joue et les interrompt comme les siennes.
    public static class Idles
    {
        public static string Clip(Emotion e) { return "a_EmotionsTS3_Idle_" + Emotions.Base(e) + "_x"; }

        public static void Register()
        {
            Dictionary<long, IdleAnimationInfo> all = IdleManager.sBuffIdleAnimations;
            if (all == null) return;
            for (int i = 1; i < EmotionResolver.Count; i++)
            {
                Emotion e = (Emotion)i;
                long guid = (long)EmotionBuff.GuidOf(e);
                if (Walks.Style(e, 3) == null || all.ContainsKey(guid) || !Clips.Exists(Clip(e))) continue;
                Dictionary<ScriptPosture, string> names = new Dictionary<ScriptPosture, string>();
                names[ScriptPosture.Standing] = Clip(e);
                IdleInfo info = new IdleInfo(names, "", null, 100, null, false, false, false, false, TraitNames.Unknown, null, false, false,
                    null, ThoughtBalloonAxis.kNeutral, AwarenessLevel.Unset, CASAGSAvailabilityFlags.None, false, new List<ReactionTypes>(),
                    false, false, Role.RoleType.None, ProductVersion.BaseGame, true, true);
                info.ProceduralTest = typeof(Idles).GetMethod("Fits", BindingFlags.Public | BindingFlags.Static);
                all.Add(guid, new IdleAnimationInfo(info));
            }
        }

        // Appele par le jeu quand il choisit une attente. Jamais deux fois de suite la meme : il en prend alors une a lui.
        public static bool Fits(Sim sim)
        {
            if (Store.sDisabled || sim == null || sim.SimDescription == null || !Walks.Fits(sim.SimDescription)) return false;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            if (state == null || Walks.Style((Emotion)state.Emotion, state.Level) == null) return false;
            return sim.IdleManager == null || sim.IdleManager.LastIdle != Clip((Emotion)state.Emotion);
        }
    }

    // Dans un escalier, le jeu oublie la demarche du Sim : il joue les memes pas pour tous. Ses pas sont gardes, cales sur
    // les marches, et le haut du corps de l'emotion se pose par-dessus, comme les gestes que le jeu superpose a la marche.
    // La demarche triste a plat est faite de la meme facon.
    public static class StairWalks
    {
        // Ce que l'on attend d'un Sim dont le trajet passe par un escalier.
        internal class Trip
        {
            public readonly List<ObjectGuid> Stairs = new List<ObjectGuid>();
            public float Until;               // minute de jeu : passee cette heure, on n'attend plus
            public ObjectGuid On = ObjectGuid.InvalidObjectGuid; // l'escalier, ou le Sim lui-meme quand il marche a plat
            public float Again;               // minute de jeu ou relancer l'animation, qui a une fin
            public StateMachineClient Machine;
            public Sim Sim;                   // celui dont le regard a ete coupe
        }

        private const float kPatience = 30f;
        // A plat : l'animation dure 48 secondes, soit 48 minutes de jeu. La relancer juste avant la fin.
        private const float kLoop = 46f;
        public const string Flat = "a_EmotionsTS3_Walk_Sad_x";
        // Par SimDescription : le jeu peut remplacer l'objet Sim.
        internal static readonly Dictionary<ulong, Trip> sTrips = new Dictionary<ulong, Trip>();
        private static ObjectGuid sTask = ObjectGuid.InvalidObjectGuid;

        public static string Clip(string style, bool up) { return "a_EmotionsTS3_Stairs" + (up ? "Up" : "Down") + "_" + style + "_x"; }

        public static void Start()
        {
            Stop();
            Route.PostPlanCallback += new Route.PostPlanDelegate(OnPlan);
        }

        public static void Stop()
        {
            Route.PostPlanCallback -= new Route.PostPlanDelegate(OnPlan);
            if (sTask != ObjectGuid.InvalidObjectGuid) Simulator.DestroyObject(sTask);
            sTask = ObjectGuid.InvalidObjectGuid;
            foreach (Trip t in sTrips.Values) End(t);
            sTrips.Clear();
        }

        // Le jeu vient de calculer un trajet, pour n'importe quel Sim : sortir au plus vite si rien n'est a faire.
        private static void OnPlan(Route r, string type, string result)
        {
            try
            {
                if (Store.sDisabled || !Main.kWalkStyles || r == null || r.Follower == null || !r.PlanResult.Succeeded()) return;
                Sim sim = r.Follower.Target as Sim;
                if (sim == null || sim.SimDescription == null || StyleOf(sim) == null) return;
                Trip trip = null;
                if (Main.kSadPace > 0 && StyleOf(sim) == "Sad" && !sTrips.TryGetValue(sim.SimDescription.SimDescriptionId, out trip)) trip = new Trip();
                uint count = r.GetNumPaths();
                for (uint i = 0; i < count; i++)
                {
                    ObjectGuid id = r.GetPathData(i).ObjectId;
                    if (id == ObjectGuid.InvalidObjectGuid || id.ObjectFromId<Stairs>() == null) continue;
                    if (trip == null && !sTrips.TryGetValue(sim.SimDescription.SimDescriptionId, out trip)) trip = new Trip();
                    if (!trip.Stairs.Contains(id)) trip.Stairs.Add(id);
                }
                if (trip == null) return;
                trip.Until = Now() + kPatience;
                sTrips[sim.SimDescription.SimDescriptionId] = trip;
                if (sTask == ObjectGuid.InvalidObjectGuid) sTask = Simulator.AddObject(new StairTask());
            }
            catch (ResetException) { throw; }
            catch (Exception ex) { Main.Error(ex); } // le trajet du Sim continue
        }

        private static float Now() { return SimClock.ElapsedTime(TimeUnit.Minutes); }

        private static string StyleOf(Sim sim)
        {
            if (!Walks.Fits(sim.SimDescription)) return null;
            SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
            return state == null ? null : Walks.Style((Emotion)state.Emotion, state.Level);
        }

        // L'escalier que le Sim traverse en ce moment : le jeu y note chaque Sim pendant la traversee.
        private static Stairs Crossing(Sim sim, Trip trip)
        {
            foreach (ObjectGuid id in trip.Stairs)
            {
                Stairs s = id.ObjectFromId<Stairs>();
                Stairs.StairsPortalComponent portal = s == null ? null : s.StairsPortal;
                if (portal != null && portal.mSleepingTasks != null && portal.mSleepingTasks.ContainsKey(sim.ObjectId)) return s;
            }
            return null;
        }

        private static bool Climbs(Sim sim, Stairs s)
        {
            float bottom = s.GetPositionOfSlot(Stairs.RoutingSlots.Stairs_Bottom0).y, top = s.GetPositionOfSlot(Stairs.RoutingSlots.Stairs_Top0).y;
            return sim.Position.y < (bottom + top) / 2f;
        }

        // Il marche a plat, sans rien porter, du pas demande par le mod : ni en voiture, ni a la nage, ni avec une autre demarche.
        private static bool WalksSadly(Sim sim)
        {
            if (Main.kSadPace <= 0 || !sim.IsRouting || sim.Posture == null || sim.Posture != sim.Standing || StyleOf(sim) != "Sad") return false;
            // Une conversation ou un geste du jeu par-dessus la marche passe d'abord : la tristesse s'efface, puis revient.
            if (sim.Conversation != null || sim.OverlayComponent != null && sim.OverlayComponent.mActiveOverlayInstances != null && sim.OverlayComponent.mActiveOverlayInstances.Count > 0) return false;
            SimRoutingComponent r = sim.SimRoutingComponent;
            Sim.WalkStyle want = Main.kSadPace == 1 ? Sim.WalkStyle.Walk : Sim.WalkStyle.FastWalk;
            if (r == null || r.SimWalkStyle != want) return false;
            Sim.WalkStyle now = r.CurrentWalkStyle; // Walk aussi pendant une porte
            return now == want || now == Sim.WalkStyle.Walk;
        }

        // Rend faux quand il n'y a plus rien a attendre de ce Sim.
        private static bool Follow(Sim sim, Trip trip)
        {
            Stairs now = Crossing(sim, trip);
            ObjectGuid place = now != null ? now.ObjectId : WalksSadly(sim) ? sim.ObjectId : ObjectGuid.InvalidObjectGuid;
            if (place != ObjectGuid.InvalidObjectGuid && place == trip.On && Now() < trip.Again)
            {
                trip.Until = Math.Max(trip.Until, Now() + 1f);
                return true;
            }
            End(trip);
            if (place == ObjectGuid.InvalidObjectGuid)
            {
                if (sim.IsRouting) trip.Until = Math.Max(trip.Until, Now() + 1f);
                return Now() < trip.Until;
            }
            trip.On = place; // un seul essai par escalier
            trip.Again = now != null ? float.MaxValue : Now() + kLoop;
            string style = StyleOf(sim);
            if (style == null || sim.Posture == null || !sim.Posture.AllowsOverlays()) return true;
            string clip = now == null ? Flat : Clip(style, Climbs(sim, now));
            if (!Clips.Exists(clip)) return true;
            if (now != null && sim.OverlayComponent != null) sim.OverlayComponent.StopAllOverlays(); // un geste deja lance prendrait le dessus
            StateMachineClient machine = OverlayData.GetGenericStateMachine(sim, false, false, true, true);
            if (machine == null) return true;
            trip.Machine = machine;
            trip.Sim = sim;
            if (sim.LookAtManager != null) sim.LookAtManager.DisableLookAts(); // sinon il releve la tete pour regarder autour
            machine.SetProductVersion(ProductVersion.BaseGame);
            machine.SetParameter("AnimClipName", clip);
            machine.RequestState(false, "x", "OverlayUpperBody");
            return true;
        }

        private static void End(Trip trip)
        {
            StateMachineClient machine = trip.Machine;
            Sim sim = trip.Sim;
            trip.On = ObjectGuid.InvalidObjectGuid;
            trip.Machine = null;
            trip.Sim = null;
            if (machine == null) return;
            try { machine.Dispose(); } catch (Exception ex) { Log.Error(ex); } // le jeu arrete ainsi ses propres gestes superposes
            try { if (sim != null && !sim.HasBeenDestroyed && sim.LookAtManager != null) sim.LookAtManager.EnableLookAts(); }
            catch (Exception ex) { Log.Error(ex); }
        }

        // Ne tourne que pendant qu'un Sim concerne a un escalier sur son chemin, ou marche tristement.
        public class StairTask : Task
        {
            public StairTask() { }

            public override void Simulate()
            {
                while (sTask == ObjectId && sTrips.Count > 0)
                {
                    foreach (ulong id in new List<ulong>(sTrips.Keys))
                    {
                        Trip trip;
                        if (!sTrips.TryGetValue(id, out trip)) continue;
                        bool more = false;
                        try
                        {
                            SimDescription d = Store.sDisabled ? null : SimDescription.Find(id);
                            Sim sim = d == null ? null : d.CreatedSim;
                            more = sim != null && !sim.HasBeenDestroyed && Follow(sim, trip);
                        }
                        catch (ResetException) { throw; }
                        catch (Exception ex) { Main.Error(ex); }
                        if (more) continue;
                        End(trip);
                        sTrips.Remove(id);
                    }
                    Simulator.Sleep(3);
                }
                if (sTask == ObjectId) sTask = ObjectGuid.InvalidObjectGuid;
                Simulator.DestroyObject(ObjectId);
            }
        }
    }
}
