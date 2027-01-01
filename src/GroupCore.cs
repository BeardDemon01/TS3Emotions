using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    // Regles des groupes de conversation, sans rien du jeu : essayees par tests/GroupTests.cs.
    public enum GroupAnswer { Comes, Away, Asleep, Busy, Refuses }

    public sealed class SeatSpot
    {
        public float X, Y, Z;
        public int Room;
        public int Table = -1;  // numero de la table devant le siege, -1 sans table
        public int Sitter = -1; // rang du membre deja assis la, -1 si le siege est libre
    }

    public sealed class GroupSpot
    {
        public float X, Y, Z;
        public int Room;
    }

    public static class GroupRules
    {
        public const int MaxMembers = 8;     // comme une sortie en groupe du jeu
        public const float SearchRadius = 15f;
        public const float Spread = 5f;      // bien en dessous des 8 m ou le jeu coupe une conversation de groupe
        public const int MaxSeats = 60;      // les plus proches : une salle de concert ne coute pas plus cher

        // Les Sims du joueur obeissent, sauf s'ils dorment ou ont plus urgent. Les autres peuvent refuser.
        public static GroupAnswer Answer(bool here, bool asleep, bool busy, bool own, bool enemies, bool furious)
        {
            if (!here) return GroupAnswer.Away;
            if (asleep) return GroupAnswer.Asleep;
            if (busy) return GroupAnswer.Busy;
            return !own && (enemies || furious) ? GroupAnswer.Refuses : GroupAnswer.Comes;
        }

        private static float Far(float x, float y, float z, float x2, float y2, float z2)
        {
            x -= x2; y -= y2; z -= z2;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }

        private static float Far(SeatSpot a, SeatSpot b) { return Far(a.X, a.Y, a.Z, b.X, b.Y, b.Z); }
        private static float Far(SeatSpot a, GroupSpot b) { return Far(a.X, a.Y, a.Z, b.X, b.Y, b.Z); }

        // Le siege de chacun, ou -1. Le premier membre est celui qui a propose : il ne reste jamais debout s'il y a un siege.
        // centre : autour de quoi s'installer, le groupe ou le plat.
        public static int[] Seat(IList<SeatSpot> seats, IList<GroupSpot> members, GroupSpot centre, bool eating)
        {
            int[] chosen = new int[members.Count];
            for (int i = 0; i < chosen.Length; i++) chosen[i] = -1;
            List<int> near = new List<int>();
            for (int i = 0; i < seats.Count; i++) near.Add(i);
            Sort(near, delegate(int i) { return Far(seats[i], centre); });
            if (near.Count > MaxSeats) near.RemoveRange(MaxSeats, near.Count - MaxSeats);

            List<int> best = null;
            float bestCost = float.MaxValue;
            foreach (int a in near)
            {
                SeatSpot anchor = seats[a];
                List<int> around = new List<int>();
                foreach (int i in near) if (seats[i].Room == anchor.Room && Far(seats[i], anchor) <= Spread) around.Add(i);
                Sort(around, delegate(int i) { return Cost(seats[i], anchor, eating); });
                if (around.Count > members.Count) around.RemoveRange(members.Count, around.Count - members.Count);
                float cost = 20f * (members.Count - around.Count) + 0.5f * Far(anchor, centre) + (anchor.Room == centre.Room ? 0f : 6f);
                foreach (int i in around) cost += Cost(seats[i], anchor, eating) / around.Count;
                if (cost < bestCost) { bestCost = cost; best = around; }
            }
            if (best == null) return chosen;

            // Qui est deja assis au bon endroit ne bouge pas. S'il manque des sieges, celui qui a propose en garde un.
            for (int i = best.Count - 1; i >= 0; i--)
            {
                int who = seats[best[i]].Sitter;
                if (who < 0 || who >= chosen.Length || chosen[who] >= 0) continue;
                if (who != 0 && best.Count == 1 && chosen[0] < 0) continue;
                chosen[who] = best[i];
                best.RemoveAt(i);
            }
            for (int m = 0; m < chosen.Length && best.Count > 0; m++)
            {
                if (chosen[m] >= 0) continue;
                int pick = 0;
                for (int i = 1; i < best.Count; i++) if (Far(seats[best[i]], members[m]) < Far(seats[best[pick]], members[m])) pick = i;
                chosen[m] = best[pick];
                best.RemoveAt(pick);
            }
            return chosen;
        }

        // Pour manger, une place a la meme table vaut mieux qu'un canape plus proche.
        private static float Cost(SeatSpot s, SeatSpot anchor, bool eating)
        {
            float cost = Far(s, anchor);
            if (eating) return cost + (s.Table < 0 ? 8f : s.Table != anchor.Table ? 6f : 0f);
            return s.Sitter >= 0 ? cost - 1.5f : cost;
        }

        // Tri stable : List.Sort peut changer l'ordre de deux sieges egaux d'une fois a l'autre.
        private delegate float Score(int i);
        private static void Sort(List<int> list, Score score)
        {
            float[] keys = new float[list.Count];
            for (int i = 0; i < keys.Length; i++) keys[i] = score(list[i]);
            for (int i = 1; i < keys.Length; i++)
            {
                float key = keys[i];
                int value = list[i], j = i - 1;
                for (; j >= 0 && keys[j] > key; j--) { keys[j + 1] = keys[j]; list[j + 1] = list[j]; }
                keys[j + 1] = key;
                list[j + 1] = value;
            }
        }

        // Le plat de chacun, ou -1. servings : parts restantes, le plat le plus proche d'abord.
        // eats[membre][plat] : ce Sim peut manger de ce plat.
        public static int[] Serve(int[] servings, bool[][] eats)
        {
            int[] left = (int[])servings.Clone();
            int[] plate = new int[eats.Length];
            for (int m = 0; m < plate.Length; m++)
            {
                plate[m] = -1;
                for (int f = 0; f < left.Length && plate[m] < 0; f++)
                {
                    if (left[f] <= 0 || !eats[m][f]) continue;
                    left[f]--;
                    plate[m] = f;
                }
            }
            return plate;
        }
    }
}
