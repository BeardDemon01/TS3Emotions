using System;
using System.Collections.Generic;
using Sims3.Gameplay.EventSystem;

namespace EmotionsTS3
{
    // Le jeu envoie les evenements sociaux depuis la tache du Sim, au milieu de l'interaction. Le mod se contente de les
    // noter ici et les traite a la minute de jeu suivante (Main.OnTick) : il n'execute rien d'autre pendant l'interaction.
    public static class Later
    {
        public delegate void Job();

        private struct Item
        {
            public ProcessEventDelegate Handler;
            public Event Event;
            public Job Job;
        }

        private static List<Item> sItems = new List<Item>();

        public static int Count { get { return sItems.Count; } }

        public static void Listen(EventTypeId id, ProcessEventDelegate handler)
        {
            EventTracker.AddListener(id, Wrap(handler));
        }

        public static ProcessEventDelegate Wrap(ProcessEventDelegate handler)
        {
            return delegate(Event e)
            {
                if (e == null || Store.sDisabled) return ListenerAction.Keep;
                Item item = new Item();
                item.Handler = handler;
                item.Event = e;
                sItems.Add(item);
                return ListenerAction.Keep;
            };
        }

        public static void Do(Job job)
        {
            Item item = new Item();
            item.Job = job;
            sItems.Add(item);
        }

        // Un evenement recu pendant le traitement attend le tour suivant.
        public static void Run()
        {
            if (sItems.Count == 0) return;
            List<Item> items = sItems;
            sItems = new List<Item>();
            foreach (Item item in items)
            {
                try
                {
                    if (item.Job == null) item.Handler(item.Event); // chaque reaction a deja son propre garde-fou
                    else item.Job();
                }
                catch (Exception ex) { Main.Error(ex); } // un evenement malade ne doit pas arreter les autres
            }
        }

        public static void Reset() { sItems.Clear(); }
    }
}
