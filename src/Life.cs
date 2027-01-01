using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    // Sentiments passagers.
    public static class Feelings
    {
        // Le meme sentiment est prolonge, jamais empile.
        public static void Add(SimState state, Emotion e, float weight, float hours, string label)
        {
            float until = EmotionEngine.Now() + hours;
            foreach (Feeling f in state.Feelings)
            {
                if (f.Label != label || f.Emotion != (int)e) continue;
                f.Weight = Math.Max(f.Weight, weight);
                f.Until = until;
                return;
            }
            Feeling n = new Feeling();
            n.Label = label; n.Emotion = (int)e; n.Weight = weight; n.Until = until;
            state.Feelings.Add(n);
            if (state.Feelings.Count > 12) state.Feelings.RemoveAt(0);
        }

        public static void AddContributions(SimState state, float now, List<Contribution> list)
        {
            for (int i = state.Feelings.Count - 1; i >= 0; i--)
            {
                Feeling f = state.Feelings[i];
                if (now >= f.Until) state.Feelings.RemoveAt(i);
                else list.Add(new Contribution(f.Label, (Emotion)f.Emotion, f.Weight, false));
            }
        }
    }

    // Frise de vie : les grands moments, gardes pour toujours.
    public static class Timeline
    {
        private const int kMax = 80, kShown = 25;

        public static void Add(Sim sim, string key, string arg) { Add(sim, key, arg, 0); }

        public static void Add(Sim sim, string key, string arg, ulong otherId)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            foreach (LifeEntry old in state.Life) if (old.Key == key && old.Arg == arg && now - old.Hour < 24f) return;
            LifeEntry e = new LifeEntry();
            e.Key = key; e.Arg = arg; e.Hour = now;
            state.Life.Add(e);
            if (state.Life.Count > kMax) state.Life.RemoveAt(0);
            int page = key == "LifeBurst" ? MemoryBook.Burst : key == "LifeWork" ? MemoryBook.Work : key == "LifeTrait" ? MemoryBook.Trait : 0;
            if (page != 0) MemoryBook.Moment(sim, page, state.Level > 0 ? (Emotion)state.Emotion : Emotion.Fine, state.Level, EmotionText.Get(key, arg), otherId, 24f, sim.FirstName, arg);
        }

        public static string Text(SimState state)
        {
            StringBuilder sb = new StringBuilder();
            float now = EmotionEngine.Now();
            for (int i = Math.Max(0, state.Life.Count - kShown); i < state.Life.Count; i++)
            {
                LifeEntry e = state.Life[i];
                int days = (int)((now - e.Hour) / 24f);
                sb.Append(days <= 0 ? EmotionText.Get("Today") : EmotionText.Get("DaysAgo", days.ToString()));
                string arg = string.IsNullOrEmpty(e.Arg) ? EmotionText.Get("SomeoneClose") : e.Arg;
                sb.Append(" : ").Append(EmotionText.Get(e.Key, arg)).Append("\n");
            }
            return sb.Length == 0 ? EmotionText.Get("LifeEmpty") : sb.ToString();
        }
    }

    // La nuit rejoue ce qui a compte ; le matin s'en ressent.
    public static class Dreams
    {
        public static void OnWake(Sim sim, SimState state, float now)
        {
            if (state.SleepStart <= 0f || now - state.SleepStart < 4f || !RandomUtil.RandomChance(Main.kDreamChance)) return;
            string text;
            Emotion e;
            MemoryEntry strongest = null;
            foreach (MemoryEntry m in state.Memories)
            {
                if (!Memories.Fits(sim, m)) continue;
                // Un peu de hasard : ce n'est pas toujours le meme souvenir qui revient.
                if (m.Current(now) >= 2f && (strongest == null || m.Current(now) * RandomUtil.GetFloat(0.5f, 1f) > strongest.Current(now) * 0.75f)) strongest = m;
            }
            if (state.Pressure >= 50f) { e = Emotion.Scared; text = EmotionText.Get("DreamBad"); }
            else if (Intimacy.Adult(sim) && Main.kLibido && state.Libido >= 70f) { e = Emotion.Desire; text = EmotionText.Get("DreamHot"); }
            else if (strongest != null) { e = Echoes.Felt(sim, strongest, now); text = EmotionText.Get("DreamOf", EmotionText.Memory(strongest)); }
            else return;
            Feelings.Add(state, e, 2.5f, 5f, text);
            if (sim.IsSelectable) Main.Notify(sim, sim.FirstName + "\n" + text, EmotionStyle.Icon(e, 1));
        }
    }

    // L'emotion avec laquelle on part au travail (ou a l'ecole) change la journee.
    public static class WorkDay
    {
        public static void Start(Sim sim)
        {
            if (!Main.kWork || !EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            state.WorkLevel = state.Level;
            state.WorkEmotion = state.Level > 0 ? state.Emotion : 0;
        }

        // school : le jeu annonce la fin des cours et celle du travail par deux evenements differents.
        public static void Finish(Sim sim, bool school)
        {
            if (!Main.kWork || !EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            Emotion felt = (Emotion)state.WorkEmotion, e = Emotions.Base(felt);
            int level = state.WorkLevel;
            state.WorkEmotion = 0;
            state.WorkLevel = 0;
            float points = EmotionResolver.WorkFactor(e) * level;
            if (points == 0f) return;

            Career career = school ? sim.School as Career : sim.Occupation as Career;
            if (career == null) return;
            career.AddPerformance(points);
            if (level < 2 || !RandomUtil.RandomChance(40f)) return;

            string text;
            SimDescription mate = school || career.Coworkers == null || career.Coworkers.Count == 0 ? null : RandomUtil.GetRandomObjectFromList(career.Coworkers);
            Relationship rel = mate == null ? null : Relationship.Get(sim.SimDescription, mate, false);
            if (points > 0f)
            {
                if (school) text = EmotionText.Get("SchoolGood", sim.FirstName);
                else
                {
                    int bonus = 40 * level + RandomUtil.GetInt(0, 60);
                    if (sim.Household != null) sim.Household.ModifyFamilyFunds(bonus);
                    text = EmotionText.Get("WorkGood", sim.FirstName, bonus.ToString());
                }
                Feelings.Add(state, Emotion.Proud, 2.5f, 5f, EmotionText.Get("WorkGoodLabel"));
            }
            else if (rel != null && (e == Emotion.Angry || e == Emotion.Tense || e == Emotion.Jealous))
            {
                rel.LTR.UpdateLiking(-12f);
                text = EmotionText.Get("WorkFight", sim.FirstName, mate.FirstName);
                Feelings.Add(state, Emotion.Tense, 2f, 5f, EmotionText.Get("WorkFightLabel", mate.FirstName));
            }
            else if (rel != null && e == Emotion.Desire && mate.CreatedSim != null && Intimacy.Attraction(sim, mate.CreatedSim) >= 55f)
            {
                rel.LTR.UpdateLiking(6f);
                text = EmotionText.Get("WorkDesire", sim.FirstName, mate.FirstName);
                Feelings.Add(state, Emotion.Desire, 2f, 5f, EmotionText.Get("DesireLabel", mate.FirstName));
            }
            else
            {
                career.AddPerformance(-4f);
                text = EmotionText.Get(school ? "SchoolBad" : "WorkBad", sim.FirstName);
                Feelings.Add(state, Emotion.Embarrassed, 1.8f, 4f, EmotionText.Get("WorkBadLabel"));
            }
            if (sim.IsSelectable) Main.Notify(sim, text, EmotionStyle.Icon(felt, level));
        }
    }

    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum WishKind { None = 0, SeeFriend, Create, Move, Laugh, Tender, Talk, Intimate }

    // Envie du moment : la combler fait du bien, l'ignorer ne coute rien.
    public static class Wishes
    {
        public static string Name(int kind) { return EmotionText.Get("Wish" + kind); }

        public static WishKind For(Emotion e, bool adult)
        {
            switch (Emotions.Base(e))
            {
                case Emotion.Sad:
                case Emotion.Nostalgic:
                case Emotion.Lonely:
                case Emotion.Scared: return WishKind.SeeFriend;
                case Emotion.Inspired: return WishKind.Create;
                case Emotion.Energized:
                case Emotion.Angry:
                case Emotion.Tense: return WishKind.Move;
                case Emotion.Bored:
                case Emotion.Playful: return WishKind.Laugh;
                case Emotion.Embarrassed:
                case Emotion.Guilty:
                case Emotion.Jealous: return WishKind.Talk;
                case Emotion.InLove: return adult ? WishKind.Tender : WishKind.None;
                case Emotion.Desire:
                case Emotion.Craving: return adult ? WishKind.Intimate : WishKind.None;
            }
            return WishKind.None;
        }

        public static void Offer(Sim sim, SimState state, float now)
        {
            if (state.Wish != 0 && now >= state.WishUntil) state.Wish = 0;
            if (!Main.kWishes || state.Wish != 0 || state.Level < 2 || !sim.IsSelectable) return;
            if (state.LastWish > 0f && now - state.LastWish < 18f || !RandomUtil.RandomChance(60f)) return;
            WishKind kind = For((Emotion)state.Emotion, Intimacy.Adult(sim));
            if (kind == WishKind.None) return;
            state.Wish = (int)kind;
            state.LastWish = now;
            state.WishUntil = now + 24f;
            Main.Notify(sim, EmotionText.Get("WishNew", sim.FirstName, Name(state.Wish)), EmotionStyle.Icon((Emotion)state.Emotion, 1));
        }

        public static void Done(Sim sim, SimState state, WishKind kind)
        {
            if (kind == WishKind.None || state.Wish != (int)kind || EmotionEngine.Now() >= state.WishUntil) return;
            string name = Name(state.Wish);
            state.Wish = 0;
            state.WishesDone++;
            Drama.AddPressure(state, -15f);
            Feelings.Add(state, kind == WishKind.Create ? Emotion.Inspired : Emotion.Happy, 3.5f, 6f, EmotionText.Get("WishLabel", name));
            sim.SimDescription.IncrementLifetimeHappiness(Main.kWishReward);
            Main.Notify(sim, EmotionText.Get("WishDone", sim.FirstName, name, ((int)Main.kWishReward).ToString()), EmotionStyle.Icon(Emotion.Happy, 2));
        }

        // Une discussion acceptee, vue par l'un des deux.
        public static void FromSocial(Sim sim, SimState state, string social, float liking)
        {
            if (state.Wish == 0) return;
            CommodityTypes type = ActionData.Get(social) == null ? CommodityTypes.Undefined : ActionData.IntendedCommodity(social);
            switch ((WishKind)state.Wish)
            {
                case WishKind.SeeFriend: if (liking >= 40f && type != CommodityTypes.Insulting) Done(sim, state, WishKind.SeeFriend); break;
                case WishKind.Talk: if (liking >= 50f && type == CommodityTypes.Friendly) Done(sim, state, WishKind.Talk); break;
                case WishKind.Laugh: if (type == CommodityTypes.Funny) Done(sim, state, WishKind.Laugh); break;
                case WishKind.Tender: if (type == CommodityTypes.Amorous) Done(sim, state, WishKind.Tender); break;
            }
        }
    }

    // Ce que l'on vit finit par changer ce que l'on est, avec l'accord du joueur.
    public static class Character
    {
        private struct Path
        {
            public string Key; public int Count, Needed; public TraitNames Trait;
            public Path(string key, int count, int needed, TraitNames trait) { Key = key; Count = count; Needed = needed; Trait = trait; }
        }

        private static List<Path> Paths(SimState s, bool adult)
        {
            List<Path> list = new List<Path>();
            list.Add(new Path("Betrayals", s.Betrayals, 2, adult ? TraitNames.CommitmentIssues : TraitNames.Loner));
            list.Add(new Path("Bursts", s.Bursts, 3, TraitNames.HotHeaded));
            list.Add(new Path("Holds", s.Holds, 6, TraitNames.Neurotic));
            list.Add(new Path("Wishes", s.WishesDone, 8, TraitNames.Excitable));
            list.Add(new Path("Works", s.StrongWorks, 6, TraitNames.Artistic));
            list.Add(new Path("Sessions", s.Sessions, 3, TraitNames.Carefree));
            if (adult) list.Add(new Path("Nights", s.GreatNights, 6, TraitNames.HopelessRomantic));
            return list;
        }

        public static void ResetCounter(SimState s, string key)
        {
            switch (key)
            {
                case "Betrayals": s.Betrayals = 0; break;
                case "Bursts": s.Bursts = 0; break;
                case "Holds": s.Holds = 0; break;
                case "Wishes": s.WishesDone = 0; break;
                case "Works": s.StrongWorks = 0; break;
                case "Sessions": s.Sessions = 0; break;
                case "Nights": s.GreatNights = 0; break;
            }
        }

        // Un trait contraire est remplace en priorite ; sinon une place libre ; sinon un trait au hasard, annonce au joueur.
        public static bool Plan(Sim sim, TraitNames wanted, out TraitNames replaced)
        {
            replaced = TraitNames.Unknown;
            TraitManager t = sim.TraitManager;
            Trait trait = TraitManager.GetTraitFromDictionary(wanted);
            if (t == null || trait == null || t.HasElement(wanted)) return false;
            if (!trait.TraitValidForAgeSpecies(sim.SimDescription.GetCASAGSAvailabilityFlags())) return false;
            List<TraitNames> visible = new List<TraitNames>();
            int conflicts = 0;
            foreach (Trait own in t.List)
            {
                bool clash = TraitManager.DoTraitsConflict(own.Guid, wanted);
                if (clash && !own.IsVisible) return false; // trait cache pose par le jeu : ne pas y toucher
                if (clash) { conflicts++; replaced = own.Guid; }
                if (own.IsVisible) visible.Add(own.Guid);
            }
            if (conflicts > 1) return false;
            if (conflicts == 0 && t.CountVisibleTraits() >= t.NumTraitsForAge())
            {
                if (visible.Count == 0) return false;
                replaced = RandomUtil.GetRandomObjectFromList(visible);
            }
            return true;
        }

        public static void CheckEvolution(ulong id, SimState state, float now)
        {
            if (!Main.kEvolution || state.LastEvolution > 0f && now - state.LastEvolution < 7f * 24f) return;
            SimDescription desc = SimDescription.Find(id);
            Sim sim = desc == null ? null : desc.CreatedSim;
            if (!EmotionEngine.CanFeel(sim) || !sim.IsSelectable) return;
            foreach (Path p in Paths(state, Intimacy.Adult(sim)))
            {
                if (p.Count < p.Needed) continue;
                TraitNames replaced;
                if (!Plan(sim, p.Trait, out replaced)) { ResetCounter(state, p.Key); continue; }
                state.LastEvolution = now;
                Simulator.AddObject(new EvolutionTask(sim, p.Key, p.Trait, replaced));
                return; // une question a la fois
            }
        }

        public static string TraitText(TraitNames name, bool female)
        {
            Trait t = TraitManager.GetTraitFromDictionary(name);
            return t == null ? "" : t.TraitName(female);
        }

        // ----- Reactions des Sims que l'on ne dirige pas -----

        public static void React(Sim sim, SimState state, Emotion e)
        {
            TraitManager t = sim.TraitManager;
            if (t == null) return;
            if (t.HasElement(TraitNames.HotHeaded) || t.HasElement(TraitNames.MeanSpirited) || t.HasElement(TraitNames.Dramatic) || t.HasElement(TraitNames.OverEmotional))
                Drama.Apply(sim, state, e, ThreeButtonDialog.ButtonPressed.FirstButton);
            else if (t.HasElement(TraitNames.GoodSenseOfHumor) || t.HasElement(TraitNames.Childish))
            {
                Drama.Apply(sim, state, e, ThreeButtonDialog.ButtonPressed.ThirdButton);
                Feelings.Add(state, Emotion.Playful, 3f, 3f, EmotionText.Get("JokeLabel"));
            }
            else if (t.HasElement(TraitNames.Shy) || t.HasElement(TraitNames.Loner) || t.HasElement(TraitNames.Neurotic))
                Drama.Apply(sim, state, e, ThreeButtonDialog.ButtonPressed.SecondButton);
            else Drama.Apply(sim, state, e, ThreeButtonDialog.ButtonPressed.ThirdButton);
        }
    }

    public class EvolutionTask : Task
    {
        private readonly Sim mSim;
        private readonly string mKey;
        private readonly TraitNames mTrait, mReplaced;

        public EvolutionTask() { }
        public EvolutionTask(Sim sim, string key, TraitNames trait, TraitNames replaced) { mSim = sim; mKey = key; mTrait = trait; mReplaced = replaced; }

        public override void Simulate()
        {
            try
            {
                if (!Store.sDisabled && GameStates.IsLiveState && EmotionEngine.CanFeel(mSim))
                {
                    SimState state = Store.Get(mSim.SimDescription.SimDescriptionId);
                    bool f = mSim.IsFemale;
                    string gain = Character.TraitText(mTrait, f), loss = mReplaced == TraitNames.Unknown ? "" : Character.TraitText(mReplaced, f);
                    string text = EmotionText.Get("Evolve" + mKey, mSim.FirstName) + "\n\n"
                        + (loss.Length == 0 ? EmotionText.Get("EvolveGain", gain) : EmotionText.Get("EvolveSwap", gain, loss));
                    bool yes = TwoButtonDialog.Show(text, EmotionText.Get("EvolveYes"), EmotionText.Get("EvolveNo"));
                    Character.ResetCounter(state, mKey);
                    // Le joueur a pu changer les traits lui-meme pendant que la boite etait ouverte.
                    if (yes && !Store.sDisabled && EmotionEngine.CanFeel(mSim) && !mSim.TraitManager.HasElement(mTrait))
                    {
                        if (mReplaced != TraitNames.Unknown) mSim.TraitManager.RemoveElement(mReplaced);
                        if (mSim.TraitManager.AddElement(mTrait)) Timeline.Add(mSim, "LifeTrait", gain);
                        else if (mReplaced != TraitNames.Unknown) mSim.TraitManager.AddElement(mReplaced); // refuse par le jeu : on rend l'ancien
                    }
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            Simulator.DestroyObject(ObjectId);
        }
    }
}
