using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace EmotionsTS3
{
    // Chiens et chats adultes : ils viennent vers un proche qui va mal, et se cachent quand on crie.
    // Tous les gestes sont ceux du jeu. Sans Animaux & Cie, Active est faux et rien ici ne s'execute.
    public static class Pets
    {
        public const float Quarrel = 30f, Shout = 60f, Fight = 45f; // bruit : chance en % d'effrayer un animal ordinaire. Une bagarre compte deux fois, une par Sim
        private const int kComfort = 1, kFright = 2;
        private const float kStayMinutes = 20f; // comme un animal qui accueille son maitre (PetGreetSim)
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        public static bool Active { get { return Main.kPets && !Store.sDisabled && GameUtils.IsInstalled(ProductVersion.EP5); } }

        private static bool Fits(Sim pet)
        {
            return pet != null && !pet.HasBeenDestroyed && pet.SimDescription != null && pet.InteractionQueue != null
                && (pet.IsCat || pet.IsADogSpecies) && pet.SimDescription.AdultOrAbove && !pet.IsSleeping
                && !(pet.Posture is BeingCarriedPetPosture) && !(pet.Posture is SittingInBoat);
        }

        private static PetNature NatureOf(Sim pet)
        {
            TraitManager t = pet.TraitManager;
            PetNature n = PetNature.None;
            if (Tastes.Any(t, TraitNames.FriendlyPet, TraitNames.LoyalPet, TraitNames.GentlePet)) n |= PetNature.Warm;
            if (Tastes.Any(t, TraitNames.IndependentPet, TraitNames.MeanPet, TraitNames.CluelessPet)) n |= PetNature.Distant;
            if (Tastes.Any(t, TraitNames.SkittishPet, TraitNames.ShyPet, TraitNames.NervousPet)) n |= PetNature.Timid;
            if (Tastes.Any(t, TraitNames.AggressivePet, TraitNames.BravePet)) n |= PetNature.Bold;
            return n;
        }

        // ----- Consoler -----

        private static bool NeedsComfort(Sim sim)
        {
            if (!EmotionEngine.CanFeel(sim) || sim.IsSleeping) return false;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            return s != null && s.Level >= 2 && PetRules.Soothes((Emotion)s.Emotion);
        }

        // Un seul animal a la fois, et seulement s'il n'a rien a faire.
        public static void Consider(Sim sim)
        {
            if (!Active || !NeedsComfort(sim)) return;
            Lot lot = sim.LotCurrent;
            float now = EmotionEngine.Now();
            ulong id = sim.SimDescription.SimDescriptionId;
            if (lot == null || lot.IsWorldLot || !sClock.Ready(id, kComfort, now)) return;
            SimState s = Store.Get(id);
            foreach (Sim pet in new List<Sim>(lot.GetAnimals()))
            {
                if (!Fits(pet) || pet.InteractionQueue.Count > 0 || !AutonomyRestrictions.IsLocalAutonomyEnabled(pet)) continue;
                if (!sClock.Ready(pet.SimDescription.SimDescriptionId, kComfort, now)) continue;
                Relationship rel = Relationship.Get(pet, sim, false);
                if (rel == null || !RandomUtil.RandomChance(PetRules.ComfortChance((Emotion)s.Emotion, s.Level, rel.LTR.Liking, NatureOf(pet)))) continue;
                InteractionInstance i = PetComfort.Singleton.CreateInstance(sim, pet, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
                if (i == null || !i.Test() || !pet.InteractionQueue.Add(i)) continue;
                // Meme s'il n'arrive pas jusqu'au Sim, attendre un peu avant le prochain essai.
                sClock.Use(id, kComfort, now, 1f);
                sClock.Use(pet.SimDescription.SimDescriptionId, kComfort, now, 1f);
                return;
            }
        }

        // Le trajet et le geste, dans la tache de l'animal.
        public static bool Comfort(Sim pet, Sim sim, PetComfort action)
        {
            if (!Active || !NeedsComfort(sim)) return false;
            if (!pet.RouteToDynamicObjectRadius(sim, 0.7f, 1.5f, null, null)) return false;
            if (!Active || !NeedsComfort(sim)) return false; // l'emotion est passee pendant le trajet
            pet.RouteTurnToFace(sim.Position);
            action.StandardEntry();
            try
            {
                // Le petit geste doux s'il existe pour cet animal, sinon celui de son caractere.
                if (pet.IdleManager != null && pet.IdleManager.TestReactionAnimation(ReactionTypes.PositivePetQuiet, false, false))
                    pet.PlayReaction(ReactionTypes.PositivePetQuiet, ReactionSpeed.ImmediateWithoutOverlay);
                else PetReactions.ReactPositivePet.PlayPositiveReaction(pet);
            }
            finally { action.StandardExit(); }
            if (pet.HasExitReason(ExitReason.UserCanceled) || !EmotionEngine.CanFeel(sim)) return false;
            Complete(pet, sim);
            if (!Answer(sim, pet)) Stay(pet, sim);
            return true;
        }

        public static void Complete(Sim pet, Sim sim)
        {
            float now = EmotionEngine.Now();
            ulong id = sim.SimDescription.SimDescriptionId;
            SimState s = Store.Get(id);
            if (s.Level == 0 || !PetRules.Soothes((Emotion)s.Emotion)) return;
            sClock.Use(id, kComfort, now, PetRules.ComfortCooldown);
            sClock.Use(pet.SimDescription.SimDescriptionId, kComfort, now, PetRules.ComfortCooldown);
            ActionEffects.Calm(s, 0.6f, 5f);
            Drama.AddPressure(s, -10f);
            Feelings.Add(s, Emotion.Happy, 1.5f, 3f, EmotionText.Get("PetLabel", pet.FirstName));
            Relationship rel = Relationship.Get(pet, sim, true);
            if (rel != null) rel.LTR.UpdateLiking(4f);
            if (sim.IsSelectable || pet.IsSelectable) Main.Notify(sim, EmotionText.Get("PetComforts", pet.FirstName, sim.FirstName), EmotionStyle.Icon(Emotion.Happy, 1));
            EmotionEngine.Update(sim);
        }

        // Un Sim inoccupe lui parle, avec l'interaction du jeu.
        private static bool Answer(Sim sim, Sim pet)
        {
            if (!sim.SimDescription.TeenOrAbove || sim.InteractionQueue == null || sim.InteractionQueue.Count > 0) return false;
            if (!AutonomyRestrictions.IsLocalAutonomyEnabled(sim) || ActionData.Get("Talk To Pet") == null) return false;
            InteractionInstance i = Sim.TalkToPet.Singleton.CreateInstance(pet, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }

        // Sinon, l'animal reste pres de lui un moment.
        private static void Stay(Sim pet, Sim sim)
        {
            InteractionInstance i = new Sim.PetFollow.Definition(0.2f, 2f, kStayMinutes, null, null)
                .CreateInstance(sim, pet, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            if (i != null && i.Test()) pet.InteractionQueue.AddNextIfPossible(i);
        }

        // ----- Avoir peur -----

        // Quelqu'un crie : les animaux de la piece se cachent, ou grondent s'ils sont hardis.
        public static void OnNoise(Sim loud, float noise)
        {
            Little.OnNoise(loud); // les bebes et bambins de la piece aussi, meme sans animaux
            if (!Active || !EmotionEngine.CanFeel(loud)) return;
            Lot lot = loud.LotCurrent;
            if (lot == null || lot.IsWorldLot) return;
            float now = EmotionEngine.Now();
            foreach (Sim pet in new List<Sim>(lot.GetAnimals()))
            {
                try
                {
                    if (!Fits(pet) || pet.RoomId != loud.RoomId || Busy(pet)) continue;
                    ulong id = pet.SimDescription.SimDescriptionId;
                    if (!sClock.Ready(id, kFright, now)) continue;
                    PetFright fright = PetRules.Fright(noise, NatureOf(pet), RandomUtil.GetFloat(0f, 100f));
                    if (fright == PetFright.None) continue;
                    sClock.Use(id, kFright, now, PetRules.FrightCooldown);
                    bool hidden = fright == PetFright.Hide && Hide(pet);
                    if (!hidden) PetStartleBehavior.StartlePet(pet, StartleType.Fight, Origin.None, loud, false,
                        fright == PetFright.Stand ? PetStartleReactionType.CatDogAggressive : PetStartleReactionType.CatDogCoward);
                    if (hidden && pet.IsSelectable) Main.Notify(pet, EmotionText.Get("PetHides", pet.FirstName, loud.FirstName), EmotionStyle.Icon(Emotion.Scared, 1));
                }
                catch (Exception ex) { Main.Error(ex); } // un animal abime n'arrete pas les autres
            }
        }

        // Le joueur ou le jeu lui a demande quelque chose : ne pas l'interrompre.
        private static bool Busy(Sim pet)
        {
            InteractionInstance head = pet.InteractionQueue.GetHeadInteraction();
            return head != null && (!head.Autonomous || pet.InteractionQueue.Count > 1 || head is Sim.HideUnderObject || head is Sim.PetStartle
                || head.GetPriority().Level >= InteractionPriorityLevel.High);
        }

        // Sous le lit ou le canape le plus proche, comme devant un feu (ReactToFire.TryHideUnderSofa).
        private static bool Hide(Sim pet)
        {
            if (pet.IsOutside || !AutonomyRestrictions.IsLocalAutonomyEnabled(pet)) return false;
            List<GameObject> all = new List<GameObject>();
            foreach (GameObject o in pet.LotCurrent.GetObjects<GameObject>())
                if (o != null && !o.Charred && !o.InInventory && !o.IsOutside && (o is IBed || o.Sittable != null) && o.CanPetSitUnder) all.Add(o);
            all.Sort(delegate(GameObject a, GameObject b) { return pet.GetDistanceToObjectSquared(a).CompareTo(pet.GetDistanceToObjectSquared(b)); });
            foreach (GameObject o in all)
            {
                InteractionInstance i = Sim.HideUnderObject.Singleton.CreateInstance(o, pet, new InteractionPriority(InteractionPriorityLevel.High), true, true);
                if (i != null && i.Test()) return pet.InteractionQueue.AddNext(i);
            }
            return false;
        }
    }

    public class PetComfort : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, Sim, PetComfort>
        {
            public Definition() { }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return EmotionText.Get("PetComfort", target.FirstName); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return Pets.Active && a != target && a.IsPet && !target.IsPet; }
        }

        public override bool Run()
        {
            try { return Pets.Comfort(Actor, Target, this); }
            catch (ResetException) { throw; } // le jeu reinitialise l'animal : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
