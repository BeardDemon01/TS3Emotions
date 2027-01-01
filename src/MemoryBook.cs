using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Ecrit les souvenirs du mod dans le livre "Souvenirs" du jeu, comme un souvenir personnalise sans image.
    // Ils appartiennent alors au jeu : sauvegarde, voyage et suppression sont les siens, et ils restent sans le mod.
    // Le souvenir est ecrit tout de suite ; si le jeu cree ensuite le sien, Follow garde celui du jeu.
    public static class MemoryBook
    {
        private const int kMark = 0x454D5400;     // reconnait nos souvenirs ; le jeu ignore ce nombre quand le texte est personnalise
        private const int kFreePlaces = 50;       // places toujours laissees au jeu
        private const float kSameMoment = 60f;    // minutes entre notre souvenir et celui du jeu pour le meme evenement
        private const float kLateGame = 26f * 60f; // le jeu montre certains de ses souvenirs plus tard

        // Suite de MemoryKind, seulement pour le livre. Ne pas changer : valeurs ecrites dans les sauvegardes.
        public const int Strong = 8, Quarrel = 9, Burst = 10, Work = 11, Trait = 12;

        public static bool GameAllows { get { return LifeEventManager.sIsLifeEventManagerEnabled; } }
        public static bool Active { get { return Main.kMemoryBook && !Store.sNoBook && GameAllows; } }

        private static LifeEventManager BookOf(SimDescription d) { return d == null ? null : d.LifeEventManager as LifeEventManager; }

        public static bool IsOurs(LifeEventManager.LifeEvent e) { return e.mId == 0 && (e.mInputNumber & ~0xFF) == kMark; }

        // Evenements pour lesquels le jeu peut deja creer un souvenir. Fixe : jamais de tableau a refaire.
        private static readonly EventTypeId[] kNone = new EventTypeId[0];
        private static readonly EventTypeId[] kGameFirstKiss = new EventTypeId[] { EventTypeId.kHadFirstKiss, EventTypeId.kSimKissed };
        private static readonly EventTypeId[] kGameMarriage = new EventTypeId[] { EventTypeId.kMarriage };
        private static readonly EventTypeId[] kGameBirth = new EventTypeId[] { EventTypeId.kHadBaby, EventTypeId.kNewBaby, EventTypeId.kNewBabySingle,
            EventTypeId.kNewBabyTwins, EventTypeId.kNewBabyTriplets, EventTypeId.kHadGhostBaby, EventTypeId.kChildBornOrAdopted };
        private static readonly EventTypeId[] kGameDeath = new EventTypeId[] { EventTypeId.kSimDied, EventTypeId.kSelectableSimDied, EventTypeId.kMournedSim };
        private static readonly EventTypeId[] kGameFirstNight = new EventTypeId[] { EventTypeId.kHadFirstWoohoo, EventTypeId.kWooHooed };
        private static readonly EventTypeId[] kGameBetrayal = new EventTypeId[] { EventTypeId.kCaughtSimCheatingOnMe, EventTypeId.kCaughtCheatingOnPartner };
        private static readonly EventTypeId[] kGameFight = new EventTypeId[] { EventTypeId.kFought };
        private static readonly EventTypeId[] kGameGrewUp = new EventTypeId[] { EventTypeId.kSimAgeTransition, EventTypeId.kAgedUpWell, EventTypeId.kGotChildAndAgeTransition };
        private static readonly EventTypeId[] kGameGraduated = new EventTypeId[] { EventTypeId.kGraduated };
        private static readonly EventTypeId[] kGamePromoted = new EventTypeId[] { EventTypeId.kEventCareerPromotion, EventTypeId.kEventCareerPromoteOrDemote };
        private static readonly EventTypeId[] kGameFired = new EventTypeId[] { EventTypeId.kCareerFired };

        private static EventTypeId[] GameEvents(MemoryKind kind)
        {
            switch (kind)
            {
                case MemoryKind.FirstKiss: return kGameFirstKiss;
                case MemoryKind.Marriage: return kGameMarriage;
                case MemoryKind.Birth: return kGameBirth;
                case MemoryKind.Death: return kGameDeath;
                case MemoryKind.FirstNight: return kGameFirstNight;
                case MemoryKind.Betrayal: return kGameBetrayal;
                case MemoryKind.Fight: return kGameFight;
                case MemoryKind.GrewUp: return kGameGrewUp;
                case MemoryKind.Graduated: return kGameGraduated;
                case MemoryKind.Promoted: return kGamePromoted;
                case MemoryKind.Fired: return kGameFired;
                default: return kNone;
            }
        }

        private static int KindOf(LifeEventManager.LifeEvent e) { return e.mInputNumber & 0x7F; }

        private static float Now() { return EmotionEngine.Now(); }

        private static float Age(LifeEventManager.LifeEvent e) { return SimClock.ElapsedTime(TimeUnit.Minutes, e.mTimestamp); }

        private static float Gap(LifeEventManager.LifeEvent a, LifeEventManager.LifeEvent b)
        {
            return Math.Abs(SimClock.ElapsedTime(TimeUnit.Minutes, a.mTimestamp, b.mTimestamp));
        }

        private static string Feeling(Sim sim, Emotion e, int level)
        {
            return EmotionText.Get("BookFeeling", EmotionText.Name(e, level, sim.IsFemale));
        }

        // Le debut de la ligne "Emotion ressentie", pour ne jamais l'ajouter deux fois.
        private static bool HasFeeling(string text) { return text != null && text.Contains(EmotionText.Get("BookFeeling", "").Trim()); }

        private static void AddFeeling(LifeEventManager.LifeEvent e, SimDescription owner, string feeling)
        {
            string text = e.GetLocalizedDescription(owner);
            if (!HasFeeling(text)) e.UpdateDescription(text + "\n\n" + feeling);
        }

        // Inscrit tout souvenir du mod qui n'est pas encore dans le livre : le nouveau, ceux d'une ancienne version,
        // et ceux d'un Sim qui vient d'entrer dans le foyer.
        public static void Sync(Sim sim, SimState state)
        {
            if (!sim.IsSelectable || !Active) return;
            SimDescription owner = sim.SimDescription;
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            foreach (MemoryEntry m in state.Memories)
            {
                if (m.Booked) continue;
                m.Booked = true; // meme en cas d'erreur : ne pas recommencer sans fin
                string other = string.IsNullOrEmpty(m.OtherName) ? EmotionText.Get("SomeoneClose") : m.OtherName;
                string feeling = Feeling(sim, (Emotion)m.Emotion, m.Strength >= 9f ? 3 : m.Strength >= 6f ? 2 : 1);
                CustomMemory custom = CustomMemories.Find(m.Key);
                string text = !CustomMemories.IsCustom(m.Kind) ? EmotionText.Get("BookText" + m.Kind, sim.FirstName, other) + "\n\n"
                    : custom == null || custom.Text == null ? "" : EmotionText.Fill(custom.Text, sim.FirstName, other) + "\n\n";
                LifeEventManager.LifeEvent page = Make(m.Kind, EmotionText.Memory(m), text + feeling, m.OtherId, m.Hour);
                page.mNature = Memories.IsPainful(m) ? LifeEventNature.Negative : LifeEventNature.Positive;
                if (FindOurs(book, m.Kind, page) != null) continue; // ecrit par la version 0.10.0
                if (m.Kind == (int)MemoryKind.Dispute && FindOurs(book, Quarrel, page) != null) continue; // la meme dispute, vue de l'autre cote
                if (m.Kind == (int)MemoryKind.Fight)
                {
                    // La dispute qui a mene a la bagarre laisse sa place.
                    string quarrel = EmotionText.Memory(MemoryKind.Dispute, m.OtherName);
                    foreach (LifeEventManager.LifeEvent old in Ours(book)) if (old.mCustomName == quarrel && Gap(old, page) <= kSameMoment) Forget(book, owner, old);
                }
                LifeEventManager.LifeEvent twin = FindTwin(book, (MemoryKind)m.Kind, page);
                if (twin != null) AddFeeling(twin, owner, feeling);
                else m.Booked = Insert(sim, book, page); // refuse : le livre se vide tout seul, on reessaie au prochain tour
            }
        }

        // Un moment qui n'a de place que dans le livre : dispute provoquee, emotion tres forte, oeuvre...
        public static bool Moment(Sim sim, int kind, Emotion e, int level, string title, ulong otherId, float hoursApart, params string[] args)
        {
            if (!sim.IsSelectable || !Active) return false;
            LifeEventManager book = BookOf(sim.SimDescription);
            if (book == null) return false;
            foreach (LifeEventManager.LifeEvent old in Ours(book))
            {
                if ((kind == Strong ? KindOf(old) == kind : old.mCustomName == title) && Age(old) < hoursApart * 60f) return false;
            }
            if (kind == Quarrel)
            {
                string fight = EmotionText.Memory(MemoryKind.Fight, args[1]); // deja raconte, en plus grave
                foreach (LifeEventManager.LifeEvent old in Ours(book)) if (old.mCustomName == fight && Age(old) < kSameMoment) return false;
            }
            string text = EmotionText.Get("BookText" + kind, args);
            if (level > 0) text += "\n\n" + Feeling(sim, e, level);
            LifeEventManager.LifeEvent page = Make(kind, title, text, otherId, Now());
            page.mNature = kind == Quarrel || kind == Burst ? LifeEventNature.Negative : LifeEventNature.Neutral;
            if (!Insert(sim, book, page)) return false;
            MemoryTalks.Keep(sim, kind, e, otherId, args.Length > 1 ? args[1] : "");
            return true;
        }

        // Une emotion poussee a son maximum, au plus une fois par periode, et pas si le livre raconte deja ce moment.
        public static void NoteStrong(Sim sim, SimState state)
        {
            if (!sim.IsSelectable || !Active || state.Level < 3 || Main.kStrongMemoryDays <= 0) return;
            LifeEventManager book = BookOf(sim.SimDescription);
            if (book == null) return;
            foreach (ILifeEvent e in book.GetVisibleLifeEvents()) if (Age((LifeEventManager.LifeEvent)e) < 120f) return;
            string name = EmotionText.Name((Emotion)state.Emotion, 3, sim.IsFemale);
            Moment(sim, Strong, (Emotion)state.Emotion, 0, EmotionText.Get("BookStrong", name), 0, Main.kStrongMemoryDays * 24f,
                sim.FirstName, name, string.IsNullOrEmpty(state.Cause) ? "" : EmotionText.Get("MainCause", state.Cause));
        }

        // Apres chaque calcul d'un Sim du foyer : l'emotion du moment s'ajoute aux souvenirs que le jeu vient de creer.
        public static void Follow(Sim sim, SimState state)
        {
            if (!sim.IsSelectable || !Active) return;
            Sync(sim, state);
            SimDescription owner = sim.SimDescription;
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            foreach (ILifeEvent visible in book.GetVisibleLifeEvents())
            {
                LifeEventManager.LifeEvent e = (LifeEventManager.LifeEvent)visible;
                if (e.mId == 0) continue; // a nous, ou ecrit par le joueur
                float age = Age(e);
                if (age < 0f || age > kLateGame) continue;
                LifeEventManager.LifeEvent ours = null;
                for (int kind = 0; kind <= Memories.Last && ours == null; kind++) if (IsAbout(e, (MemoryKind)kind)) ours = FindOurs(book, kind, e);
                if (ours != null)
                {
                    // Le meme moment, raconte par le jeu : garder le sien, avec notre emotion.
                    string text = ours.mCustomDescription;
                    int at = text == null ? -1 : text.LastIndexOf("\n\n");
                    if (at >= 0 && HasFeeling(text.Substring(at))) AddFeeling(e, owner, text.Substring(at + 2));
                    Forget(book, owner, ours);
                }
                else if (age <= kSameMoment && state.Level > 0 && !state.Asleep) AddFeeling(e, owner, Feeling(sim, (Emotion)state.Emotion, state.Level));
            }
        }

        private static LifeEventManager.LifeEvent Make(int kind, string title, string text, ulong otherId, float hour)
        {
            LifeEventManager.LifeEvent page = new LifeEventManager.LifeEvent(title, text, ResourceKey.kInvalidResourceKey);
            page.mInputNumber = kMark + kind;
            if (Now() - hour > 0.1f) page.mTimestamp = new DateAndTime(SimClock.ConvertToTicks(hour, TimeUnit.Hours)); // a sa vraie date
            SimDescription other = otherId == 0 ? null : SimDescription.Find(otherId);
            if (other != null) page.mNodeSubject = ActiveNodeBase.NodeSubject.Create(DreamNodePrimitive.InputSubjectType.Sim, other);
            return page;
        }

        // Jamais d'image : le livre montre seulement la couleur du souvenir, et rien ne pese dans la sauvegarde.
        private static bool Insert(Sim sim, LifeEventManager book, LifeEventManager.LifeEvent page)
        {
            if (!MakeRoom(book, sim.SimDescription, page)) return false;
            book.AddCustomLifeEvent(page);
            book.OnLifeEventBecameVisible();
            return true;
        }

        // Ce souvenir du jeu parle-t-il de ce genre d'evenement ?
        private static bool IsAbout(LifeEventManager.LifeEvent e, MemoryKind kind)
        {
            if (LifeEventManager.sData == null) return false; // les souvenirs du jeu peuvent etre coupes par un autre mod
            foreach (EventTypeId id in GameEvents(kind))
            {
                List<LifeEventManager.LifeEventData> all;
                if (!LifeEventManager.sData.TryGetValue(id, out all)) continue;
                foreach (LifeEventManager.LifeEventData data in all) if (data.Id == e.mId) return true;
            }
            return false;
        }

        private static LifeEventManager.LifeEvent FindTwin(LifeEventManager book, MemoryKind kind, LifeEventManager.LifeEvent page)
        {
            foreach (ILifeEvent visible in book.GetVisibleLifeEvents())
            {
                LifeEventManager.LifeEvent e = (LifeEventManager.LifeEvent)visible;
                // Celui de cet evenement-ci, pas un ancien.
                if (e.mId != 0 && Gap(e, page) <= kSameMoment && IsAbout(e, kind)) return e;
            }
            return null;
        }

        private static LifeEventManager.LifeEvent FindOurs(LifeEventManager book, int kind, LifeEventManager.LifeEvent near)
        {
            // Sans copie de liste : le livre bouge pendant qu'on le lit (une page s'efface, une autre entre).
            List<LifeEventManager.LifeEvent> custom;
            if (!book.mLifeEvents.TryGetValue(0, out custom)) return null;
            foreach (LifeEventManager.LifeEvent e in custom)
            {
                if (!e.IsVisible || !IsOurs(e) || KindOf(e) != kind || Gap(e, near) > kSameMoment) continue;
                // Deux disputes dans l'heure, avec deux Sims, sont bien deux souvenirs.
                if (near.mId == 0 && e.mCustomName != near.mCustomName) continue;
                return e;
            }
            return null;
        }

        // Gravite d'un souvenir : quand la place manque, le moins grave s'efface le premier.
        public static int Gravity(int kind)
        {
            if (CustomMemories.IsCustom(kind)) return kind - CustomMemories.kFirst;
            switch (kind)
            {
                case (int)MemoryKind.Death: return 10;
                case (int)MemoryKind.Betrayal: return 9;
                case (int)MemoryKind.Marriage:
                case (int)MemoryKind.Birth: return 8;
                case (int)MemoryKind.Fight: return 7;
                case (int)MemoryKind.FirstNight:
                case (int)MemoryKind.FirstKiss: return 6;
                case (int)MemoryKind.FamilyGrudge:
                case (int)MemoryKind.Fired:
                case (int)MemoryKind.Graduated:
                case Burst: return 5;
                case (int)MemoryKind.GrewUp:
                case (int)MemoryKind.Promoted:
                case Trait: return 4;
                case Work: return 3;
                case (int)MemoryKind.FamilyMarriage:
                case (int)MemoryKind.FamilyBirth:
                case (int)MemoryKind.FamilyGraduate:
                case (int)MemoryKind.FamilyFired:
                case Strong: return 2;
                default: return 1; // disputes
            }
        }

        // Le mod ne remplit jamais le livre. Sans place, le souvenir le moins grave s'efface et, a gravite egale, le plus ancien.
        // Si c'est le nouveau, il n'est pas ecrit.
        private static bool MakeRoom(LifeEventManager book, SimDescription owner, LifeEventManager.LifeEvent page)
        {
            List<LifeEventManager.LifeEvent> ours = Ours(book);
            if (ours.Count < Main.kMaxBookMemories && book.mCurrentNumberOfVisibleLifeEvents < LifeEventManager.kMaximumNumberOfMemories - kFreePlaces) return true;
            LifeEventManager.LifeEvent least = page;
            foreach (LifeEventManager.LifeEvent e in ours) if (Weighs(e, least) < 0) least = e;
            if (least == page) return false;
            Forget(book, owner, least);
            return true;
        }

        // Negatif si a doit s'effacer avant b.
        private static int Weighs(LifeEventManager.LifeEvent a, LifeEventManager.LifeEvent b)
        {
            int gap = Gravity(KindOf(a)) - Gravity(KindOf(b));
            return gap != 0 ? gap : a.mTimestamp.Ticks.CompareTo(b.mTimestamp.Ticks);
        }

        private static List<LifeEventManager.LifeEvent> Ours(LifeEventManager book)
        {
            List<LifeEventManager.LifeEvent> list = new List<LifeEventManager.LifeEvent>(), custom;
            if (book.mLifeEvents.TryGetValue(0, out custom)) foreach (LifeEventManager.LifeEvent e in custom) if (e.IsVisible && IsOurs(e)) list.Add(e);
            return list;
        }

        private static void Forget(LifeEventManager book, SimDescription owner, LifeEventManager.LifeEvent e)
        {
            e.Forget(owner); // efface aussi la photo, s'il en a une (version 0.10.0)
            book.mLifeEvents[0].Remove(e);
        }

        // La page d'un seul souvenir.
        public static void Remove(SimDescription owner, MemoryEntry m)
        {
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            LifeEventManager.LifeEvent page = FindOurs(book, m.Kind, Make(m.Kind, EmotionText.Memory(m), "", 0, m.Hour));
            // Apres un voyage, le livre garde l'heure de l'autre monde : retrouver alors la page par son titre.
            if (page == null) page = Ours(book).Find(delegate(LifeEventManager.LifeEvent e) { return KindOf(e) == m.Kind && e.mCustomName == EmotionText.Memory(m); });
            if (page != null) Forget(book, owner, page);
        }

        // Retirer nos pages, jamais celles du jeu ou du joueur.
        public static void Erase(SimDescription owner)
        {
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            foreach (LifeEventManager.LifeEvent e in Ours(book)) Forget(book, owner, e);
        }

        public static void EraseAll()
        {
            foreach (ulong id in Store.Ids()) Erase(SimDescription.Find(id));
        }
    }
}
