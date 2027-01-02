using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    public static class EmotionEngine
    {
        internal static ResolverSettings Settings()
        {
            ResolverSettings s = new ResolverSettings();
            s.Stacking = Main.kStacking;
            s.ComfortCap = Main.kComfortCap;
            s.SwitchMargin = Main.kSwitchMargin;
            s.HalfLifeHours = Main.kHalfLifeHours;
            s.Apply((Pace)Store.sPace);
            return s;
        }

        public static float Now() { return SimClock.ElapsedTime(TimeUnit.Hours); }

        // Un enfant ou plus. Ouvre tout le mod : activites, menus, souvenirs... Les tout-petits ont leur propre calcul (Little.cs).
        public static bool CanFeel(Sim sim)
        {
            return sim != null && !sim.HasBeenDestroyed && sim.SimDescription != null && sim.BuffManager != null
                && sim.SimDescription.IsHuman && sim.SimDescription.ChildOrAbove && !sim.SimDescription.IsEP11Bot;
        }

        // Une emotion a montrer, quel que soit l'age : plaque, couleurs, infobulles.
        public static bool HasMood(Sim sim) { return CanFeel(sim) || Little.Feels(sim); }

        public static void Update(Sim sim)
        {
            if (!Travels.Pending && Little.Is(sim)) { Little.Update(sim); return; }
            if (!CanFeel(sim) || Travels.Pending) return;
            Drama.BeginRoom(sim);
            try { Compute(sim); }
            finally { Drama.EndRoom(); }
            MemoryBook.Follow(sim, Store.Get(sim.SimDescription.SimDescriptionId));
        }

        private static void Compute(Sim sim)
        {
            float now = Now();
            Tastes.StateOf(sim.SimDescription); // reprend les choix faits dans le CAS
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            Orientation.Apply(sim.SimDescription, state);

            // On ne ressent rien en dormant. L'emotion et son heure sont gardees : au reveil, la nuit l'aura attenuee.
            if (sim.IsSleeping)
            {
                if (state.Asleep && state.Level == 0) return;
                if (!state.Asleep) state.SleepStart = now;
                state.Asleep = true;
                state.Peak = 0;
                state.Level = 0;
                state.Secondary = 0;
                Show(sim, state, false);
                RemoveSkills(sim.SimDescription, state);
                Walks.Clear(sim, state);
                return;
            }
            if (state.Asleep) Dreams.OnWake(sim, state, now);
            state.Asleep = false;
            float hours = state.LastUpdate < 0f ? 0f : now - state.LastUpdate;

            Hardship.Apply(sim, state, hours);

            Grief.Follow(sim, state, now);
            List<Contribution> list = new List<Contribution>();
            foreach (BuffInstance buff in sim.BuffManager.Buffs)
            {
                if (buff == null || EmotionBuff.IsOurs(buff.BuffGuid) || Grief.Covers(state, buff)) continue;
                Contribution c = EmotionMap.Classify(sim, buff);
                if (c == null) continue;
                float exposure;
                if (state.Exposure.TryGetValue(buff.BuffGuid, out exposure)) c.Weight *= EmotionResolver.Habituation(exposure);
                list.Add(c);
            }
            Grief.AddContributions(state, now, list);
            CustomMemories.NoteMoodlets(sim, state);
            Memories.AddContributions(sim, state, now, list);
            Drama.AddContagion(sim, list);
            Rumors.AddContributions(sim, state, list);
            HomeMood.AddContribution(sim, list);
            Auras.AddContributions(sim, list);
            Climate.AddContributions(sim, now, list);
            Keepsakes.AddContributions(sim, state, now, list);
            Intimacy.AddContributions(sim, state, now, hours, list);
            Feelings.AddContributions(state, now, list);
            Family.AddContributions(sim, state, now, list);
            Feuds.AddContributions(sim, state, list);
            Little.AddContributions(sim, list);
            if (!Intimacy.Adult(sim)) Intimacy.KeepSuitable(sim, list); else Orientation.KeepSuitable(state, list);
            ResolverSettings settings = Settings();
            settings.Personal(LingerFactor(sim, (Emotion)state.Emotion));
            for (int i = 0; i < list.Count; i++) list[i].Weight *= TraitFactor(sim, state, list[i].Emotion);
            if (now < state.DampUntil) EmotionResolver.Calm(list, (Emotion)state.DampEmotion, state.DampFactor, settings);
            if (now < state.BurstUntil) list.Add(new Contribution(EmotionText.Get("BurstLabel"), Emotion.Angry, 7f, false));

            EmotionResult r = EmotionResolver.Resolve(list, (Emotion)state.Emotion, state.Score, hours, settings);

            if (state.Cause == null || state.Cause.StartsWith("Gameplay/")) state.Cause = ""; // sauvegardes d'avant la 0.4
            int oldEmotion = state.Emotion, oldLevel = state.Level;
            state.LastUpdate = now;
            state.Score = r.Score;
            state.Emotion = (int)r.Primary;
            state.Level = r.Level;
            state.Secondary = (int)r.Secondary;
            if (r.Cause.Length > 0) state.Cause = r.Cause;
            else if (oldEmotion != state.Emotion) state.Cause = "";

            Echoes.Relief(state, (Emotion)oldEmotion, list);
            bool changed = oldEmotion != state.Emotion || oldLevel != state.Level;
            Show(sim, state, r.Lingering);
            HomeMood.Radiate(sim, state);
            Drama.CheckBurst(sim, state);
            Walks.Apply(sim, state);
            Extremes.Check(sim, state, now);
            Intimacy.CheckDoubt(sim, state, now);
            if (changed)
            {
                Drama.Offer(sim, state);
                Wishes.Offer(sim, state, now);
                ApplySkills(sim, state);
                MemoryBook.NoteStrong(sim, state);
                if (state.Level == 3 && sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Now", sim.FirstName, EmotionText.Name(r.Primary, 3, sim.IsFemale)) + "\n" + state.Cause, EmotionStyle.Icon(r.Primary, 3));
            }
            else if (state.Skills.Count == 0 || Emotions.Base(r.Primary) == Emotion.Bored) ApplySkills(sim, state); // retires par Exports, ou reglage change
        }

        // L'accoutumance retombe d'environ un quart par jour.
        public static void DailyDecay()
        {
            float now = Now();
            Store.FadeLotMoods();
            Auras.Forget();
            bool home = !GameUtils.IsOnVacation(); // en voyage, les gens de la ville sont introuvables mais existent toujours
            foreach (ulong id in Store.Ids())
            {
                try
                {
                    SimState state = Store.Find(id);
                    if (state == null) { Store.Remove(id); continue; }
                    // N'oublier un Sim qu'apres deux semaines d'absence : il peut n'etre introuvable qu'un moment.
                    if (Sims3.Gameplay.CAS.SimDescription.Find(id) != null) state.MissingDays = 0;
                    else if (home && ++state.MissingDays >= 14) { Store.Remove(id); continue; }
                    Rumors.Forget(state);
                    state.Doubt = state.Doubt < 5f ? 0f : state.Doubt * 0.85f;
                    Character.CheckEvolution(id, state, now);
                    Family.Daily(id, state, now);
                    Feuds.Daily(id, state, now);
                    foreach (ulong key in new List<ulong>(state.Exposure.Keys))
                    {
                        float v = state.Exposure[key] * 0.75f;
                        if (v < 0.2f) { state.Exposure.Remove(key); state.ExposureHour.Remove(key); } else state.Exposure[key] = v;
                    }
                    Drama.AddPressure(state, -5f);
                    Memories.Prune(state, now);
                }
                catch (Exception ex) { Main.Error(ex); } // comme OnTick : une panne pour un Sim n'arrete pas la ville
            }
        }

        public static void NoteExposure(Sim sim, ulong guid)
        {
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = Now(), last, v;
            // Le jeu renvoie l'evenement a chaque renouvellement (decor, musique...) : ne compter qu'une fois par 6 h.
            if (state.ExposureHour.TryGetValue(guid, out last) && now - last < 6f) return;
            state.ExposureHour[guid] = now;
            state.Exposure.TryGetValue(guid, out v);
            state.Exposure[guid] = Math.Min(8f, v + 1f);
        }

        internal static float TraitFactor(Sim sim, SimState state, Emotion e)
        {
            TraitManager t = sim.TraitManager;
            if (t == null) return 1f;
            float f = state == null ? 1f : FamilyRules.Trace((ParentStyle)state.Raised, Emotions.Base(e)); // facon dont il a ete eleve
            f *= Growth.Feel(sim, state, Emotions.Base(e));
            if (t.HasElement(TraitNames.OverEmotional)) f *= 1.3f;
            switch (Emotions.Base(e))
            {
                case Emotion.Angry:
                    if (t.HasElement(TraitNames.HotHeaded)) f *= 1.6f;
                    if (t.HasElement(TraitNames.Good)) f *= 0.8f;
                    break;
                case Emotion.Tense:
                    if (t.HasElement(TraitNames.Neurotic)) f *= 1.6f;
                    if (t.HasElement(TraitNames.Carefree)) f *= 0.6f;
                    break;
                case Emotion.Scared:
                    if (t.HasElement(TraitNames.Coward)) f *= 1.6f;
                    if (t.HasElement(TraitNames.Brave)) f *= 0.4f;
                    break;
                case Emotion.Embarrassed:
                    if (t.HasElement(TraitNames.Shy)) f *= 1.5f;
                    break;
                case Emotion.Flirty:
                    if (t.HasElement(TraitNames.Flirty) || t.HasElement(TraitNames.HopelessRomantic)) f *= 1.4f;
                    break;
                case Emotion.Desire:
                case Emotion.Craving:
                    if (t.HasElement(TraitNames.Unflirty)) f *= 0.4f;
                    if (t.HasElement(TraitNames.Flirty)) f *= 1.3f;
                    break;
                case Emotion.InLove:
                    if (t.HasElement(TraitNames.HopelessRomantic)) f *= 1.4f;
                    if (t.HasElement(TraitNames.CommitmentIssues)) f *= 0.7f;
                    break;
                case Emotion.Jealous:
                    if (t.HasElement(TraitNames.HotHeaded) || t.HasElement(TraitNames.Neurotic)) f *= 1.3f;
                    break;
                case Emotion.Playful:
                    if (t.HasElement(TraitNames.GoodSenseOfHumor) || t.HasElement(TraitNames.Childish)) f *= 1.4f;
                    break;
                case Emotion.Inspired:
                    if (t.HasElement(TraitNames.Artistic)) f *= 1.4f;
                    break;
                case Emotion.Focused:
                    if (t.HasElement(TraitNames.Genius)) f *= 1.4f;
                    break;
                case Emotion.Energized:
                    if (t.HasElement(TraitNames.Athletic)) f *= 1.4f;
                    if (t.HasElement(TraitNames.CouchPotato)) f *= 0.7f;
                    break;
                case Emotion.Proud:
                    if (t.HasElement(TraitNames.Ambitious) || t.HasElement(TraitNames.Snob)) f *= 1.4f;
                    break;
                case Emotion.Nostalgic:
                    if (t.HasElement(TraitNames.FamilyOriented)) f *= 1.4f;
                    break;
                case Emotion.Curious:
                    if (t.HasElement(TraitNames.Adventurous) || t.HasElement(TraitNames.BookWorm) || t.HasElement(TraitNames.Genius)) f *= 1.4f;
                    if (t.HasElement(TraitNames.CouchPotato)) f *= 0.7f;
                    break;
                case Emotion.Relieved:
                    if (t.HasElement(TraitNames.Neurotic)) f *= 1.3f;
                    break;
                case Emotion.Guilty:
                    if (t.HasElement(TraitNames.Good)) f *= 1.5f;
                    if (t.HasElement(TraitNames.MeanSpirited) || t.HasElement(TraitNames.Evil)) f *= 0.3f;
                    break;
                case Emotion.Lonely:
                    if (t.HasElement(TraitNames.Friendly) || t.HasElement(TraitNames.PartyAnimal) || t.HasElement(TraitNames.SocialButterfly)) f *= 1.4f;
                    if (t.HasElement(TraitNames.Loner)) f *= 0.3f;
                    break;
            }
            return f;
        }

        // Combien de temps ce Sim garde cette emotion : TraitFactor change sa force, ceci change sa duree.
        internal static float LingerFactor(Sim sim, Emotion e)
        {
            SimDescription d = sim.SimDescription;
            float f = d.ToddlerOrBelow ? LittleRules.Linger : EmotionResolver.AgeLinger(d.Child, d.Teen, d.Elder);
            TraitManager t = sim.TraitManager;
            if (t == null) return f;
            e = Emotions.Base(e);
            if (t.HasElement(TraitNames.OverEmotional)) f *= 1.3f;
            if (EmotionResolver.IsHeavy(e))
            {
                if (t.HasElement(TraitNames.Grumpy)) f *= 1.4f;
                if (t.HasElement(TraitNames.Carefree)) f *= 0.5f;
            }
            else if (EmotionResolver.IsPleasant(e))
            {
                if (t.HasElement(TraitNames.Grumpy)) f *= 0.6f;
                if (t.HasElement(TraitNames.Excitable)) f *= 1.4f;
            }
            switch (e)
            {
                case Emotion.Angry:
                    if (t.HasElement(TraitNames.HotHeaded) || t.HasElement(TraitNames.MeanSpirited)) f *= 1.6f;
                    if (t.HasElement(TraitNames.Good)) f *= 0.6f;
                    break;
                case Emotion.Sad:
                case Emotion.Tense:
                    if (t.HasElement(TraitNames.Neurotic)) f *= 1.5f;
                    break;
                case Emotion.Scared:
                    if (t.HasElement(TraitNames.Coward)) f *= 1.5f;
                    if (t.HasElement(TraitNames.Brave)) f *= 0.5f;
                    break;
                case Emotion.Embarrassed:
                    if (t.HasElement(TraitNames.Shy)) f *= 1.6f;
                    if (t.HasElement(TraitNames.Charismatic)) f *= 0.6f;
                    break;
                case Emotion.InLove:
                case Emotion.Flirty:
                    if (t.HasElement(TraitNames.HopelessRomantic)) f *= 1.5f;
                    if (t.HasElement(TraitNames.CommitmentIssues)) f *= 0.6f;
                    break;
                case Emotion.Inspired:
                    if (t.HasElement(TraitNames.Artistic)) f *= 1.5f;
                    break;
                case Emotion.Focused:
                    if (t.HasElement(TraitNames.Genius)) f *= 1.5f;
                    if (t.HasElement(TraitNames.AbsentMinded)) f *= 0.5f;
                    break;
                case Emotion.Curious:
                    if (t.HasElement(TraitNames.AbsentMinded)) f *= 0.5f;
                    break;
                case Emotion.Guilty:
                    if (t.HasElement(TraitNames.Good) || t.HasElement(TraitNames.Neurotic)) f *= 1.5f;
                    break;
            }
            return f;
        }

        internal static void Show(Sim sim, SimState state, bool lingering)
        {
            BuffManager bm = sim.BuffManager;
            for (int i = 1; i < EmotionResolver.Count; i++)
            {
                BuffNames other = EmotionBuff.GuidOf((Emotion)i);
                if ((i != (int)Emotions.Base((Emotion)state.Emotion) || state.Level == 0) && bm.HasElement(other)) bm.RemoveElement(other);
            }
            if (state.Level == 0) return;

            Emotion e = (Emotion)state.Emotion;
            BuffNames guid = EmotionBuff.GuidOf(e);
            if (!bm.HasElement(guid))
            {
                bm.AddElement(guid, Origin.None);
            }
            EmotionBuffInstance shown = bm.GetElement(guid) as EmotionBuffInstance;
            if (shown == null) return;
            shown.SetKeys(); // moodlets sauvegardes par une version precedente

            string title = EmotionText.Name(e, state.Level, sim.IsFemale);
            string detail = Little.Is(sim) ? Little.Effect(e) : EmotionText.Effect(e);
            if (state.Cause.Length > 0) detail += "\n\n" + EmotionText.Get("MainCause", state.Cause);
            if (lingering) detail += "\n" + EmotionText.Get("Fading");
            if (state.Secondary != 0) detail += "\n" + EmotionText.Get("Mixed", EmotionText.Name((Emotion)state.Secondary, 1, sim.IsFemale));
            if (state.Pressure >= 20f) detail += "\n" + EmotionText.Get("Pressure", ((int)state.Pressure).ToString());
            if (state.Wish != 0) detail += "\n" + EmotionText.Get("WishNow", Wishes.Name(state.Wish));
            string icon = EmotionStyle.Icon(e, state.Level);
            if (shown.mTitle == title && shown.mDetail == detail && shown.mThumbString == icon) return;
            shown.mTitle = title;
            shown.mDetail = detail;
            shown.mThumbString = icon;
            shown.mThumbKey = EmotionStyle.IconKey(e, state.Level);
            bm.OnBuffsChanged();
        }

        // ----- Competences -----

        private static void Bonus(SimState state, SkillManager sm, float amount, params SkillNames[] skills)
        {
            foreach (SkillNames skill in skills)
            {
                sm.AddToSkillGainModifier(skill, amount);
                // Additionner, pas ecraser : une emotion ajoutee par un autre mod peut compter la meme
                // competence en haut et en bas, et le retrait doit reprendre exactement ce qui a ete donne.
                ulong key = (ulong)skill;
                float given;
                state.Skills.TryGetValue(key, out given);
                state.Skills[key] = amount + given;
            }
        }

        public static void RemoveSkills(Sims3.Gameplay.CAS.SimDescription desc, SimState state)
        {
            if (desc == null || desc.SkillManager == null) return;
            foreach (KeyValuePair<ulong, float> pair in state.Skills)
            {
                desc.SkillManager.SubtractFromSkillGainModifier((SkillNames)pair.Key, pair.Value);
            }
            state.Skills.Clear();
        }

        private static void ApplySkills(Sim sim, SimState state)
        {
            RemoveSkills(sim.SimDescription, state);
            SkillManager sm = sim.SkillManager;
            if (sm == null || state.Level == 0 || Exports.Open) return;
            float a = Main.kSkillBonusPerLevel * state.Level;
            CustomEmotion custom = Emotions.Find((Emotion)state.Emotion);
            if (custom != null && (custom.SkillsUp != null || custom.SkillsDown != null))
            {
                if (custom.SkillsUp != null) foreach (ulong skill in custom.SkillsUp) Bonus(state, sm, a, (SkillNames)skill);
                if (custom.SkillsDown != null) foreach (ulong skill in custom.SkillsDown) Bonus(state, sm, -a, (SkillNames)skill);
                return;
            }
            switch (Emotions.Base((Emotion)state.Emotion))
            {
                case Emotion.Focused:
                    Bonus(state, sm, a, SkillNames.Logic, SkillNames.Handiness, SkillNames.Gardening, SkillNames.Fishing); break;
                case Emotion.Inspired:
                    Bonus(state, sm, a, SkillNames.Painting, SkillNames.Writing, SkillNames.Guitar, SkillNames.Cooking); break;
                case Emotion.Energized:
                    Bonus(state, sm, a, SkillNames.Athletic, SkillNames.MartialArts); break;
                case Emotion.Confident:
                case Emotion.Playful:
                case Emotion.Flirty:
                case Emotion.Proud:
                case Emotion.Relieved:
                    Bonus(state, sm, a, SkillNames.Charisma); break;
                case Emotion.Fulfilled:
                    Bonus(state, sm, a, SkillNames.Charisma, SkillNames.Athletic); break;
                case Emotion.InLove:
                    Bonus(state, sm, a, SkillNames.Writing, SkillNames.Guitar, SkillNames.Cooking); break;
                case Emotion.Desire:
                    Bonus(state, sm, a, SkillNames.Charisma);
                    Bonus(state, sm, -a, SkillNames.Logic, SkillNames.Handiness); break;
                case Emotion.Craving:
                case Emotion.Jealous:
                    Bonus(state, sm, -a, SkillNames.Logic, SkillNames.Handiness); break;
                case Emotion.Angry:
                    Bonus(state, sm, a, SkillNames.Athletic);
                    Bonus(state, sm, -a, SkillNames.Logic, SkillNames.Charisma); break;
                case Emotion.Sad:
                    Bonus(state, sm, a * 0.5f, SkillNames.Writing, SkillNames.Painting);
                    Bonus(state, sm, -a, SkillNames.Charisma); break;
                case Emotion.Embarrassed:
                    Bonus(state, sm, -a, SkillNames.Charisma); break;
                case Emotion.Nostalgic:
                    Bonus(state, sm, a, SkillNames.Writing, SkillNames.Painting, SkillNames.Cooking); break;
                case Emotion.Curious:
                    Bonus(state, sm, a, SkillNames.Logic, SkillNames.Gardening, SkillNames.Fishing, SkillNames.Writing); break;
                case Emotion.Guilty:
                    Bonus(state, sm, -a, SkillNames.Charisma, SkillNames.Logic); break;
                case Emotion.Lonely:
                    Bonus(state, sm, a * 0.5f, SkillNames.Writing, SkillNames.Guitar);
                    Bonus(state, sm, -a, SkillNames.Charisma); break;
                case Emotion.Bored:
                    if (Hardship.Active) Bonus(state, sm, -a, SkillNames.Logic, SkillNames.Handiness, SkillNames.Painting, SkillNames.Writing); break;
                case Emotion.Tense:
                case Emotion.Dazed:
                case Emotion.Uncomfortable:
                case Emotion.Scared:
                    Bonus(state, sm, -a, SkillNames.Logic, SkillNames.Handiness, SkillNames.Painting, SkillNames.Writing); break;
            }
        }
    }
}
