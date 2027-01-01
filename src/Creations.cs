using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Une oeuvre faite sous le coup d'une emotion forte la garde, et la transmet a ceux qui la voient.
    public static class Auras
    {
        private const int kMax = 200;

        private struct Placed { public ulong Lot; public int Room; public AuraEntry Entry; }
        private static readonly List<Placed> sPlaced = new List<Placed>();

        private static GameObject Find(AuraEntry a)
        {
            IScriptProxy proxy = Simulator.GetProxy(a.Id);
            GameObject o = proxy == null ? null : proxy.Target as GameObject;
            if (o == null || o.HasBeenDestroyed) return null;
            // L'identifiant peut avoir ete repris par un tout autre objet.
            ImageObject image = o as ImageObject;
            if (a.Type == null) return image; // note avant la 0.6.3 : seuls les tableaux sont reconnaissables
            if (o.GetType().Name != a.Type) return null;
            return image != null && image.PainterSimId != 0 && image.PainterSimId != a.AuthorId ? null : o;
        }

        public static void OnFinished(Sim sim, GameObject work)
        {
            if (!EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            Wishes.Done(sim, state, WishKind.Create);
            if (!Main.kAuras || work == null || state.Level < 2) return;
            Emotion e = (Emotion)state.Emotion;
            state.StrongWorks++;
            Feelings.Add(state, Emotion.Proud, 2.5f, 6f, EmotionText.Get("WorkOfArtLabel"));

            ImageObject image = work as ImageObject;
            if (image != null)
            {
                if (!image.mIsNamed) image.SetPaintingName(EmotionText.Get("Art", EmotionText.Art(e), sim.FirstName));
                image.mOriginalValue = Math.Max(1, (int)(image.mOriginalValue * (1f + EmotionResolver.ArtBonus(e) * state.Level)));
            }
            AuraEntry a = new AuraEntry();
            a.Id = work.ObjectId;
            a.Emotion = (int)e;
            a.Level = state.Level;
            a.Author = sim.FirstName;
            a.AuthorId = sim.SimDescription.SimDescriptionId;
            a.Type = work.GetType().Name;
            Store.Auras.Add(a);
            if (Store.Auras.Count > kMax) Store.Auras.RemoveAt(0);
            Timeline.Add(sim, "LifeWork", EmotionText.Art(e));
            if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("ArtDone", sim.FirstName, EmotionText.Art(e)), EmotionStyle.Icon(e, state.Level));
        }

        // Une fois par calcul general : ou sont les oeuvres en ce moment ?
        public static void Locate()
        {
            sPlaced.Clear();
            if (!Main.kAuras || Store.Auras.Count == 0 || GameUtils.IsOnVacation()) return; // en voyage, les identifiants designent autre chose
            foreach (AuraEntry a in Store.Auras)
            {
                GameObject o = Find(a);
                if (o == null || o.InInventory || o.LotCurrent == null || o.LotCurrent.IsWorldLot) continue;
                Placed p = new Placed();
                p.Lot = o.LotCurrent.LotId; p.Room = o.RoomId; p.Entry = a;
                sPlaced.Add(p);
            }
        }

        public static void Forget()
        {
            if (GameUtils.IsOnVacation()) return;
            for (int i = Store.Auras.Count - 1; i >= 0; i--) if (Find(Store.Auras[i]) == null) Store.Auras.RemoveAt(i);
        }

        public static void AddContributions(Sim sim, List<Contribution> list)
        {
            if (sPlaced.Count == 0 || sim.LotCurrent == null) return;
            AuraEntry best = null;
            foreach (Placed p in sPlaced)
            {
                if (p.Lot == sim.LotCurrent.LotId && p.Room == sim.RoomId && (best == null || p.Entry.Level > best.Level)) best = p.Entry;
            }
            if (best != null) list.Add(new Contribution(EmotionText.Get("AuraLabel", best.Author), EmotionResolver.Aura((Emotion)best.Emotion), 0.7f + 0.4f * best.Level, true));
        }
    }

    // Tableaux qui rappellent quelqu'un : son portrait, ou une toile de sa main.
    public static class Keepsakes
    {
        // Tableaux de chaque terrain, cherches une seule fois par tour.
        private static readonly Dictionary<ulong, ImageObject[]> sImages = new Dictionary<ulong, ImageObject[]>();

        public static void Reset() { sImages.Clear(); }

        private static ImageObject[] On(Sims3.Gameplay.Core.Lot lot)
        {
            ImageObject[] found;
            if (!sImages.TryGetValue(lot.LotId, out found))
            {
                found = lot.GetObjects<ImageObject>();
                sImages[lot.LotId] = found;
            }
            return found;
        }

        // Force de chaque souvenir a cet instant : Current(now) ne lit que le souvenir, autant le calculer une fois.
        private static float[] Strengths(SimState state, float now)
        {
            float[] strengths = new float[state.Memories.Count];
            for (int i = 0; i < strengths.Length; i++) strengths[i] = state.Memories[i].Current(now);
            return strengths;
        }

        // Indexe du meilleur souvenir attache a ce tableau : -1 si aucun.
        private static int Match(SimState state, ulong self, ImageObject image, float[] strengths)
        {
            ulong subject = image.mPortraitSubject == null ? 0 : image.mPortraitSubject.SimDescriptionId;
            ulong painter = image.PainterSimId;
            int best = -1;
            for (int i = 0; i < strengths.Length; i++)
            {
                MemoryEntry m = state.Memories[i];
                if (m.OtherId == 0 || m.OtherId == self || (m.OtherId != subject && m.OtherId != painter)) continue;
                if (best < 0 || strengths[i] > strengths[best]) best = i;
            }
            return best;
        }

        public static void AddContributions(Sim sim, SimState state, float now, List<Contribution> list)
        {
            if (!Main.kKeepsakes || state.Memories.Count == 0 || sim.LotCurrent == null || sim.LotCurrent.IsWorldLot) return;
            float[] strengths = Strengths(state, now);
            int best = -1;
            foreach (ImageObject image in On(sim.LotCurrent))
            {
                if (image == null || image.HasBeenDestroyed || image.RoomId != sim.RoomId) continue;
                int i = Match(state, sim.SimDescription.SimDescriptionId, image, strengths);
                if (i >= 0 && (best < 0 || strengths[i] > strengths[best])) best = i;
            }
            if (best < 0) return;
            MemoryEntry kept = state.Memories[best];
            if (!Memories.Fits(sim, kept)) return;
            list.Add(new Contribution(EmotionText.Get("KeepsakeLabel", kept.OtherName), (Emotion)kept.Emotion, Math.Min(1.8f, strengths[best] * 0.25f), false));
        }

        // S'en debarrasser : une liberation, ou un regret.
        public static void OnGone(Sim sim, ImageObject image)
        {
            if (!Main.kKeepsakes || image == null || !EmotionEngine.CanFeel(sim)) return;
            SimState state = Store.Get(sim.SimDescription.SimDescriptionId);
            float now = EmotionEngine.Now();
            int found = Match(state, sim.SimDescription.SimDescriptionId, image, Strengths(state, now));
            if (found < 0) return;
            MemoryEntry m = state.Memories[found];
            if (Memories.IsBad(m))
            {
                m.Strength *= 0.6f;
                Drama.AddPressure(state, -20f);
                Feelings.Add(state, Emotion.Confident, 3f, 8f, EmotionText.Get("ReleaseLabel", m.OtherName));
                if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Release", sim.FirstName, m.OtherName), EmotionStyle.Icon(Emotion.Confident, 2));
            }
            else
            {
                Feelings.Add(state, Emotion.Sad, 3f, 12f, EmotionText.Get("RegretLabel", m.OtherName));
                if (sim.IsSelectable) Main.Notify(sim, EmotionText.Get("Regret", sim.FirstName, m.OtherName), EmotionStyle.Icon(Emotion.Sad, 2));
            }
        }
    }
}
