using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Toys;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Emotions des bebes et des bambins. Regles dans LittleCore.cs.
    // Ils ont leur propre calcul, volontairement court : EmotionEngine.CanFeel reste faux pour eux, donc ni activite, ni menu,
    // ni souvenir, ni rumeur, ni envie prevus pour les plus grands. Seul l'affichage leur est ouvert (EmotionEngine.HasMood).
    public static class Little
    {
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        // Un bebe ou un bambin, que le reglage soit actif ou non.
        public static bool Is(Sim sim)
        {
            return sim != null && !sim.HasBeenDestroyed && sim.SimDescription != null && sim.BuffManager != null
                && sim.SimDescription.IsHuman && sim.SimDescription.ToddlerOrBelow && !sim.SimDescription.IsEP11Bot;
        }

        public static bool Feels(Sim sim) { return Main.kLittleOnes && Is(sim); }

        private static ulong IdOf(Sim sim) { return sim.SimDescription.SimDescriptionId; }

        // ----- Calcul -----

        public static void Update(Sim sim)
        {
            SimState state = Main.kLittleOnes ? Store.Get(IdOf(sim)) : Store.Find(IdOf(sim));
            if (state == null) return;
            float now = EmotionEngine.Now();
            if (!Main.kLittleOnes || sim.IsSleeping)
            {
                bool asleep = Main.kLittleOnes;
                if (state.Asleep == asleep && state.Level == 0) return;
                state.Asleep = asleep;
                state.Level = state.Secondary = 0;
                state.DistressSince = 0f;
                EmotionEngine.Show(sim, state, false);
                return;
            }
            state.Asleep = false;
            float hours = state.LastUpdate < 0f ? 0f : now - state.LastUpdate;
            bool baby = sim.SimDescription.Baby;

            List<Contribution> list = new List<Contribution>();
            foreach (BuffInstance buff in sim.BuffManager.Buffs)
            {
                if (buff == null || EmotionBuff.IsOurs(buff.BuffGuid)) continue;
                Contribution c = EmotionMap.Classify(sim, buff);
                if (c != null) list.Add(c);
            }
            Drama.BeginRoom(sim);
            try { Drama.AddContagion(sim, list); }
            finally { Drama.EndRoom(); }
            HomeMood.AddContribution(sim, list);
            Feelings.AddContributions(state, now, list);
            LittleRules.KeepSuitable(list, baby);
            foreach (Contribution c in list) c.Weight *= EmotionEngine.TraitFactor(sim, state, c.Emotion);

            ResolverSettings settings = EmotionEngine.Settings();
            Emotion before = LittleRules.Suit((Emotion)state.Emotion, baby);
            settings.Personal(EmotionEngine.LingerFactor(sim, before));
            EmotionResult r = EmotionResolver.Resolve(list, before, state.Score, hours, settings);

            state.LastUpdate = now;
            state.Score = r.Score;
            state.Emotion = (int)r.Primary;
            state.Level = Math.Min(r.Level, LittleRules.MaxLevel);
            state.Secondary = (int)r.Secondary;
            if (r.Cause.Length > 0) state.Cause = r.Cause;
            else if (before != r.Primary || state.Cause == null) state.Cause = "";
            EmotionEngine.Show(sim, state, r.Lingering);

            // Un tout-petit heureux rechauffe la maison. Ses larmes ne la plombent pas : elles touchent deja ses parents.
            if (EmotionResolver.IsPleasant(r.Primary)) HomeMood.Radiate(sim, state);

            if (!LittleRules.Distressed(r.Primary, state.Level)) state.DistressSince = 0f;
            else if (state.DistressSince <= 0f) state.DistressSince = Math.Max(0.01f, now);
            else if (now - state.DistressSince >= LittleRules.GuiltAfter) Blame(sim);
        }

        // ----- Ses parents -----

        private static bool IsParent(Sim parent, Sim small)
        {
            return parent != small && EmotionEngine.CanFeel(parent) && parent.SimDescription.TeenOrAbove && parent.SimDescription.Genealogy != null
                && small.SimDescription.Genealogy != null && small.SimDescription.Genealogy.IsParentOrStepParent(parent.SimDescription.Genealogy);
        }

        // Detresse qui dure : ceux de ses parents qui sont a la maison, eveilles, s'en veulent.
        private static void Blame(Sim small)
        {
            if (small.Household == null || small.LotCurrent == null || small.LotCurrent.IsWorldLot) return;
            foreach (Sim parent in small.Household.Sims)
                if (!parent.IsSleeping && parent.LotCurrent == small.LotCurrent && IsParent(parent, small))
                    Feelings.Add(Store.Get(IdOf(parent)), Emotion.Guilty, 2f, 2f, EmotionText.Get("LittleGuilt", small.FirstName));
        }

        // Ce que ressent un parent devant son tout-petit. Un seul compte : des triples ne triplent pas l'inquietude.
        public static void AddContributions(Sim parent, List<Contribution> list)
        {
            if (!Main.kLittleOnes || parent.Household == null || !parent.SimDescription.TeenOrAbove || parent.LotCurrent == null || parent.LotCurrent.IsWorldLot) return;
            foreach (Sim small in parent.Household.Sims)
            {
                if (small.LotCurrent != parent.LotCurrent || small.RoomId != parent.RoomId || !Feels(small) || !IsParent(parent, small)) continue;
                SimState s = Store.Find(IdOf(small));
                if (s == null) continue;
                Emotion e = LittleRules.ParentFeels((Emotion)s.Emotion, s.Level, parent.BuffManager.HasElement(BuffNames.CryingBaby));
                if (e == Emotion.Fine) continue;
                list.Add(new Contribution(EmotionText.Get(e == Emotion.Happy ? "LittleJoy" : "LittleWorry", small.FirstName), e, LittleRules.ParentWeight, false));
                return;
            }
        }

        // ----- Ce qui lui arrive -----

        public static void Listen()
        {
            if (!Main.kLittleOnes) return;
            // L'acteur est l'adulte.
            Hear(EventTypeId.kBabyToddlerSnuggle, Care.Snuggle);
            Hear(EventTypeId.kRockWithBabyInRockingChair, Care.Rock);
            Hear(EventTypeId.kToddlerChat, Care.Chat);
            Hear(EventTypeId.kToddlerTickle, Care.Tickle);
            Hear(EventTypeId.kToddlerTossInAir, Care.Toss);
            Hear(EventTypeId.kStoleCandyFromBaby, Care.CandyStolen);
            Later.Listen(EventTypeId.kSkillLevelUp, new ProcessEventDelegate(delegate(Event e)
            {
                try
                {
                    HasGuidEvent<SkillNames> skill = e as HasGuidEvent<SkillNames>;
                    if (skill != null && (skill.Guid == SkillNames.PottyTrain || skill.Guid == SkillNames.LearnToWalk || skill.Guid == SkillNames.LearnToTalk)) Progress(e.Actor as Sim);
                }
                catch (Exception ex) { Main.Error(ex); }
                return ListenerAction.Keep;
            }));
        }

        private static void Hear(EventTypeId id, Care care)
        {
            Later.Listen(id, new ProcessEventDelegate(delegate(Event e)
            {
                try { Happened(e.TargetObject as Sim, care, e.Actor as Sim); }
                catch (Exception ex) { Main.Error(ex); }
                return ListenerAction.Keep;
            }));
        }

        // Marcher, parler, aller au pot : il est fier, et ses parents aussi.
        public static void Progress(Sim small)
        {
            if (!Happened(small, Care.Progress, null) || small.Household == null) return;
            foreach (Sim parent in small.Household.Sims)
                if (IsParent(parent, small)) Feelings.Add(Store.Get(IdOf(parent)), Emotion.Proud, 2.5f, 4f, EmotionText.Get("LittleProud", small.FirstName));
        }

        // Faux si rien n'a compte.
        public static bool Happened(Sim small, Care care, Sim by)
        {
            if (Store.sDisabled || !Feels(small)) return false;
            ulong id = IdOf(small);
            float now = EmotionEngine.Now();
            if (!sClock.Ready(id, (int)care, now)) return false;
            sClock.Use(id, (int)care, now, LittleRules.Pause);
            CareRule rule = LittleRules.Of(care);
            SimState state = Store.Get(id);
            if (rule.Soothes)
            {
                state.Feelings.RemoveAll(delegate(Feeling f) { return LittleRules.Soothed((Emotion)f.Emotion); });
                if (LittleRules.Soothed((Emotion)state.Emotion)) state.Score = 0f;
            }
            Feelings.Add(state, rule.Feels, rule.Weight, rule.Hours, EmotionText.Get("LittleCause" + (int)care, by == null ? EmotionText.Get("SomeoneClose") : by.FirstName));
            EmotionEngine.Update(small);
            return true;
        }

        // Quelqu'un crie ou se bat dans la piece.
        public static void OnNoise(Sim loud)
        {
            if (!Main.kLittleOnes || loud == null || loud.LotCurrent == null || loud.LotCurrent.IsWorldLot) return;
            IEnumerable<Sim> here = loud.LotCurrent.GetSims();
            if (here == null) return;
            foreach (Sim small in new List<Sim>(here))
                if (Feels(small) && small != loud && !small.IsSleeping && small.RoomId == loud.RoomId) Happened(small, Care.Noise, loud);
        }

        // Le jeu n'envoie aucun evenement pour ces moments : regarder, chaque minute, ce que fait le foyer joue.
        public static void Watch()
        {
            if (!Main.kLittleOnes) return;
            Household home = Household.ActiveHousehold;
            if (home == null) return;
            List<Sim> all = home.Sims;
            bool any = false;
            foreach (Sim sim in all) if (Is(sim)) { any = true; break; }
            if (!any) return;
            foreach (Sim sim in new List<Sim>(all))
            {
                try { See(sim, sim == null || sim.HasBeenDestroyed || sim.InteractionQueue == null ? null : sim.InteractionQueue.GetCurrentInteraction()); }
                catch (Exception ex) { Main.Error(ex); } // un Sim abime n'arrete pas les autres
            }
        }

        public static void See(Sim sim, InteractionInstance now)
        {
            if (now == null) return;
            if (Is(sim))
            {
                TimedCry cry = now as TimedCry;
                if (cry != null)
                {
                    // StolenCandy a deja son evenement ; les pleurs de faim ou de fatigue, leur moodlet.
                    if ((cry.mCryingReasons & IdleManager.CryingReasons.Fell) != 0) Happened(sim, Care.Fell, null);
                    else if ((cry.mCryingReasons & IdleManager.CryingReasons.Scared) != 0) Happened(sim, Care.Startled, null);
                }
                else if (now is ToyBoxToy.PlayWith || now is ToyPegBox.Play || now is Xylophone.Play) Happened(sim, Care.Toy, null);
            }
            else if (now is PlayWith || now is PlayPeekAboo) Happened(now.Target as Sim, Care.Play, sim);
            else if (now is ToddlerHug) Happened(now.Target as Sim, Care.Hug, sim);
        }

        // ----- Affichage -----

        // Il reclame quelque chose : le jeu le signale deja par la couleur de son portrait, a laisser telle quelle.
        public static bool Crying(Sim sim) { return Is(sim) && sim.IdleManager != null && (sim.IdleManager.IsCryingOnLot || sim.IdleManager.IsCryingOnRoom); }

        // Ce que dit l'infobulle, a la place des competences d'un plus grand.
        public static string Effect(Emotion e) { return EmotionText.Get("LittleEffect" + (int)Emotions.Base(e)); }

        public static string Journal(Sim sim, SimState s)
        {
            string text = EmotionText.Get("Now", sim.FirstName, s.Asleep
                ? EmotionText.Get(sim.IsFemale ? "AsleepF" : "AsleepM")
                : EmotionText.Name(s.Level > 0 ? (Emotion)s.Emotion : Emotion.Fine, s.Level, sim.IsFemale));
            if (s.Level > 0)
            {
                if (s.Cause.Length > 0) text += "\n" + EmotionText.Get("MainCause", s.Cause);
                if (s.Secondary != 0) text += "\n" + EmotionText.Get("Mixed", EmotionText.Name((Emotion)s.Secondary, 1, sim.IsFemale));
                text += "\n\n" + Effect((Emotion)s.Emotion);
            }
            if (HomeMood.Applies(sim.LotCurrent)) text += "\n\n" + EmotionText.Get("HomeNow", HomeMood.Name(EmotionResolver.HomeLevel(Store.LotMood(sim.LotCurrent.LotId))));
            return text + (Growth.Young(sim) ? "\n" + Growth.Journal(sim, s) : "");
        }
    }
}
