using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace EmotionsTS3
{
    public static class Main
    {
        // Valeurs modifiables dans la ressource XML EmotionsTS3.Main
        [Tunable] internal static bool kInstantiator = false;
        [Tunable] public static float kStacking = 0.6f;
        [Tunable] public static float kComfortCap = 0.9f;
        [Tunable] public static float kSwitchMargin = 1.25f;
        [Tunable] public static float kHalfLifeHours = 1.5f;
        [Tunable] public static float kSkillBonusPerLevel = 0.1f;
        [Tunable] public static bool kHardship = true;
        [Tunable] public static float kNudgeChancePerLevel = 15f;
        [Tunable] public static bool kNudgeActiveHousehold = true;
        [Tunable] public static bool kNotifications = true;
        [Tunable] public static bool kNotificationPortraits = false;
        [Tunable] public static int kMaxMemories = 20;
        [Tunable] public static int kMaxTownMemories = 8;
        [Tunable] public static bool kMemoryMood = true;
        [Tunable] public static float kMemoryRecall = 10f;
        [Tunable] public static bool kFamilyNews = true;
        [Tunable] public static bool kMemoryBook = true;
        [Tunable] public static int kMaxBookMemories = 40;
        [Tunable] public static int kStrongMemoryDays = 3;
        [Tunable] public static bool kContagion = true;
        [Tunable] public static bool kChoices = true;
        [Tunable] public static float kChoiceCooldownHours = 24f;
        [Tunable] public static int kDaysPerYear = 28;
        [Tunable] public static bool kRumors = true;
        [Tunable] public static bool kHiddenEmotions = true;
        [Tunable] public static bool kHoverHints = true;
        [Tunable] public static bool kHomeMood = true;
        [Tunable] public static bool kWeather = true;
        [Tunable] public static float kLongRainHours = 6f;
        [Tunable] public static int kTownSimsPerTick = 4;
        [Tunable] public static bool kAttraction = true;
        [Tunable] public static bool kLibido = true;
        [Tunable] public static bool kJealousy = true;
        [Tunable] public static bool kWork = true;
        [Tunable] public static bool kWishes = true;
        [Tunable] public static float kWishReward = 250f;
        [Tunable] public static float kDreamChance = 40f;
        [Tunable] public static bool kAuras = true;
        [Tunable] public static bool kKeepsakes = true;
        [Tunable] public static bool kGrudges = true;
        [Tunable] public static bool kEvolution = true;
        [Tunable] public static bool kNpcReactions = true;
        [Tunable] public static bool kMoves = true;
        [Tunable] public static bool kGroupActions = true;
        [Tunable] public static bool kPrivateTime = true;
        [Tunable] public static bool kFamilyBonds = true;
        [Tunable] public static bool kTeenCrisis = true;
        [Tunable] public static float kCrisisChance = 12f;
        [Tunable] public static bool kFeuds = true;
        [Tunable] public static int kPeaceGiftCost = 50;
        [Tunable] public static bool kPets = true;
        [Tunable] public static bool kLittleOnes = true;
        [Tunable] public static bool kGrowth = true;
        [Tunable] public static bool kGriefStages = true;
        [Tunable] public static float kGriefLength = 1f;
        [Tunable] public static float kQuestionDays = 2f;
        [Tunable] public static int kMemoryTalks = 3;
        [Tunable] public static bool kTasteTalks = true;
        [Tunable] public static bool kTeenDiscovery = true;
        [Tunable] public static bool kCasButton = true;
        [Tunable] public static float kCasButtonOffsetX = 0f;
        [Tunable] public static float kCasButtonOffsetY = 0f;
        [Tunable] public static bool kEmotionActions = true;
        [Tunable] public static float kLetterChance = 4f;
        [Tunable] public static bool kActionEffects = true;
        [Tunable] public static bool kTherapy = true;
        [Tunable] public static int kTherapyCost = 150;
        [Tunable] public static bool kWalkStyles = true;
        [Tunable] public static int kSadPace = 1;
        [Tunable] public static bool kEmotionalDeaths = false;
        [Tunable] public static bool kMapReport = false;
        [Tunable] public static bool kShowBanner = true;
        [Tunable] public static bool kMoodTooltip = true;
        [Tunable] public static bool kTintMoodBar = true;
        [Tunable] public static bool kHalo = true;
        [Tunable] public static float kHaloOffsetX = 0f;
        [Tunable] public static float kHaloOffsetY = 0f;
        [Tunable] public static bool kTintPlumbBob = true;
        [Tunable] public static bool kTintHousehold = true;
        [Tunable] public static bool kActionCorners = true;
        [Tunable] public static float kCornerOffsetX = 0f;
        [Tunable] public static float kCornerOffsetY = 0f;
        [Tunable] public static bool kLiftPortrait = true;
        [Tunable] public static float kPlateWidth = 96f;
        [Tunable] public static float kPlateHeight = 30f;
        [Tunable] public static float kBannerOffsetX = 0f;
        [Tunable] public static float kBannerOffsetY = 0f;

        private static AlarmHandle sTick = AlarmHandle.kInvalidHandle;
        private static ObjectGuid sNoticeTask = ObjectGuid.InvalidObjectGuid; // notifications en attente d'une partie vraiment ouverte
        private static int sTicks;                  // tours complets
        private static int sMinute;                 // 0 a 9 : position dans le tour
        private static int sNext;                   // prochain Sim a calculer
        private static int sRelevantCount;          // les premiers de la liste : foyer et Sims presents
        private static readonly List<Sim> sRound = new List<Sim>();
        private static int sTownIndex;
        private static bool sErrorShown;
        private static readonly List<string> sWaiting = new List<string>(); // notifications d'avant l'ouverture de la partie

        static Main()
        {
            LoadSaveManager.ObjectGroupsPreLoad += new ObjectGroupsPreLoadHandler(OnPreLoad);
            World.sOnWorldLoadFinishedEventHandler += new EventHandler(OnWorldLoaded);
            World.sOnWorldQuitEventHandler += new EventHandler(OnWorldQuit);
            try { BetterCas.Install(); } // s'adapte a BetterCAS s'il est present, plus tard sinon
            catch (Exception ex) { Log.Error(ex); }
        }

        private static void OnPreLoad()
        {
            try { EmotionBuff.Register(); }
            catch (Exception ex) { Error(ex); }
        }

        private static void OnWorldLoaded(object sender, EventArgs e)
        {
            try
            {
                sTicks = 0;
                sMinute = 0;
                sNext = 0;
                sTownIndex = 0;
                sRound.Clear();
                Climate.Reset();
                Travels.Tick();
                Intimacy.Reset();
                TasteTalks.Reset();
                Keepsakes.Reset();
                SoloActs.Reset();
                Moves.Reset(); TeenActs.Reset(); AloneActs.Reset(); Letters.Reset(); Family.Reset(); CrisisActs.Reset(); Growth.Reset(); Little.Reset(); Questions.Reset(); Pets.Reset(); Groups.Reset();
                ActionEffects.Reset();
                Later.Reset();
                Rumors.Reset();
                EmotionText.Reset();
                EmotionBuff.Register();
                Idles.Register();
                StairWalks.Start();
                HandProps.Clean();
                Kitchen.Clean();
                AloneActs.FreeLines();
                int count = EmotionMap.Load();
                foreach (Sim sim in LotManager.Actors)
                {
                    try
                    {
                        EmotionMenu.AddTo(sim);
                        SimState hidden = sim.SimDescription == null ? null : Store.Find(sim.SimDescription.SimDescriptionId);
                        if (hidden != null) PrivateTime.Return(sim, hidden);
                    }
                    catch (Exception ex) { Error(ex); } // un Sim abime n'empeche pas le mod de demarrer
                }
                EventTracker.AddListener(EventTypeId.kSimInstantiated, new ProcessEventDelegate(OnSimInstantiated));
                EventTracker.AddListener(EventTypeId.kGotBuff, new ProcessEventDelegate(OnGotBuff));
                Later.Listen(EventTypeId.kRecievedMeanSocial, new ProcessEventDelegate(OnMeanSocial));
                Later.Listen(EventTypeId.kFought, new ProcessEventDelegate(OnFought)); // envoye a chacun des deux
                Later.Listen(EventTypeId.kCaughtSimCheatingOnMe, new ProcessEventDelegate(OnBetrayed));
                Later.Listen(EventTypeId.kHadFirstKiss, new ProcessEventDelegate(OnFirstKiss));
                Later.Listen(EventTypeId.kSocialInteraction, new ProcessEventDelegate(OnSocial));
                EventTracker.AddListener(EventTypeId.kWorkedOut, new ProcessEventDelegate(OnRelief));
                EventTracker.AddListener(EventTypeId.kMeditated, new ProcessEventDelegate(OnRelief));
                EventTracker.AddListener(EventTypeId.kFinishedPainting, new ProcessEventDelegate(OnCreated));
                EventTracker.AddListener(EventTypeId.kSculptureMade, new ProcessEventDelegate(OnCreated));
                EventTracker.AddListener(EventTypeId.kSoldObject, new ProcessEventDelegate(OnParted));
                EventTracker.AddListener(EventTypeId.kScrappedPainting, new ProcessEventDelegate(OnParted));
                EventTracker.AddListener(EventTypeId.kWentToWork, new ProcessEventDelegate(OnWentToWork));
                EventTracker.AddListener(EventTypeId.kFinishedWork, new ProcessEventDelegate(OnFinishedWork));
                EventTracker.AddListener(EventTypeId.kFinishedSchool, new ProcessEventDelegate(OnFinishedSchool));
                Later.Listen(EventTypeId.kWooHooed, new ProcessEventDelegate(OnWoohoo));
                EventTracker.AddListener(EventTypeId.kEventCareerPromotion, new ProcessEventDelegate(OnPromotion));
                EventTracker.AddListener(EventTypeId.kCareerFired, new ProcessEventDelegate(OnFired));
                EventTracker.AddListener(EventTypeId.kGraduated, new ProcessEventDelegate(OnGraduated));
                EventTracker.AddListener(EventTypeId.kSimAgeTransition, new ProcessEventDelegate(OnAge));
                EventTracker.AddListener(EventTypeId.kWorkedOnNovel, new ProcessEventDelegate(OnRelief));
                EventTracker.AddListener(EventTypeId.kHadBaby, new ProcessEventDelegate(OnHadBaby));
                Later.Listen(EventTypeId.kMarriage, new ProcessEventDelegate(OnMarriage));
                ActionEffects.Listen();
                Family.Listen();
                Growth.Listen();
                Little.Listen();
                Grief.Listen();
                sTick = AlarmManager.Global.AddAlarmRepeating(1f, TimeUnit.Minutes, new AlarmTimerCallback(OnTick),
                    1f, TimeUnit.Minutes, "EmotionsTS3Tick", AlarmType.NeverPersisted, null);
                EmotionHud.Start();
                TherapyAction.AddToWorld();
                GameMenus.Start();
                BetterCas.Install(); // BetterCAS et MonoPatcherLib sont alors charges, s'ils sont la
                if (count == 0) Notify(null, EmotionText.Get("MapMissing"));
            }
            catch (Exception ex) { Error(ex); }
        }

        private static void OnWorldQuit(object sender, EventArgs e)
        {
            try
            {
                StairWalks.Stop();
                GameMenus.Close();
                EmotionHud.Close();
                if (AlarmManager.Global != null)
                {
                    AlarmManager.Global.RemoveAlarm(sTick);
                }
            }
            catch (Exception ex) { Error(ex); }
            sTick = AlarmHandle.kInvalidHandle;
            sRound.Clear(); // ne pas retenir en memoire les Sims et objets de l'ancien monde
            sWaiting.Clear();
            if (sNoticeTask != ObjectGuid.InvalidObjectGuid)
            {
                Simulator.DestroyObject(sNoticeTask); // sa notification ne dirait plus rien de ce monde
                sNoticeTask = ObjectGuid.InvalidObjectGuid;
            }
            Intimacy.Reset();
            TasteTalks.Reset();
            Keepsakes.Reset();
            SoloActs.Reset();
            Moves.Reset(); TeenActs.Reset(); AloneActs.Reset(); Letters.Reset(); Family.Reset(); CrisisActs.Reset(); Growth.Reset(); Little.Reset(); Questions.Reset(); Pets.Reset(); Groups.Reset();
            ActionEffects.Reset();
            Later.Reset();
            Exports.Reset();
            try { Travels.Leave(GameStates.IsTravelling ? GameStates.TravelerIds : null); }
            catch (Exception ex) { Error(ex); } // le nettoyage du monde doit suivre, meme apres une panne
            if (GameStates.IsTravelling) return; // garder les souvenirs pendant un voyage
            Store.Clear();
            Store.sDisabled = false;
        }

        // Foyer actif + Sims presents sur le meme terrain : jamais toute la ville.
        private static List<Sim> Relevant()
        {
            List<Sim> list = new List<Sim>();
            Household home = Household.ActiveHousehold;
            if (home != null)
            {
                foreach (Sim sim in home.Sims) if (!list.Contains(sim)) list.Add(sim);
            }
            Sim active = Sim.ActiveActor;
            if (active != null && active.LotCurrent != null && !active.LotCurrent.IsWorldLot)
            {
                foreach (Sim sim in active.LotCurrent.GetSims()) if (!list.Contains(sim)) list.Add(sim);
            }
            return list;
        }

        // Le reste de la ville, quelques Sims a la fois et a tour de role.
        private static void AddTown(List<Sim> list)
        {
            IList<Sim> town = LotManager.Actors; // lu tel quel : la copie coutait plus cher que le tour
            if (town == null || town.Count == 0) return;
            int wanted = Math.Min(kTownSimsPerTick, town.Count);
            for (int tried = 0; tried < town.Count && wanted > 0; tried++)
            {
                Sim sim = town[sTownIndex++ % town.Count];
                if (list.Contains(sim) || !EmotionEngine.CanFeel(sim)) continue;
                list.Add(sim);
                wanted--;
            }
            if (sTownIndex > 1000000) sTownIndex = 0;
        }

        // Un tour dure dix minutes de jeu. Le travail est reparti minute par minute, sans a-coup.
        private static void OnTick()
        {
            ActionClock.Changed(); // le temps a passe : les listes d'actions se recalculent
            try { Travels.Arrive(); Travels.Tick(); }
            catch (Exception ex) { Error(ex); }
            if (Store.sDisabled) return;
            Later.Run();
            Little.Watch();
            try { if (sMinute == 0) BeginRound(); }
            catch (Exception ex) { Error(ex); }

            sMinute = (sMinute + 1) % 10;
            // A la derniere minute, tout ce qui reste.
            int last = sMinute == 0 ? sRound.Count : Math.Min(sRound.Count, sNext + (sRound.Count + 9) / 10);
            for (; sNext < last; sNext++)
            {
                Sim sim = sRound[sNext];
                try
                {
                    EmotionEngine.Update(sim);
                    Letters.Follow(sim);
                    if (sNext < sRelevantCount) { Questions.Consider(sim); Pets.Consider(sim); }
                    // Un Sim de la ville passe rarement : lui donner sa chance a chaque passage.
                    if (sTicks % 3 == 0 || sNext >= sRelevantCount) EmotionAutonomy.Consider(sim);
                }
                catch (Exception ex) { Error(ex); }
            }
        }

        private static void BeginRound()
        {
            sTicks++;
            sNext = 0;
            sRound.Clear();
            Keepsakes.Reset();
            Daily();
            try { Climate.Tick(); }
            catch (Exception ex) { Error(ex); } // la meteo ne doit jamais arreter un tour
            sRound.AddRange(Relevant());
            sRelevantCount = sRound.Count;
            AddTown(sRound);
            Auras.Locate();
        }

        // Une fois par jour de jeu, meme si la partie est rechargee entre-temps.
        private static void Daily()
        {
            float now = EmotionEngine.Now();
            if (Store.sLastDaily <= 0f || now < Store.sLastDaily) { Store.sLastDaily = Math.Max(0.01f, now); return; }
            if (now - Store.sLastDaily < 24f) return;
            Store.sLastDaily = now;
            EmotionEngine.DailyDecay();
        }

        private static ListenerAction OnSimInstantiated(Event e)
        {
            try { EmotionMenu.AddTo(e.TargetObject as Sim); }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction OnGotBuff(Event e)
        {
            try
            {
                HasGuidEvent<BuffNames> got = e as HasGuidEvent<BuffNames>;
                Sim sim = e.Actor as Sim;
                if (Store.sDisabled || got == null || !EmotionEngine.CanFeel(sim)) return ListenerAction.Keep;
                if (EmotionBuff.IsOurs((ulong)got.Guid)) return ListenerAction.Keep;
                if (sim.IsSelectable || Store.Find(sim.SimDescription.SimDescriptionId) != null)
                {
                    EmotionEngine.NoteExposure(sim, (ulong)got.Guid);
                }
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction OnRelief(Event e)
        {
            try
            {
                Sim sim = e.Actor as Sim;
                if (!Store.sDisabled && EmotionEngine.CanFeel(sim))
                {
                    Drama.Relieve(sim, 15f);
                    SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
                    if (state != null && e.Id == EventTypeId.kWorkedOut) Wishes.Done(sim, state, WishKind.Move);
                    if (state != null && e.Id == EventTypeId.kWorkedOnNovel) Wishes.Done(sim, state, WishKind.Create);
                }
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private delegate void SimAction(Sim sim, Event e);

        // Meme garde-fou pour tous les evenements simples.
        private static ListenerAction With(Event e, SimAction action)
        {
            try
            {
                Sim sim = e.Actor as Sim;
                SimDescriptionEvent d = e as SimDescriptionEvent;
                if (sim == null && d != null && d.SimDescription != null) sim = d.SimDescription.CreatedSim;
                if (!Store.sDisabled && EmotionEngine.CanFeel(sim)) action(sim, e);
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction OnCreated(Event e)
        {
            return With(e, delegate(Sim s, Event x) { Drama.Relieve(s, 15f); Auras.OnFinished(s, x.TargetObject as Sims3.Gameplay.Abstracts.GameObject); });
        }

        private static ListenerAction OnParted(Event e)
        {
            return With(e, delegate(Sim s, Event x) { Keepsakes.OnGone(s, x.TargetObject as Sims3.Gameplay.Objects.HobbiesSkills.ImageObject); });
        }

        private static ListenerAction OnWentToWork(Event e) { return With(e, delegate(Sim s, Event x) { WorkDay.Start(s); }); }
        private static ListenerAction OnFinishedWork(Event e) { return With(e, delegate(Sim s, Event x) { WorkDay.Finish(s, false); }); }
        private static ListenerAction OnFinishedSchool(Event e) { return With(e, delegate(Sim s, Event x) { WorkDay.Finish(s, true); }); }
        private static ListenerAction OnWoohoo(Event e) { return With(e, delegate(Sim s, Event x) { Intimacy.OnWoohoo(s, x.TargetObject as Sim); }); }
        private static ListenerAction OnPromotion(Event e) { return With(e, delegate(Sim s, Event x) { Timeline.Add(s, "LifePromotion", s.Occupation == null ? "" : s.Occupation.CareerName); Memories.Add(s, MemoryKind.Promoted, 0, s.Occupation == null ? "" : s.Occupation.CareerName); }); }
        private static ListenerAction OnFired(Event e) { return With(e, delegate(Sim s, Event x) { Timeline.Add(s, "LifeFired", ""); Memories.Add(s, MemoryKind.Fired, 0, ""); Memories.TellFamily(s, MemoryKind.FamilyFired); }); }
        private static ListenerAction OnGraduated(Event e) { return With(e, delegate(Sim s, Event x) { Timeline.Add(s, "LifeGraduate", ""); Memories.Add(s, MemoryKind.Graduated, 0, ""); Memories.TellFamily(s, MemoryKind.FamilyGraduate); }); }
        private static ListenerAction OnAge(Event e) { return With(e, delegate(Sim s, Event x) { Timeline.Add(s, "LifeAge", ""); Memories.Add(s, MemoryKind.GrewUp, 0, ""); }); }

        // Le jeu envoie le meme geste pour chacun des deux Sims, dans un ordre ou dans l'autre.
        private static ulong sTalkFrom, sTalkTo;
        private static float sTalkHour = -1f;

        private static bool IsTalk(Sim from, Sim to)
        {
            ulong a = from.SimDescription.SimDescriptionId, b = to.SimDescription.SimDescriptionId;
            float gap = EmotionEngine.Now() - sTalkHour;
            return MemoryTalks.IsTalk(Store.Find(a), b, "Apologize") || Feuds.Pending(Store.Find(a), b, "Apologize") || sTalkFrom == a && sTalkTo == b && gap >= 0f && gap < 0.1f;
        }

        private static ListenerAction OnSocial(Event e)
        {
            try
            {
                SocialEvent social = e as SocialEvent;
                Sim sim = e.Actor as Sim;
                if (Store.sDisabled || social == null || !EmotionEngine.CanFeel(sim)) return ListenerAction.Keep;
                SimState state = Store.Find(sim.SimDescription.SimDescriptionId);
                Sim other = e.TargetObject as Sim;
                if (state == null || other == null || other.SimDescription == null) return ListenerAction.Keep;

                // Une conversation sur un souvenir : l'autre peut aussi la refuser.
                bool lettered = !social.WasRecipient && EmotionEngine.CanFeel(other) && Letters.OnSocial(sim, state, other, social.SocialName, social.WasAccepted);
                bool talked = !lettered && !social.WasRecipient && EmotionEngine.CanFeel(other) && MemoryTalks.OnSocial(sim, state, other, social.SocialName, social.WasAccepted);
                if (!lettered && !talked && !social.WasRecipient && EmotionEngine.CanFeel(other)) talked = Feuds.OnSocial(sim, state, other, social.SocialName, social.WasAccepted);
                if (talked)
                {
                    sTalkFrom = sim.SimDescription.SimDescriptionId;
                    sTalkTo = other.SimDescription.SimDescriptionId;
                    sTalkHour = EmotionEngine.Now();
                }
                bool tasted = !talked && !social.WasRecipient && EmotionEngine.CanFeel(other) && TasteTalks.OnSocial(sim, state, other, social.SocialName, social.WasAccepted);
                if (!talked && !tasted && !social.WasRecipient && EmotionEngine.CanFeel(other)) Family.OnSocial(sim, state, other, social.SocialName, social.WasAccepted);
                if (!social.WasAccepted)
                {
                    if (!social.WasRecipient && EmotionEngine.CanFeel(other)) Moves.OnSocial(sim, state, other, social.SocialName, false);
                    return ListenerAction.Keep;
                }

                if (!social.WasRecipient && social.SocialName == "Apologize") Growth.Did(sim, Deed.Apology, 3f);
                if (social.WasRecipient && social.SocialName == "Apologize" && !IsTalk(other, sim))
                {
                    Feuds.Soothe(sim.SimDescription, other.SimDescription);
                    if (Memories.Forgive(state, other.SimDescription.SimDescriptionId, EmotionEngine.Now())
                        && (sim.IsSelectable || other.IsSelectable))
                    {
                        Notify(sim, EmotionText.Get("Forgiven", sim.FirstName, other.FirstName), EmotionStyle.Icon(Emotion.Happy, 1));
                    }
                }
                else if (!talked && !lettered && !social.WasRecipient && (social.SocialName == "Gossip" || RandomUtil.RandomChance(8f)))
                {
                    Rumors.Tell(sim, other);
                }
                Relationship rel = Relationship.Get(sim, other, false);
                float liking = rel == null ? 0f : rel.LTR.Liking;
                if (state.Pressure > 0f && liking >= 60f) Drama.Relieve(sim, 10f); // parler a un vrai ami soulage
                Wishes.FromSocial(sim, state, social.SocialName, liking);
                if (social.WasRecipient)
                {
                    ActionEffects.OnReceived(sim, other, social.SocialName);
                    Grief.OnReceived(state, social.SocialName);
                    Family.OnReceived(sim, other, social.SocialName);
                }
                if (!social.WasRecipient)
                {
                    if (social.SocialName == "Apologize") Echoes.Ease(state, other.FirstName);
                    if (EmotionEngine.CanFeel(other)) Moves.OnSocial(sim, state, other, social.SocialName, true);
                    if (Intimacy.IsAmorous(social.SocialName))
                    {
                        Intimacy.NoticeFlirt(sim, other);
                        if (!tasted) TasteTalks.OnFlirt(sim, other);
                    }
                }
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        // Envoye une fois pour chaque parent.
        private static ListenerAction OnHadBaby(Event e)
        {
            try
            {
                if (!Store.sDisabled)
                {
                    Memories.Add(e.Actor as Sim, MemoryKind.Birth, 0, "");
                    Memories.TellFamily(e.Actor as Sim, MemoryKind.FamilyBirth);
                    HomeMood.Change(e.Actor as Sim, 12f);
                }
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction Remember(Event e, MemoryKind kind)
        {
            try
            {
                Sim other = e.TargetObject as Sim;
                Sim sim = e.Actor as Sim;
                if (Store.sDisabled || sim == null || other == null || other == sim || other.SimDescription == null) return ListenerAction.Keep;
                Memories.Add(sim, kind, other.SimDescription.SimDescriptionId, other.FirstName);
                if (kind == MemoryKind.Dispute && EmotionEngine.CanFeel(other)) // celui qui a provoque la dispute s'en souvient aussi, dans le livre seulement
                {
                    SimState proud = Store.Find(other.SimDescription.SimDescriptionId);
                    bool felt = proud != null && proud.Level > 0;
                    MemoryBook.Moment(other, MemoryBook.Quarrel, felt ? (Emotion)proud.Emotion : Emotion.Angry, felt ? proud.Level : 0,
                        EmotionText.Memory(kind, sim.FirstName), sim.SimDescription.SimDescriptionId, 24f, other.FirstName, sim.FirstName);
                }
                switch (kind)
                {
                    case MemoryKind.Dispute:
                        HomeMood.Change(sim, -4f);
                        Pets.OnNoise(other, Pets.Quarrel);
                        if (RandomUtil.RandomChance(35f)) Rumors.Witnessed(other, sim, RumorKind.Dispute, 3f); // une pique n'en fait pas toujours une histoire
                        break;
                    case MemoryKind.Fight:
                        HomeMood.Change(sim, -10f);
                        Pets.OnNoise(other, Pets.Fight);
                        if (RandomUtil.RandomChance(50f)) Rumors.Witnessed(other, sim, RumorKind.Fight, 6f);
                        break;
                    case MemoryKind.Betrayal:
                        // Prise sur le fait : inutile que la jalousie "decouvre" la meme histoire plus tard.
                        SimState cheat = Store.Find(other.SimDescription.SimDescriptionId);
                        if (cheat != null && sim.SimDescription.Partner == other.SimDescription) cheat.LastAffair = 0f;
                        HomeMood.Change(sim, -25f);
                        Rumors.Witnessed(other, sim, RumorKind.Betrayal, 9f);
                        Memories.SpreadGrudge(sim, other);
                        break;
                    case MemoryKind.Marriage:
                        Memories.TellFamily(sim, MemoryKind.FamilyMarriage);
                        HomeMood.Change(sim, 12f);
                        break;
                }
            }
            catch (Exception ex) { Error(ex); }
            return ListenerAction.Keep;
        }

        private static ListenerAction OnMeanSocial(Event e) { return Remember(e, MemoryKind.Dispute); }
        private static ListenerAction OnFought(Event e) { return Remember(e, MemoryKind.Fight); }
        private static ListenerAction OnBetrayed(Event e) { return Remember(e, MemoryKind.Betrayal); }
        private static ListenerAction OnFirstKiss(Event e) { return Remember(e, MemoryKind.FirstKiss); }
        private static ListenerAction OnMarriage(Event e) { return Remember(e, MemoryKind.Marriage); }

        // A lancer avant de retirer le mod, puis sauvegarder.
        public static void Uninstall()
        {
            Travels.Arrive();
            Store.sDisabled = true;
            foreach (ulong id in Store.Ids())
            {
                SimDescription desc = SimDescription.Find(id);
                if (desc == null) continue;
                SimState state = Store.Find(id);
                MemoryBook.Erase(desc);
                EmotionEngine.RemoveSkills(desc, state);
                Orientation.Release(desc, state);
                if (desc.CreatedSim != null) Walks.Clear(desc.CreatedSim, state);
            }
            foreach (Sim sim in LotManager.Actors)
            {
                if (sim == null || sim.BuffManager == null) continue;
                for (int i = 1; i < EmotionResolver.Count; i++)
                {
                    BuffNames guid = EmotionBuff.GuidOf((Emotion)i);
                    if (sim.BuffManager.HasElement(guid)) sim.BuffManager.RemoveElement(guid);
                }
            }
            List<CustomSetting> changed = CustomSettings.Changed();
            Store.Clear();
            CustomSettings.Announce(changed); // les reglages d'autres mods reviennent a leur valeur d'origine
        }

        public static void Notify(Sim sim, string text) { Notify(sim, text, null); }

        public static void Notify(Sim sim, string text, string icon)
        {
            if (!kNotifications && sim != null) return;
            // Pendant le chargement, le jeu jette les notifications sans rien dire : garder celles du mod pour plus tard.
            if (sim == null && NotificationManager.Instance == null)
            {
                sWaiting.Add(text);
                if (sNoticeTask == ObjectGuid.InvalidObjectGuid) sNoticeTask = Simulator.AddObject(new NoticeTask());
                return;
            }
            StyledNotification.Format format = new StyledNotification.Format(text,
                sim == null || !kNotificationPortraits ? ObjectGuid.InvalidObjectGuid : sim.ObjectId,
                ObjectGuid.InvalidObjectGuid, StyledNotification.NotificationStyle.kSystemMessage);
            if (icon == null) StyledNotification.Show(format); else StyledNotification.Show(format, icon);
        }

        // Affiche les notifications gardees, une fois la partie vraiment ouverte.
        public class NoticeTask : Task
        {
            public NoticeTask() { }

            public override void Simulate()
            {
                while (NotificationManager.Instance == null || !GameStates.IsLiveState)
                {
                    Simulator.Sleep(30);
                    if (sNoticeTask == ObjectGuid.InvalidObjectGuid) { Simulator.DestroyObject(ObjectId); return; } // un autre monde a pris la place
                }
                try
                {
                    List<string> texts = new List<string>(sWaiting);
                    sWaiting.Clear();
                    foreach (string text in texts) Notify(null, text);
                }
                catch (Exception ex) { Log.Error(ex); }
                sNoticeTask = ObjectGuid.InvalidObjectGuid;
                Simulator.DestroyObject(ObjectId);
            }
        }

        // Une seule alerte par session, pour ne pas noyer le joueur.
        public static void Error(Exception ex)
        {
            Log.Error(ex);
            if (sErrorShown) return;
            sErrorShown = true;
            try { Notify(null, EmotionText.Get("Error", ex.ToString())); }
            catch (Exception) { sErrorShown = false; }
        }
    }
}
