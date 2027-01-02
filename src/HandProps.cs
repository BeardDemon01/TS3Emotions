using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.EmotionsTS3
{
    // Un objet que le Sim tient pendant une activite en solo. Ses fichiers (animations/objets.package) nomment cette classe.
    public class HandProp : GameObject { }
}

namespace EmotionsTS3
{
    // Les objets tenus en main pendant une activite en solo : ils suivent la main, puis disparaissent avec l'animation.
    // Les instants viennent de l'animation elle-meme : son evenement numero First + k est le k-ieme changement.
    public sealed class HandProps
    {
        public const uint First = 900;
        private const uint kObjd = 0x319E4F1D;

        public sealed class Item
        {
            public readonly string Name;
            public readonly bool Right;
            public readonly int From, To; // montre apres From changements, retire au changement To ; -1 : jamais
            public Item(string name, bool right, int from, int to) { Name = name; Right = right; From = from; To = to; }
            public bool Shown(int step) { return step >= From && (To < 0 || step < To); }
        }

        private static readonly Dictionary<int, Item[]> sItems = new Dictionary<int, Item[]>();
        private static readonly Item[] sNone = new Item[0];

        static HandProps()
        {
            sItems[1] = new Item[] { new Item("Pillow", true, 0, -1) };
            sItems[2] = new Item[] { new Item("Letter", false, 0, 2), new Item("Pen", true, 0, 1), new Item("LetterLeft", false, 2, 3), new Item("LetterRight", true, 2, 3), new Item("Ball", true, 3, 4) };
            sItems[3] = new Item[] { new Item("Tub", false, 0, -1), new Item("Spoon", true, 0, -1) };
            sItems[7] = new Item[] { new Item("NotebookShut", false, 0, 2), new Item("NotebookLift", false, 2, 3), new Item("NotebookHalf", false, 3, 4), new Item("NotebookFall", false, 4, 5), new Item("Notebook", false, 5, -1), new Item("Pen", true, 1, -1) };
            sItems[13] = new Item[] { new Item("Brush", true, 0, -1) };
            sItems[14] = new Item[] { new Item("NotebookShut", false, 0, 1), new Item("NotebookLift", false, 1, 2), new Item("NotebookHalf", false, 2, 3), new Item("NotebookFall", false, 3, 4), new Item("Notebook", false, 4, -1), new Item("Pen", true, 0, 5) };
            sItems[19] = new Item[] { new Item("NotebookShut", false, 0, 1), new Item("NotebookLift", false, 1, 2), new Item("NotebookHalf", false, 2, 3), new Item("NotebookFall", false, 3, 4), new Item("Notebook", false, 4, -1), new Item("Pen", true, 0, 5) };
            sItems[22] = new Item[] { new Item("Sandwich", false, 1, -1) };
            sItems[23] = new Item[] { new Item("Glass", true, 0, -1) };
            sItems[25] = new Item[] { new Item("Bubble", false, 0, -1) };
            sItems[30] = new Item[] { new Item("NotebookShut", false, 0, 1), new Item("NotebookLift", false, 1, 2), new Item("NotebookHalf", false, 2, 3), new Item("NotebookFall", false, 3, 4), new Item("Notebook", false, 4, -1), new Item("Pen", true, 0, 5) };
            sItems[33] = new Item[] { new Item("Lens", true, 1, 2) };
            sItems[34] = new Item[] { new Item("Photo", false, 0, 1), new Item("PhotoLeft", false, 1, 2), new Item("PhotoRight", true, 1, 2) };
            sItems[35] = new Item[] { new Item("Chocolate", false, 0, 1), new Item("ChocolateBitten", false, 1, 2), new Item("ChocolateEnd", false, 2, -1) };
            sItems[37] = new Item[] { new Item("Letter", false, 0, 1) };
            sItems[40] = new Item[] { new Item("Spoon", true, 0, 1), new Item("Sandwich", false, 2, -1) };
            sItems[42] = new Item[] { new Item("Tub", false, 1, -1) };
            // La lettre retrouvee (Letters.cs) : les deux morceaux, un dans chaque main.
            sItems[Letters.Reading] = new Item[] { new Item("LetterLeft", false, 0, -1), new Item("LetterRight", true, 0, -1) };
        }

        // Chanter (13) et fredonner (39) : la voix est lancee par le mod entre ces deux changements. Une animation ne saurait pas l'arreter.
        // Avec Destination Aventure, une vraie chanson du jeu (SingingInfo.PerformSing), differente pour fredonner (39).
        // Sinon, la serenade a la guitare du jeu de base ; un enfant n'a pas cette voix, et garde le chant sous la douche.
        public static string Song(int id, bool child, bool travels)
        {
            if (travels) return "vo_sing_frnder_" + (id == 39 ? "f" : "e") + "_frndly" + (child ? "C" : "A");
            return child ? "vo_shower_singC" : "vo_guitar_serenadeA";
        }
        public static bool Sings(int id, int step) { return (id == 13 || id == 39) && step == 1; }

        public static Item[] Of(int id) { Item[] all; return sItems.TryGetValue(id, out all) ? all : sNone; }

        public static int Steps(int id)
        {
            int last = Sings(id, 1) ? 2 : 0;
            foreach (Item i in Of(id)) last = Math.Max(last, Math.Max(i.From, i.To));
            return last;
        }

        // Un enfant tient les memes objets, faits a la taille de sa main.
        public static string Sized(string name, bool child) { return child ? "Child" + name : name; }

        private readonly List<Item> mItems = new List<Item>();
        private readonly List<GameObject> mObjects = new List<GameObject>();
        private int mStep, mId;
        private Sim mSim;
        private ObjectSound mSong;

        public int Count { get { return mObjects.Count; } }

        // null : le jeu ne connait pas l'objet, ou rend un objet de remplacement.
        internal static GameObject Make(string name)
        {
            ResourceKey key = new ResourceKey(ResourceUtils.HashString64("EmotionsTS3_Prop" + name), kObjd, 0);
            if (!World.ResourceExists(key)) return null;
            IGameObject made = GlobalFunctions.CreateObjectOutOfWorld(key);
            if (made is Sims3.Gameplay.Objects.EmotionsTS3.HandProp) return (GameObject)made;
            if (made != null) made.Destroy();
            return null;
        }

        // Sur l'os de la main, repere dans lequel les objets sont dessines. L'emplacement de la main du jeu
        // (Sim.ParentToRightHand) est decale de l'os, et n'accepte qu'un objet a la fois : il ne sert que de secours.
        private static bool Hold(Sim sim, GameObject o, bool right)
        {
            Vector3 trans = Vector3.Zero, axis = Vector3.UnitY;
            uint bone = ResourceUtils.HashString32(right ? "b__R_Hand__" : "b__L_Hand__");
            if (!Slots.IsSuccess(Slots.AttachToBone(o.ObjectId, sim.ObjectId, bone, false, ref trans, ref axis, 0f))
                && !Slots.IsSuccess(Slots.AttachToSlot(o.ObjectId, sim.ObjectId, (uint)(right ? Sim.ContainmentSlots.RightHand : Sim.ContainmentSlots.LeftHand), false)))
                return false;
            o.EnsureConsistencyWithParent(sim);
            return true;
        }

        // Un objet absent ou refuse par le jeu n'empeche jamais l'animation.
        public void Take(Sim sim, int id)
        {
            mSim = sim;
            mId = id;
            foreach (Item i in Of(id))
            {
                GameObject o = null;
                try
                {
                    o = Make(Sized(i.Name, sim.SimDescription.Child));
                    if (o == null) continue;
                    if (!Hold(sim, o, i.Right)) { o.Destroy(); continue; }
                    o.SetHiddenFlags(i.Shown(0) ? HiddenFlags.Nothing : HiddenFlags.Model);
                    o.AddToWorld();
                    mItems.Add(i);
                    mObjects.Add(o);
                }
                catch (ResetException) { Remove(o); throw; }
                catch (Exception ex) { Remove(o); Main.Error(ex); }
            }
        }

        // Ne revient jamais en arriere, meme si un evenement arrive deux fois ou dans le desordre.
        public void Reach(int step)
        {
            if (step <= mStep) return;
            mStep = step;
            if (Sings(mId, step)) Sing(); else Hush();
            for (int k = 0; k < mObjects.Count; k++)
                if (!mObjects[k].HasBeenDestroyed) mObjects[k].SetHiddenFlags(mItems[k].Shown(step) ? HiddenFlags.Nothing : HiddenFlags.Model);
        }

        private void Sing()
        {
            if (mSong != null || mSim == null) return;
            string name = Song(mId, mSim.SimDescription.Child, GameUtils.IsInstalled(ProductVersion.EP1));
            mSong = new ObjectSound(mSim.ObjectId, name);
            // Une chanson ne se joue qu'une fois, elle dure plus que le geste ; le chant sous la douche est fait pour boucler.
            mSong.Start(name.StartsWith("vo_shower"));
        }

        private void Hush()
        {
            if (mSong == null) return;
            ObjectSound song = mSong;
            mSong = null;
            song.Stop();
            song.Dispose();
        }

        private static void Remove(GameObject o)
        {
            if (o == null || o.HasBeenDestroyed) return;
            try { o.UnParent(); }
            finally { o.Destroy(); }
        }

        public void Drop()
        {
            try { Hush(); }
            catch (ResetException) { throw; }
            catch (Exception ex) { Main.Error(ex); }
            foreach (GameObject o in mObjects)
                try { Remove(o); }
                catch (ResetException) { throw; }
                catch (Exception ex) { Main.Error(ex); }
            mObjects.Clear();
            mItems.Clear();
        }

        // Ceux d'une partie sauvegardee pendant l'activite.
        public static void Clean()
        {
            try
            {
                foreach (Sims3.Gameplay.Objects.EmotionsTS3.HandProp o in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.EmotionsTS3.HandProp>()) Remove(o);
            }
            catch (Exception ex) { Main.Error(ex); }
        }

        public static void Play(Sim sim, string clip, int id)
        {
            HandProps props = new HandProps();
            Clips.Last = clip;
            try
            {
                Idles.Leave(sim);
                sim.LoopIdle();
                props.Take(sim, id);
                if (props.Count == 0 && !Sings(id, 1)) { Clips.Play(sim, clip); return; }
                // Comme Sim.PlaySoloAnimation, mais en ecoutant les evenements de l'animation.
                StateMachineClient machine = StateMachineClient.Acquire(sim, "solo_generic");
                machine.SetParameter("AnimationName", clip, ProductVersion.BaseGame);
                machine.SetActor("x", sim);
                for (int k = 0; k < Steps(id); k++)
                {
                    int step = k + 1;
                    machine.AddOneShotScriptEventHandler(First + (uint)k, delegate(StateMachineClient sender, IEvent e)
                    {
                        try { props.Reach(step); }
                        catch (Exception ex) { Main.Error(ex); }
                    });
                }
                machine.EnterState("x", "Enter");
                machine.RequestState("x", "Play Animation");
                machine.RequestState("x", "Exit");
            }
            finally { props.Drop(); }
        }
    }
}
