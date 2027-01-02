using System;
using System.Collections.Generic;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Liens entre un parent et son enfant ou son ado, et crise d'adolescence. Regles dans FamilyCore.cs.
    // Chacun garde sa propre version du lien. Le geste vient du jeu, l'effet vient du mod, comme dans Moves.
    public static class Family
    {
        private const float kPending = 2f;          // heures pour que le geste ait lieu
        private const float kAbsentDays = 3f;       // sans un bon moment ensemble
        private const float kRestDays = 7f;         // entre deux crises
        private const int kSlap = 901, kCare = 902, kScold = 903; // delais, a cote des numeros d'interaction
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        private static int Key(int id, ulong other) { return id + 1000 * (int)(other % 2000000); }
        private static ulong IdOf(Sim sim) { return sim.SimDescription.SimDescriptionId; }

        // ----- Qui est le parent de qui -----

        public static bool IsParent(SimDescription parent, SimDescription kid)
        {
            return parent != null && kid != null && parent != kid && parent.YoungAdultOrAbove && (kid.Child || kid.Teen)
                && parent.Genealogy != null && kid.Genealogy != null && kid.Genealogy.IsParentOrStepParent(parent.Genealogy);
        }

        private static bool IsParent(Sim parent, Sim kid) { return Main.kFamilyBonds && EmotionEngine.CanFeel(parent) && EmotionEngine.CanFeel(kid) && IsParent(parent.SimDescription, kid.SimDescription); }

        // Comme IsParent, mais le bambin compte aussi : il n'a pas de menu, seulement son caractere et les questions.
        public static bool Raises(Sim parent, Sim kid)
        {
            return Growth.Young(kid) && EmotionEngine.CanFeel(parent) && parent.SimDescription.YoungAdultOrAbove && parent != kid && parent.SimDescription.Genealogy != null
                && kid.SimDescription.Genealogy != null && kid.SimDescription.Genealogy.IsParentOrStepParent(parent.SimDescription.Genealogy);
        }

        public static FamilyBond Find(SimState s, ulong other, bool asChild)
        {
            return s == null ? null : s.Bonds.Find(delegate(FamilyBond b) { return b.OtherId == other && b.AsChild == asChild; });
        }

        private static FamilyBond Bond(SimState s, SimDescription other, bool asChild)
        {
            FamilyBond b = Find(s, other.SimDescriptionId, asChild);
            if (b == null)
            {
                b = new FamilyBond();
                b.OtherId = other.SimDescriptionId;
                b.AsChild = asChild;
                b.LastCare = Math.Max(0.01f, EmotionEngine.Now());
                s.Bonds.Add(b);
            }
            b.OtherName = other.FirstName;
            return b;
        }

        private static FamilyBond OfKid(Sim kid, Sim parent) { return Bond(Store.Get(IdOf(kid)), parent.SimDescription, true); }
        private static FamilyBond OfParent(Sim parent, Sim kid) { return Bond(Store.Get(IdOf(parent)), kid.SimDescription, false); }

        private static bool Absent(FamilyBond b) { return EmotionEngine.Now() - b.LastCare >= kAbsentDays * 24f; }

        private static ParentStyle Style(FamilyBond b) { return FamilyRules.StyleOf(b.Tender, b.Strict, b.Listen, Absent(b)); }

        private static Emotion MoodOf(SimState s) { return s == null || s.Level == 0 ? Emotion.Fine : Emotions.Base((Emotion)s.Emotion); }

        public static FamilyView View(Sim parent, Sim kid)
        {
            SimState k = Store.Get(IdOf(kid)), p = Store.Get(IdOf(parent));
            FamilyBond mine = OfKid(kid, parent), theirs = OfParent(parent, kid);
            FamilyView v = new FamilyView();
            v.Teen = kid.SimDescription.Teen;
            v.Phase = v.Teen ? (CrisisPhase)k.Crisis : CrisisPhase.None;
            v.Absent = Absent(mine);
            v.KidMood = MoodOf(k); v.ParentMood = MoodOf(p);
            v.Trust = mine.Trust; v.Resent = mine.Resent; v.Guilt = mine.Guilt;
            v.ParentTrust = theirs.Trust; v.ParentResent = theirs.Resent; v.ParentGuilt = theirs.Guilt; v.Worry = theirs.Worry;
            Relationship r = Relationship.Get(parent, kid, false);
            v.Liking = r == null ? 0f : r.LTR.Liking;
            return v;
        }

        // ----- Interactions -----

        public static List<FamilyRule> Find(Sim actor, Sim target)
        {
            List<FamilyRule> all = new List<FamilyRule>();
            if (Store.sDisabled || actor == target || !EmotionEngine.CanFeel(actor) || !EmotionEngine.CanFeel(target) || target.IsSleeping) return all;
            bool parent = IsParent(actor, target);
            if (!parent && !IsParent(target, actor)) return all;
            FamilyView v = parent ? View(actor, target) : View(target, actor);
            float now = EmotionEngine.Now();
            foreach (FamilyRule r in FamilyRules.All)
                if (r.FromParent == parent && FamilyRules.Fits(r, v) && sClock.Ready(IdOf(actor), Key(r.Id, IdOf(target)), now)) all.Add(r);
            return all;
        }

        public static bool Push(Sim actor, Sim target, int id, bool alone)
        {
            FamilyRule rule = Find(actor, target).Find(delegate(FamilyRule r) { return r.Id == id; });
            if (rule == null) return false;
            SimState s = Store.Get(IdOf(actor));
            foreach (string social in rule.Socials)
            {
                if (ActionData.Get(social) == null) continue;
                InteractionInstance i = new SocialInteractionA.Definition(social, null, null, false)
                    .CreateInstance(target, actor, new InteractionPriority(alone ? InteractionPriorityLevel.Autonomous : InteractionPriorityLevel.UserDirected), alone, true);
                if (i == null || !i.Test() || !actor.InteractionQueue.Add(i)) continue;
                s.MoveSocial = s.TalkSocial = s.TasteSocial = s.FeudSocial = s.ReadSocial = null; // un seul geste du mod a la fois
                s.FamilySocial = social;
                s.FamilyTarget = IdOf(target);
                s.FamilyRule = id;
                s.FamilyUntil = EmotionEngine.Now() + kPending;
                return true;
            }
            if (!alone) Main.Notify(actor, EmotionText.Get("MoveNo", actor.FirstName, target.FirstName));
            return false;
        }

        // Le geste a eu lieu. Faux si ce n'est pas le notre.
        public static bool OnSocial(Sim actor, SimState s, Sim target, string social, bool accepted)
        {
            if (string.IsNullOrEmpty(s.FamilySocial) || s.FamilySocial != social || s.FamilyTarget != IdOf(target)) return false;
            s.FamilySocial = null;
            FamilyRule rule = FamilyRules.Of(s.FamilyRule);
            if (rule == null || EmotionEngine.Now() > s.FamilyUntil || !(rule.FromParent ? IsParent(actor, target) : IsParent(target, actor))) return false;
            FamilyView v = rule.FromParent ? View(actor, target) : View(target, actor);
            if (!FamilyRules.Fits(rule, v)) return false; // tout a pu changer entre-temps
            // Une dispute ou une punition n'est jamais "acceptee" : seule la chance decide.
            bool well = (accepted || rule.Tone == FamilyTone.Firm || rule.Tone == FamilyTone.Defy) && RandomUtil.RandomChance(FamilyRules.Chance(rule, v, Nature(target, rule) + Talent(rule.FromParent ? target : actor, rule)));
            Apply(actor, target, rule, well);
            return true;
        }

        private static float Talent(Sim kid, FamilyRule r) { return Growth.On ? GrowthRules.Talk(Store.Get(IdOf(kid)).Growth, r) : 0f; }

        private static float Nature(Sim target, FamilyRule r)
        {
            TraitManager t = target.TraitManager;
            float n = 0f;
            if (Tastes.Any(t, TraitNames.Good, TraitNames.Friendly, TraitNames.FamilyOriented)) n += 10f;
            if (Tastes.Any(t, TraitNames.HotHeaded, TraitNames.Grumpy, TraitNames.MeanSpirited)) n -= 12f;
            if (r.FromParent && r.Tone == FamilyTone.Firm && Tastes.Any(t, TraitNames.Rebellious)) n -= 20f;
            if (!r.FromParent && Tastes.Any(t, TraitNames.Nurturing)) n += 12f;
            if (!r.FromParent && Tastes.Any(t, TraitNames.DislikesChildren)) n -= 15f;
            return n;
        }

        public static void Apply(Sim actor, Sim target, FamilyRule r, bool well)
        {
            Sim kid = r.FromParent ? target : actor, parent = r.FromParent ? actor : target;
            SimState k = Store.Get(IdOf(kid)), p = Store.Get(IdOf(parent));
            FamilyMark m = well ? r.Good : r.Bad;
            FamilyBond mine = OfKid(kid, parent), theirs = OfParent(parent, kid);
            float now = EmotionEngine.Now();
            sClock.Use(IdOf(actor), Key(r.Id, IdOf(target)), now, r.Id == FamilyRules.Punish ? FamilyRules.PunishCooldown : FamilyRules.Cooldown);
            sClock.Use(IdOf(kid), Key(kSlap, IdOf(parent)), now, 1f); // le geste du jeu ne compte pas une seconde fois
            sClock.Use(IdOf(parent), Key(kSlap, IdOf(kid)), now, 1f);

            Mark(mine, theirs, k, m);
            if (r.FromParent)
            {
                if (r.Tone == FamilyTone.Firm) mine.Strict += r.Id == FamilyRules.Punish ? 1.5f : 1f;
                else if (r.Tone == FamilyTone.Tender || r.Tone == FamilyTone.Mend) mine.Tender += 1f;
                else mine.Listen += 1f;
            }
            if (well && r.Tone != FamilyTone.Firm && r.Tone != FamilyTone.Defy) mine.LastCare = theirs.LastCare = Math.Max(0.01f, now);

            string kidLabel = EmotionText.Get("FamLabel", parent.FirstName), parentLabel = EmotionText.Get("FamLabel", kid.FirstName);
            if (m.Kid != Emotion.Fine) Feelings.Add(k, m.Kid, well ? 2.5f : 2.2f, 5f, kidLabel);
            if (m.Parent != Emotion.Fine) Feelings.Add(p, m.Parent, 2f, 4f, parentLabel);
            if (well && (r.Id == FamilyRules.Listen || r.Id == FamilyRules.Confide))
            {
                if (k.Level > 0 && FamilyRules.IsDown(MoodOf(k))) ActionEffects.Calm(k, 0.5f, 6f);
                Drama.AddPressure(k, -25f);
            }
            if (r.Id == FamilyRules.Reproach || r.Id == FamilyRules.TalkBack) Drama.AddPressure(k, -15f);
            if (r.Id == FamilyRules.Lie && well) Drama.AddPressure(k, 10f);
            Relationship rel = Relationship.Get(actor, target, true);
            if (rel != null && m.Liking != 0f) rel.LTR.UpdateLiking(m.Liking);

            string learned = Growth.Add(kid, GrowthRules.OfTalk(r.Id, well));
            bool mended = well && r.Tone == FamilyTone.Mend;
            if (mended) HomeMood.Change(kid, 10f);
            if (actor.IsSelectable || target.IsSelectable)
                Main.Notify(actor, EmotionText.Get((well ? "FamGood" : "FamBad") + r.Id, actor.FirstName, target.FirstName) + (learned.Length > 0 ? "\n" + learned : ""), EmotionStyle.Icon(well ? Emotion.Happy : Emotion.Tense, 1));
            if (mended && k.Crisis != 0) End(kid.SimDescription, k, now, parent);
            if (r.Id == FamilyRules.Punish) Later.Do(delegate { PunishInGame(kid, parent); });
        }

        // Le parent a repondu a une question. index : 0 a 2.
        public static void Answer(Sim kid, Sim parent, Question q, int index)
        {
            Answer a = q.Answers[index];
            FamilyRule r = new FamilyRule();    // seulement pour le calcul des chances
            r.FromParent = true; r.Tone = a.Tone;
            Answer(kid, parent, q, index, RandomUtil.RandomChance(FamilyRules.Chance(r, View(parent, kid), Nature(kid, r) + Talent(kid, r) + 15f))); // il a demande : il ecoute mieux
        }

        public static void Answer(Sim kid, Sim parent, Question q, int index, bool well)
        {
            Answer a = q.Answers[index];
            SimState k = Store.Get(IdOf(kid));
            FamilyBond mine = OfKid(kid, parent), theirs = OfParent(parent, kid);
            FamilyMark m = QuestionRules.Felt(a, well);
            Mark(mine, theirs, k, m);
            if (a.Tone == FamilyTone.Firm) mine.Strict += 0.7f; else if (a.Tone == FamilyTone.Tender) mine.Tender += 0.7f; else mine.Listen += 0.7f;
            if (well && a.Trust > 0f) mine.LastCare = theirs.LastCare = Math.Max(0.01f, EmotionEngine.Now());
            bool toddler = kid.SimDescription.Toddler;
            if (m.Kid != Emotion.Fine) Feelings.Add(k, m.Kid, 2f, 4f, EmotionText.Get("FamLabel", parent.FirstName));
            string learned = Growth.Add(kid, QuestionRules.Learned(a, well));
            string text = EmotionText.Get(well ? "KidAskDone" + q.Id + "ABC"[index] : toddler ? "KidAskBadSmall" : "KidAskBad" + (int)a.Tone, kid.FirstName, parent.FirstName);
            Main.Notify(kid, text + (learned.Length > 0 ? "\n" + learned : ""), EmotionStyle.Icon(well ? Emotion.Happy : Emotion.Tense, 1));
            Relationship rel = Relationship.Get(parent, kid, true);
            if (rel != null && m.Liking != 0f) rel.LTR.UpdateLiking(m.Liking);
            EmotionEngine.Update(kid);
        }

        // Un bon moment avec un bambin nourrit deja le lien.
        public static void WithToddler(Sim parent, Sim kid) { if (Raises(parent, kid)) Shared(parent, kid, 3f, true); }

        private static void Mark(FamilyBond mine, FamilyBond theirs, SimState k, FamilyMark m)
        {
            mine.Trust = FamilyRules.Clamp(mine.Trust + m.Trust);
            mine.Resent = FamilyRules.Clamp(mine.Resent + m.Resent);
            mine.Guilt = FamilyRules.Clamp(mine.Guilt + (m.Guilt > 0f && Growth.On ? m.Guilt * GrowthRules.Guilt(k.Growth) : m.Guilt));
            theirs.Trust = FamilyRules.Clamp(theirs.Trust + m.ParentTrust);
            theirs.Resent = FamilyRules.Clamp(theirs.Resent + m.ParentResent);
            theirs.Guilt = FamilyRules.Clamp(theirs.Guilt + m.ParentGuilt);
            theirs.Worry = FamilyRules.Clamp(theirs.Worry + m.Worry);
            Strain(k, m.Tension);
        }

        private static void Strain(SimState k, float by) { if (k.Crisis != 0) k.CrisisTension = FamilyRules.Clamp(k.CrisisTension + by); }

        // Avec Generations, la punition du jeu (au coin, prive d'un objet, prive de sortie) suit. Sans elle, seuls les sentiments changent.
        private static void PunishInGame(Sim kid, Sim parent)
        {
            if (!EmotionEngine.CanFeel(kid) || !EmotionEngine.CanFeel(parent) || !parent.IsSelectable) return;
            Punishment punishment = Punishment.GetPunishmentManagerFromSim(kid);
            if (punishment == null) return;
            sClock.Use(IdOf(kid), Key(kScold, IdOf(parent)), EmotionEngine.Now(), 2f); // ses sentiments sont deja comptes
            punishment.ApplyTroublePoints(30f);
            punishment.ApplyPunishment(parent);
        }

        // ----- Ce que le jeu raconte deja -----

        public static void Listen()
        {
            if (!Main.kFamilyBonds) return;
            Later.Listen(EventTypeId.kPunishmentWasScolded, new ProcessEventDelegate(OnScolded));
            Later.Listen(EventTypeId.kPunishmentWasGrounded, new ProcessEventDelegate(OnGrounded));
            Later.Listen(EventTypeId.kRecievedMeanSocial, new ProcessEventDelegate(OnMean));
            Later.Listen(EventTypeId.kTeenBreakingCurfew, new ProcessEventDelegate(OnCurfew));
            Later.Listen(EventTypeId.kHelpedWithHomework, new ProcessEventDelegate(OnHelped));
            Later.Listen(EventTypeId.kTaughtTeenToDrive, new ProcessEventDelegate(OnHelped));
        }

        private static bool Pending(SimState s, ulong target) { return s.FamilyTarget == target && !string.IsNullOrEmpty(s.FamilySocial) && EmotionEngine.Now() <= s.FamilyUntil; }

        private delegate void PairAction(Sim a, Sim b);

        private static ListenerAction Pair(Event e, PairAction action)
        {
            try
            {
                Sim a = e.Actor as Sim, b = e.TargetObject as Sim;
                if (!Store.sDisabled && a != null && b != null && a != b) action(a, b);
            }
            catch (Exception ex) { Main.Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction OnScolded(Event e) { return Pair(e, delegate(Sim kid, Sim parent) { Scolded(kid, parent, false); }); }
        private static ListenerAction OnGrounded(Event e) { return Pair(e, delegate(Sim kid, Sim parent) { Scolded(kid, parent, true); }); }

        // Grondé par le jeu : une punition juste se digere si la confiance est la.
        public static void Scolded(Sim kid, Sim parent, bool grounded)
        {
            if (!IsParent(parent, kid) || Pending(Store.Get(IdOf(parent)), IdOf(kid))) return;
            if (!grounded && !sClock.Ready(IdOf(kid), Key(kScold, IdOf(parent)), EmotionEngine.Now())) return;
            sClock.Use(IdOf(kid), Key(kScold, IdOf(parent)), EmotionEngine.Now(), 2f);
            FamilyBond mine = OfKid(kid, parent);
            bool fair = mine.Trust >= 50f;
            Mark(mine, OfParent(parent, kid), Store.Get(IdOf(kid)), grounded
                ? new FamilyMark(-2, fair ? 5 : 10, 0, 0, 0, 4, 2, 8, 0, Emotion.Fine, Emotion.Fine)
                : new FamilyMark(0, fair ? 3 : 8, fair ? 8 : 2, 0, 0, 3, 3, 5, 0, Emotion.Fine, Emotion.Fine));
            mine.Strict += 1f;
            if (grounded) Feelings.Add(Store.Get(IdOf(kid)), Emotion.Angry, 2f, 6f, EmotionText.Get("FamGrounded", parent.FirstName));
        }

        private static ListenerAction OnMean(Event e) { return Pair(e, Hurtful); }

        // Un mot blessant : celui qui le recoit en garde de la rancoeur, celui qui l'a dit finit souvent par s'en vouloir.
        public static void Hurtful(Sim victim, Sim mean)
        {
            bool byParent = IsParent(mean, victim);
            if (!byParent && !IsParent(victim, mean)) return;
            ulong id = IdOf(victim);
            float now = EmotionEngine.Now();
            SimState s = Store.Get(IdOf(mean));
            if (Pending(s, id)) return; // notre geste : deja prevu
            if (!sClock.Ready(id, Key(kSlap, IdOf(mean)), now)) return;
            sClock.Use(id, Key(kSlap, IdOf(mean)), now, 2f);
            float regret = Tastes.Any(mean.TraitManager, TraitNames.MeanSpirited) ? 2f : 9f;
            if (byParent) Mark(OfKid(victim, mean), OfParent(mean, victim), Store.Get(id), new FamilyMark(-5, 9, 0, 0, 0, regret, 0, 6, 0, Emotion.Fine, Emotion.Fine));
            else Mark(OfKid(mean, victim), OfParent(victim, mean), s, new FamilyMark(0, 0, regret, -4, 8, 0, 3, 3, 0, Emotion.Fine, Emotion.Fine));
        }

        // Le jeu ne dit pas lequel des deux aide l'autre : le lien suffit.
        private static ListenerAction OnHelped(Event e) { return Pair(e, delegate(Sim a, Sim b) { if (IsParent(a, b)) Shared(a, b, 5f, true); else if (IsParent(b, a)) Shared(b, a, 5f, true); }); }

        private static ListenerAction OnCurfew(Event e)
        {
            try
            {
                Sim teen = e.Actor as Sim;
                if (Store.sDisabled || !EmotionEngine.CanFeel(teen) || teen.Household == null) return ListenerAction.Keep;
                foreach (Sim parent in teen.Household.Sims)
                {
                    if (!IsParent(parent, teen) || !sClock.Ready(IdOf(teen), Key(kScold, IdOf(parent)), EmotionEngine.Now())) continue;
                    sClock.Use(IdOf(teen), Key(kScold, IdOf(parent)), EmotionEngine.Now(), 2f);
                    Mark(OfKid(teen, parent), OfParent(parent, teen), Store.Get(IdOf(teen)), new FamilyMark(0, 0, 4, -6, 3, 0, 18, -2, 0, Emotion.Fine, Emotion.Fine));
                }
            }
            catch (Exception ex) { Main.Error(ex); }
            return ListenerAction.Keep;
        }

        // Un geste ordinaire accepte : discuter, plaisanter, se prendre dans les bras. C'est ce qui nourrit le lien, jour apres jour.
        public static void OnReceived(Sim sim, Sim from, string social)
        {
            bool parent = IsParent(from, sim);
            if (!parent && !IsParent(sim, from)) return;
            Sim kid = parent ? sim : from, adult = parent ? from : sim;
            if (social == "Punishment Forgive")
            {
                Mark(OfKid(kid, adult), OfParent(adult, kid), Store.Get(IdOf(kid)), new FamilyMark(6, -10, -5, 0, -5, -5, -3, -5, 0, Emotion.Fine, Emotion.Fine));
                return;
            }
            if (ActionData.Get(social) == null) return;
            CommodityTypes type = ActionData.IntendedCommodity(social);
            if (type == CommodityTypes.Friendly || type == CommodityTypes.Funny) Shared(adult, kid, 2f, parent);
        }

        private static void Shared(Sim parent, Sim kid, float amount, bool byParent)
        {
            float now = EmotionEngine.Now();
            if (!sClock.Ready(IdOf(kid), Key(kCare, IdOf(parent)), now)) return;
            sClock.Use(IdOf(kid), Key(kCare, IdOf(parent)), now, 4f);
            FamilyBond mine = OfKid(kid, parent), theirs = OfParent(parent, kid);
            mine.LastCare = theirs.LastCare = Math.Max(0.01f, now);
            mine.Trust = FamilyRules.Clamp(mine.Trust + amount * (1f - mine.Trust / 100f)); // de plus en plus lent
            theirs.Trust = FamilyRules.Clamp(theirs.Trust + amount * (1f - theirs.Trust / 100f));
            mine.Resent = FamilyRules.Clamp(mine.Resent - amount / 2f);
            if (byParent) mine.Tender += 0.3f;
            Strain(Store.Get(IdOf(kid)), -1f);
        }

        // ----- Ce que chacun ressent -----

        public static void AddContributions(Sim sim, SimState s, float now, List<Contribution> list)
        {
            if (!Main.kFamilyBonds) return;
            SimDescription d = sim.SimDescription;
            if (d.YoungAdultOrAbove && (s.Crisis != 0 || s.Growing || s.Bonds.Exists(delegate(FamilyBond b) { return b.AsChild; }))) GrowUp(sim, s);
            if (d.Teen && s.Crisis != 0 && Main.kTeenCrisis)
            {
                CrisisPhase phase = (CrisisPhase)s.Crisis;
                list.Add(new Contribution(EmotionText.Get("CrisisLabel"), FamilyRules.Swing(phase, d.SimDescriptionId, now), FamilyRules.SwingWeight(phase), false));
            }
            foreach (Sim other in Drama.RoomMates(sim))
            {
                bool parent = IsParent(d, other.SimDescription); // RoomMates a deja ecarte ceux qui ne ressentent rien
                if (!parent && !IsParent(other.SimDescription, d)) continue;
                FamilyView v = parent ? View(sim, other) : View(other, sim);
                MixedFeeling m = parent ? FamilyRules.ParentFeels(v) : FamilyRules.KidFeels(v);
                if (m == MixedFeeling.None) continue;
                Emotion first, second;
                FamilyRules.Emotions(m, out first, out second);
                string label = EmotionText.Get("Mixed" + (int)m, other.FirstName);
                list.Add(new Contribution(label, first, 1.7f, false));
                if (second != Emotion.Fine) list.Add(new Contribution(label, second, 1.4f, false));
            }
        }

        // L'enfant devient adulte : la facon dont il a ete eleve laisse une trace, pour toujours.
        public static void GrowUp(Sim sim, SimState s)
        {
            FamilyBond first = null;
            foreach (FamilyBond b in s.Bonds)
                if (b.AsChild && (first == null || b.Tender + b.Strict + b.Listen > first.Tender + first.Strict + first.Listen)) first = b;
            s.Crisis = 0;
            if (first != null)
            {
                s.Raised = (int)Style(first);
                if (s.Raised != 0) Timeline.Add(sim, "LifeRaised" + s.Raised, first.OtherName, first.OtherId);
                if (s.Raised != 0 && sim.IsSelectable) Main.Notify(sim, EmotionText.Get("RaisedNow" + s.Raised, sim.FirstName, first.OtherName), EmotionStyle.Icon(Emotion.Confident, 1));
            }
            s.Bonds.RemoveAll(delegate(FamilyBond b) { return b.AsChild; });
            Growth.GrowUp(sim, s);
        }

        // ----- Une fois par jour -----

        public static void Daily(ulong id, SimState s, float now)
        {
            if (!Main.kFamilyBonds) return;
            SimDescription d = SimDescription.Find(id);
            if (d == null || !d.IsHuman) return;
            // Un parent n'a plus rien a suivre quand l'enfant est grand : le reste est dans la relation du jeu et les souvenirs.
            s.Bonds.RemoveAll(delegate(FamilyBond b) { SimDescription o = SimDescription.Find(b.OtherId); return o != null && !b.AsChild && o.YoungAdultOrAbove; });
            foreach (FamilyBond b in s.Bonds)
            {
                b.Resent *= 0.94f;
                b.Guilt *= 0.85f;
                b.Worry *= 0.8f;
                b.Tender *= 0.97f; b.Strict *= 0.97f; b.Listen *= 0.97f;
            }
            if (d.Toddler) foreach (FamilyBond b in s.Bonds) b.LastCare = Math.Max(0.01f, now); // l'absence ne se compte qu'a partir de l'enfance
            if (!d.Child && !d.Teen) return;

            FamilyBond closest = null, worst = null;
            foreach (Genealogy g in ParentsOf(d.Genealogy))
            {
                SimDescription parent = g == null ? null : g.SimDescription;
                if (parent == null || parent.IsDead || !IsParent(parent, d)) continue;
                FamilyBond b = Bond(s, parent, true);
                // Une famille que l'on ne joue pas vit hors champ : le mod n'y voit pas les bons moments, il n'en conclut rien.
                if (d.CreatedSim == null || !d.CreatedSim.IsSelectable) b.LastCare = Math.Max(0.01f, now);
                if (Absent(b))
                {
                    b.Trust = FamilyRules.Clamp(b.Trust - 3f);
                    b.Resent = FamilyRules.Clamp(b.Resent + 4f);
                }
                if (closest == null || b.Trust > closest.Trust) closest = b;
                if (worst == null || b.Resent > worst.Resent) worst = b;
            }
            if (d.Teen && Main.kTeenCrisis) CheckCrisis(d, s, now, closest, worst);
            else s.Crisis = 0;
        }

        // Les parents, puis leurs conjoints : IsParent ecarte ensuite ceux qui ne sont pas des beaux-parents.
        private static List<Genealogy> ParentsOf(Genealogy kid)
        {
            List<Genealogy> all = new List<Genealogy>();
            if (kid == null || kid.Parents == null) return all;
            foreach (Genealogy g in kid.Parents) if (g != null && !all.Contains(g)) all.Add(g);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Genealogy spouse = all[i].Spouse;
                if (spouse != null && !all.Contains(spouse)) all.Add(spouse);
            }
            return all;
        }

        private static void CheckCrisis(SimDescription d, SimState s, float now, FamilyBond closest, FamilyBond worst)
        {
            if (s.Crisis != 0)
            {
                s.CrisisTension = FamilyRules.Clamp(s.CrisisTension - 4f);
                CrisisPhase old = (CrisisPhase)s.Crisis, next = FamilyRules.Next(old, (now - s.CrisisPhaseStart) / 24f, (now - s.CrisisStart) / 24f, s.CrisisTension);
                if (next == old) return;
                if (next == CrisisPhase.None) End(d, s, now, null); else Enter(d, s, next, now);
                return;
            }
            if (worst == null || now < s.CrisisRest) return; // pas de parent, ou crise recente
            if (!RandomUtil.RandomChance(FamilyRules.CrisisChance(Main.kCrisisChance, closest.Trust, worst.Resent, Style(worst), Temper(d) + (Growth.On ? GrowthRules.Crisis(s.Growth) : 0f)))) return;
            s.CrisisStart = Math.Max(0.01f, now);
            s.CrisisTension = FamilyRules.Clamp(45f + worst.Resent * 0.3f);
            Enter(d, s, CrisisPhase.Brewing, now);
        }

        private static float Temper(SimDescription d)
        {
            TraitManager t = d.TraitManager;
            float n = 0f;
            if (Tastes.Any(t, TraitNames.Rebellious)) n += 12f;
            if (Tastes.Any(t, TraitNames.HotHeaded, TraitNames.Neurotic, TraitNames.OverEmotional)) n += 6f;
            if (Tastes.Any(t, TraitNames.Good, TraitNames.FamilyOriented)) n -= 6f;
            return n;
        }

        private static void Tell(SimDescription d, string key, Emotion icon, string other)
        {
            Sim sim = d.CreatedSim;
            if (EmotionEngine.CanFeel(sim) && sim.IsSelectable) Main.Notify(sim, EmotionText.Get(key, d.FirstName, other), EmotionStyle.Icon(icon, 2));
        }

        private static void Enter(SimDescription d, SimState s, CrisisPhase phase, float now)
        {
            s.Crisis = (int)phase;
            s.CrisisPhaseStart = Math.Max(0.01f, now);
            if (phase == CrisisPhase.Revolt) Timeline.Add(d.CreatedSim, "LifeCrisis", "");
            Tell(d, "CrisisStart" + (int)phase, phase == CrisisPhase.Opening ? Emotion.Sad : phase == CrisisPhase.Revolt ? Emotion.Angry : Emotion.Tense, "");
        }

        // with : le parent avec qui il s'est reconcilie ; null, la crise est passee toute seule.
        private static void End(SimDescription d, SimState s, float now, Sim with)
        {
            CrisisPhase last = (CrisisPhase)s.Crisis;
            s.Crisis = 0;
            s.CrisisTension = 0f;
            s.CrisisRest = Math.Max(0.01f, now + kRestDays * 24f);
            if (with != null)
            {
                Timeline.Add(d.CreatedSim, "LifeMended", with.FirstName, IdOf(with));
                Tell(d, "CrisisMended", Emotion.Happy, with.FirstName);
                return;
            }
            if (last == CrisisPhase.Brewing) { Tell(d, "CrisisAvoided", Emotion.Happy, ""); return; }
            // Personne n'a fait le pas : le calme revient, pas la confiance.
            foreach (FamilyBond b in s.Bonds) if (b.AsChild) b.Trust = FamilyRules.Clamp(b.Trust - 10f);
            Timeline.Add(d.CreatedSim, "LifeCrisisCold", "");
            Tell(d, "CrisisCold", Emotion.Sad, "");
        }

        // ----- De lui-meme -----

        public static bool Spontaneous(Sim sim, SimState s)
        {
            if (!Main.kFamilyBonds) return false;
            CrisisPhase phase = sim.SimDescription.Teen && Main.kTeenCrisis ? (CrisisPhase)s.Crisis : CrisisPhase.None;
            if (!RandomUtil.RandomChance(phase != CrisisPhase.None ? 30f : 12f)) return false;
            if (phase == CrisisPhase.Distance || phase == CrisisPhase.Revolt && RandomUtil.RandomChance(40f)) return CrisisActs.PushAutonomous(sim);
            List<Sim> near = Drama.RoomMates(sim).FindAll(delegate(Sim o) { return !o.IsSleeping && (IsParent(sim, o) || IsParent(o, sim)); });
            if (near.Count == 0) return phase != CrisisPhase.None && CrisisActs.PushAutonomous(sim);
            Sim other = RandomUtil.GetRandomObjectFromList(near);
            List<FamilyRule> all = Find(sim, other).FindAll(delegate(FamilyRule r) { return Likely(sim, r, phase); });
            return all.Count > 0 && Push(sim, other, RandomUtil.GetRandomObjectFromList(all).Id, true);
        }

        // Punir et donner plus de liberte restent au joueur. Le reste suit le caractere du parent, ou l'etape de la crise.
        private static bool Likely(Sim sim, FamilyRule r, CrisisPhase phase)
        {
            if (r.Id == FamilyRules.Punish || r.Id == FamilyRules.Freedom || r.Id == FamilyRules.MendParent) return false;
            if (r.FromParent)
            {
                if (Tastes.Any(sim.TraitManager, TraitNames.Nurturing, TraitNames.FamilyOriented, TraitNames.Good)) return r.Tone != FamilyTone.Firm;
                if (Tastes.Any(sim.TraitManager, TraitNames.HotHeaded, TraitNames.Grumpy, TraitNames.Perfectionist, TraitNames.MeanSpirited)) return r.Tone == FamilyTone.Firm;
                return true;
            }
            if (phase == CrisisPhase.Revolt || phase == CrisisPhase.Brewing) return r.Tone == FamilyTone.Defy || r.Id == FamilyRules.AskFreedom;
            return r.Tone != FamilyTone.Defy || r.Id == FamilyRules.Reproach;
        }

        // ----- Fenetre de l'etat -----

        public static string Journal(Sim sim, SimState s)
        {
            if (!Main.kFamilyBonds) return "";
            StringBuilder sb = new StringBuilder();
            bool grown = sim.SimDescription.YoungAdultOrAbove;
            if (sim.SimDescription.Teen && s.Crisis != 0) sb.Append("\n").Append(EmotionText.Get("CrisisNow", EmotionText.Get("Crisis" + s.Crisis), ((int)s.CrisisTension).ToString()));
            if (grown && s.Raised != 0) sb.Append("\n").Append(EmotionText.Get("Raised" + s.Raised));
            foreach (FamilyBond b in new List<FamilyBond>(s.Bonds))
            {
                SimDescription d = SimDescription.Find(b.OtherId);
                Sim other = d == null ? null : d.CreatedSim;
                if (other == null || !(b.AsChild ? IsParent(other, sim) : IsParent(sim, other))) continue;
                FamilyView v = b.AsChild ? View(other, sim) : View(sim, other);
                MixedFeeling m = b.AsChild ? FamilyRules.KidFeels(v) : FamilyRules.ParentFeels(v);
                sb.Append("\n- ").Append(EmotionText.Get("BondNow", b.OtherName, ((int)b.Trust).ToString(), ((int)b.Resent).ToString(), ((int)b.Guilt).ToString()));
                if (b.AsChild && Style(b) != ParentStyle.Unknown) sb.Append(" ").Append(EmotionText.Get("Style" + (int)Style(b)));
                if (m != MixedFeeling.None) sb.Append("\n  ").Append(EmotionText.Get("Mixed" + (int)m, b.OtherName));
            }
            return sb.Length == 0 ? "" : "\n" + sb;
        }
    }

    public class FamilyAction : ImmediateInteraction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        private sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, FamilyAction>
        {
            public readonly int Id;
            private readonly string mName = "";

            public Definition() { }
            private Definition(int id, string name) { Id = id; mName = name; }

            // Au clic : rien si ce n'est pas un parent et son enfant.
            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                foreach (FamilyRule r in Family.Find(a, target)) results.Add(new InteractionObjectPair(new Definition(r.Id, EmotionText.Get("Fam" + r.Id, target.FirstName)), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("FamMenu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return mName; }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return !isAutonomous && a != target && Id > 0; }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                if (d != null) Family.Push(Actor, Target, d.Id, false);
            }
            catch (Exception ex) { Main.Error(ex); }
            return true;
        }
    }

    // Ce qu'un ado en crise fait seul : claquer la porte, bouder, rever de partir.
    public static class CrisisActs
    {
        private const float kCooldown = 8f;
        private const string kSlam = "doorbig_close"; // son du jeu de base
        private static readonly ActionClock sClock = new ActionClock();

        public static void Reset() { sClock.Reset(); }

        public static List<int> Find(Sim sim)
        {
            List<int> all = new List<int>();
            if (!Main.kFamilyBonds || !Main.kTeenCrisis || Store.sDisabled || !EmotionEngine.CanFeel(sim) || !sim.SimDescription.Teen || sim.IsSleeping) return all;
            SimState s = Store.Find(sim.SimDescription.SimDescriptionId);
            if (s == null || s.Crisis == 0) return all;
            foreach (int id in new int[] { FamilyRules.SlamDoor, FamilyRules.Sulk, FamilyRules.DreamAway })
            {
                if (!FamilyRules.AloneFits(id, (CrisisPhase)s.Crisis) || !sClock.Ready(sim.SimDescription.SimDescriptionId, id, EmotionEngine.Now())) continue;
                if (id == FamilyRules.SlamDoor && AloneActs.Near(sim, AlonePlace.Doors).Count == 0) continue;
                all.Add(id);
            }
            return all;
        }

        public static bool PushAutonomous(Sim sim)
        {
            List<int> all = Find(sim);
            if (all.Count == 0) return false;
            InteractionInstance i = new CrisisAction.Definition(RandomUtil.GetRandomObjectFromList(all)).CreateInstance(sim, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), true, true);
            return i != null && i.Test() && sim.InteractionQueue.Add(i);
        }

        public static bool Perform(Sim sim, CrisisAction action, int id)
        {
            if (!Find(sim).Contains(id)) return false;
            GameObject door = null;
            if (id == FamilyRules.SlamDoor)
            {
                door = AloneActs.Near(sim, AlonePlace.Doors)[0];
                if (!sim.RouteToObjectRadius(door, 1.2f)) return false;
            }
            else
            {
                // Dans sa chambre si possible ; sinon, la ou il est.
                List<GameObject> beds = AloneActs.Near(sim, AlonePlace.Bed);
                if (beds.Count > 0) sim.RouteToObjectRadius(beds[0], 1.2f);
                if (sim.HasExitReason(ExitReason.UserCanceled)) return false;
            }
            action.StandardEntry();
            try
            {
                if (door != null) Audio.StartSound(kSlam, door.Position);
                Play(sim, id == FamilyRules.SlamDoor ? new ReactionTypes[] { ReactionTypes.TantrumMild, ReactionTypes.Angry, ReactionTypes.Annoyed }
                    : id == FamilyRules.Sulk ? new ReactionTypes[] { ReactionTypes.Annoyed, ReactionTypes.CryModerate, ReactionTypes.Shrug }
                    : new ReactionTypes[] { ReactionTypes.Think, ReactionTypes.Fascinated });
            }
            finally { action.StandardExit(); }
            if (sim.HasExitReason(ExitReason.UserCanceled)) return false;
            Complete(sim, id);
            return true;
        }

        private static void Play(Sim sim, ReactionTypes[] gestures)
        {
            if (sim.IdleManager == null) return;
            foreach (ReactionTypes g in gestures)
            {
                if (!sim.IdleManager.TestReactionAnimation(g, false, false)) continue;
                Idles.Leave(sim);
                sim.LoopIdle();
                if (sim.IdleManager.PlayReactionAnimation(g)) return;
            }
        }

        public static void Complete(Sim sim, int id)
        {
            SimState s = Store.Get(sim.SimDescription.SimDescriptionId);
            sClock.Use(sim.SimDescription.SimDescriptionId, id, EmotionEngine.Now(), kCooldown);
            string label = EmotionText.Get("Fam" + id);
            Emotion shown = Emotion.Angry;
            float worry = 0f, hurt = 0f, guilt = 0f;
            switch (id)
            {
                case FamilyRules.SlamDoor:
                    Drama.AddPressure(s, -20f);
                    s.CrisisTension = FamilyRules.Clamp(s.CrisisTension + 3f);
                    HomeMood.Change(sim, -4f);
                    Growth.Did(sim, Deed.Slam, 6f);
                    worry = 5f; hurt = 5f; guilt = 5f;
                    break;
                case FamilyRules.Sulk:
                    s.CrisisTension = FamilyRules.Clamp(s.CrisisTension - 3f);
                    Feelings.Add(s, shown = Emotion.Sad, 1.8f, 4f, label);
                    Growth.Did(sim, Deed.Sulk, 6f);
                    worry = 7f;
                    break;
                case FamilyRules.DreamAway:
                    s.CrisisTension = FamilyRules.Clamp(s.CrisisTension - 5f);
                    Feelings.Add(s, shown = Emotion.Inspired, 1.8f, 4f, label);
                    guilt = 3f;
                    break;
            }
            foreach (FamilyBond b in s.Bonds) if (b.AsChild) b.Guilt = FamilyRules.Clamp(b.Guilt + guilt);
            // Seuls les parents presents dans la maison l'entendent.
            if ((worry > 0f || hurt > 0f) && sim.LotCurrent != null && !sim.LotCurrent.IsWorldLot) foreach (Sim parent in sim.LotCurrent.GetSims())
            {
                if (!EmotionEngine.CanFeel(parent) || parent.IsSleeping || !Family.IsParent(parent.SimDescription, sim.SimDescription)) continue;
                SimState p = Store.Get(parent.SimDescription.SimDescriptionId);
                FamilyBond b = Family.Find(p, sim.SimDescription.SimDescriptionId, false);
                if (b != null)
                {
                    b.Worry = FamilyRules.Clamp(b.Worry + worry);
                    b.Resent = FamilyRules.Clamp(b.Resent + hurt);
                }
                Feelings.Add(p, Emotion.Tense, 1.8f, 3f, EmotionText.Get("FamLabel", sim.FirstName));
            }
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("FamGood" + id, sim.FirstName), EmotionStyle.Icon(shown, 1));
            EmotionEngine.Update(sim);
        }
    }

    public class CrisisAction : Interaction<Sim, Sim>
    {
        public static readonly InteractionDefinition Singleton = new Definition();

        [DoesntRequireTuning]
        public sealed class Definition : InteractionDefinition<Sim, Sim, CrisisAction>
        {
            public readonly int Id;

            public Definition() { }
            public Definition(int id) { Id = id; }

            public override void AddInteractions(InteractionObjectPair iop, Sim a, Sim target, List<InteractionObjectPair> results)
            {
                if (a != target) return;
                foreach (int id in CrisisActs.Find(a)) results.Add(new InteractionObjectPair(new Definition(id), target, iop.Tuning));
            }

            public override string[] GetPath(bool isFemale) { return new string[] { EmotionText.Get("CrisisMenu") }; }
            public override string GetInteractionName(Sim a, Sim target, InteractionObjectPair iop) { return Id == 0 ? EmotionText.Get("Title") : EmotionText.Get("Fam" + Id); }
            public override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback tip) { return a == target && Id > 0 && CrisisActs.Find(a).Contains(Id); }
        }

        public override bool Run()
        {
            try
            {
                Definition d = InteractionDefinition as Definition;
                return d != null && CrisisActs.Perform(Actor, this, d.Id);
            }
            catch (ResetException) { throw; } // le jeu reinitialise le Sim : le laisser faire
            catch (Exception ex) { Main.Error(ex); return false; }
        }
    }
}
