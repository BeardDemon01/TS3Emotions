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
    // Ecrit les souvenirs du mod dans le livre "Souvenirs" du jeu, avec une photo, comme un souvenir personnalise.
    // Ils appartiennent alors au jeu : sauvegarde, voyage et suppression sont les siens, et ils restent sans le mod.
    public static class MemoryBook
    {
        private const int kMark = 0x454D5400;     // reconnait nos souvenirs ; le jeu ignore ce nombre quand le texte est personnalise
        private const float kWaitMinutes = 30f;   // le temps que le jeu ecrive les siens
        private const int kFreePlaces = 50;       // places toujours laissees au jeu

        public class Page
        {
            public SimDescription Owner;
            public MemoryKind Kind;
            public float Hour;
            public LifeEventManager.LifeEvent Event;
            public string Feeling;
        }

        private static readonly List<Page> sWaiting = new List<Page>();

        public static bool Active { get { return Main.kMemoryBook && LifeEventManager.sIsLifeEventManagerEnabled; } }

        public static void Reset() { sWaiting.Clear(); }

        private static LifeEventManager BookOf(SimDescription d) { return d == null ? null : d.LifeEventManager as LifeEventManager; }

        public static bool IsOurs(LifeEventManager.LifeEvent e) { return e.mId == 0 && (e.mInputNumber & ~0xFF) == kMark; }

        // Evenements pour lesquels le jeu peut deja creer un souvenir.
        private static EventTypeId[] GameEvents(MemoryKind kind)
        {
            switch (kind)
            {
                case MemoryKind.FirstKiss: return new EventTypeId[] { EventTypeId.kHadFirstKiss, EventTypeId.kSimKissed };
                case MemoryKind.Marriage: return new EventTypeId[] { EventTypeId.kMarriage };
                case MemoryKind.Birth: return new EventTypeId[] { EventTypeId.kHadBaby, EventTypeId.kNewBaby, EventTypeId.kNewBabySingle,
                    EventTypeId.kNewBabyTwins, EventTypeId.kNewBabyTriplets, EventTypeId.kHadGhostBaby, EventTypeId.kChildBornOrAdopted };
                case MemoryKind.Death: return new EventTypeId[] { EventTypeId.kSimDied, EventTypeId.kSelectableSimDied, EventTypeId.kMournedSim };
                case MemoryKind.FirstNight: return new EventTypeId[] { EventTypeId.kHadFirstWoohoo, EventTypeId.kWooHooed };
                case MemoryKind.Betrayal: return new EventTypeId[] { EventTypeId.kCaughtSimCheatingOnMe, EventTypeId.kCaughtCheatingOnPartner };
                default: return new EventTypeId[0];
            }
        }

        public static void Add(Sim sim, MemoryEntry m)
        {
            Page page = Queue(sim, m);
            if (page == null) return;
            // La photo se prend tout de suite, dans sa propre tache.
            Simulator.AddObject(new Sims3.Gameplay.OneShotFunctionTask(delegate
            {
                try { if (!sim.HasBeenDestroyed) page.Event.SetSnapshot(BookOf(sim.SimDescription).GetScreenshot(page.Event, null)); }
                catch (Exception ex) { Main.Error(ex); }
            }));
        }

        public static Page Queue(Sim sim, MemoryEntry m)
        {
            // Si le joueur a coupe les souvenirs dans les options du jeu, ne rien ecrire.
            if (!Active || BookOf(sim.SimDescription) == null) return null;
            MemoryKind kind = (MemoryKind)m.Kind;
            Page page = new Page();
            page.Owner = sim.SimDescription;
            page.Kind = kind;
            page.Hour = m.Hour;
            page.Feeling = EmotionText.Get("BookFeeling", EmotionText.Name((Emotion)m.Emotion, m.Strength >= 9f ? 3 : m.Strength >= 6f ? 2 : 1, sim.IsFemale));
            string text = EmotionText.Get("BookText" + m.Kind, sim.FirstName, string.IsNullOrEmpty(m.OtherName) ? EmotionText.Get("SomeoneClose") : m.OtherName) + "\n\n" + page.Feeling;
            page.Event = new LifeEventManager.LifeEvent(EmotionText.Memory(kind, m.OtherName), text, ResourceKey.kInvalidResourceKey);
            page.Event.mInputNumber = kMark + m.Kind;
            page.Event.mNature = kind == MemoryKind.Death || Memories.IsBad(m.Kind) ? LifeEventNature.Negative : LifeEventNature.Positive;
            SimDescription other = m.OtherId == 0 ? null : SimDescription.Find(m.OtherId);
            if (other != null) page.Event.mNodeSubject = ActiveNodeBase.NodeSubject.Create(DreamNodePrimitive.InputSubjectType.Sim, other);
            sWaiting.Add(page);
            return page;
        }

        // Appele a chaque minute de jeu.
        public static void Run()
        {
            if (sWaiting.Count == 0) return;
            float now = EmotionEngine.Now();
            for (int i = 0; i < sWaiting.Count; )
            {
                Page page = sWaiting[i];
                if ((now - page.Hour) * 60f < kWaitMinutes) { i++; continue; }
                sWaiting.RemoveAt(i);
                try { Write(page); }
                catch (Exception ex) { Main.Error(ex); }
            }
        }

        private static void Write(Page page)
        {
            SimDescription owner = page.Owner;
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            LifeEventManager.LifeEvent twin = FindTwin(book, page);
            if (twin != null)
            {
                // Le jeu a deja ce souvenir : y ajouter seulement l'emotion, et jeter notre photo.
                twin.UpdateDescription(twin.GetLocalizedDescription(owner) + "\n\n" + page.Feeling);
                if (page.Event.HasSnapshot) World.DeleteTravelDBResource(page.Event.mSnapshot);
                return;
            }
            if (!MakeRoom(book, owner))
            {
                if (page.Event.HasSnapshot) World.DeleteTravelDBResource(page.Event.mSnapshot);
                return;
            }
            // Pas de photo possible (terrain non affiche) : l'image de l'emotion la remplace.
            if (!page.Event.HasSnapshot) page.Event.SetSnapshot(EmotionStyle.IconKey((Emotion)Memories.EmotionOf(page.Kind), 3));
            book.AddCustomLifeEvent(page.Event);
            book.OnLifeEventBecameVisible();
        }

        private static LifeEventManager.LifeEvent FindTwin(LifeEventManager book, Page page)
        {
            if (LifeEventManager.sData == null) return null;
            foreach (EventTypeId id in GameEvents(page.Kind))
            {
                List<LifeEventManager.LifeEventData> all;
                if (!LifeEventManager.sData.TryGetValue(id, out all)) continue;
                foreach (LifeEventManager.LifeEventData data in all)
                {
                    List<LifeEventManager.LifeEvent> events;
                    if (!book.mLifeEvents.TryGetValue(data.Id, out events)) continue;
                    foreach (LifeEventManager.LifeEvent e in events)
                    {
                        // Celui de cet evenement-ci, pas un ancien.
                        float gap = page.Event.mTimestamp.Ticks >= e.mTimestamp.Ticks
                            ? SimClock.ElapsedTime(TimeUnit.Minutes, e.mTimestamp, page.Event.mTimestamp)
                            : SimClock.ElapsedTime(TimeUnit.Minutes, page.Event.mTimestamp, e.mTimestamp);
                        if (e.IsVisible && gap <= 60f) return e;
                    }
                }
            }
            return null;
        }

        // Le mod ne remplit jamais le livre : il oublie d'abord sa plus vieille dispute, sinon il n'ecrit plus.
        private static bool MakeRoom(LifeEventManager book, SimDescription owner)
        {
            List<LifeEventManager.LifeEvent> ours = Ours(book);
            if (ours.Count < Main.kMaxBookMemories && book.mCurrentNumberOfVisibleLifeEvents < LifeEventManager.kMaximumNumberOfMemories - kFreePlaces) return true;
            LifeEventManager.LifeEvent oldest = null;
            foreach (LifeEventManager.LifeEvent e in ours)
            {
                if (e.mInputNumber - kMark != (int)MemoryKind.Dispute) continue;
                if (oldest == null || e.mTimestamp.Ticks < oldest.mTimestamp.Ticks) oldest = e;
            }
            if (oldest == null) return false;
            Forget(book, owner, oldest);
            return true;
        }

        private static List<LifeEventManager.LifeEvent> Ours(LifeEventManager book)
        {
            List<LifeEventManager.LifeEvent> list = new List<LifeEventManager.LifeEvent>(), custom;
            if (book.mLifeEvents.TryGetValue(0, out custom)) foreach (LifeEventManager.LifeEvent e in custom) if (e.IsVisible && IsOurs(e)) list.Add(e);
            return list;
        }

        private static void Forget(LifeEventManager book, SimDescription owner, LifeEventManager.LifeEvent e)
        {
            e.Forget(owner); // efface aussi la photo
            book.mLifeEvents[0].Remove(e);
        }

        // Desinstallation : retirer nos pages, jamais celles du jeu ou du joueur.
        public static void Erase(SimDescription owner)
        {
            LifeEventManager book = BookOf(owner);
            if (book == null) return;
            foreach (LifeEventManager.LifeEvent e in Ours(book)) Forget(book, owner, e);
        }
    }
}
