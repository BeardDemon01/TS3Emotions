using System;
using System.Collections.Generic;
using EmotionsTS3;

public static class GroupTests
{
    static int sBad, sAll;
    static void Check(bool ok, string what) { sAll++; if (!ok) { sBad++; Console.WriteLine("ECHEC : " + what); } }
    static SeatSpot S(float x, float z, int room, int table, int sitter) { SeatSpot s = new SeatSpot(); s.X = x; s.Z = z; s.Room = room; s.Table = table; s.Sitter = sitter; return s; }
    static GroupSpot M(float x, float z, int room) { GroupSpot m = new GroupSpot(); m.X = x; m.Z = z; m.Room = room; return m; }
    static int Seated(int[] r) { int n = 0; foreach (int i in r) if (i >= 0) n++; return n; }
    static bool Distinct(int[] r) { List<int> seen = new List<int>(); foreach (int i in r) { if (i < 0) continue; if (seen.Contains(i)) return false; seen.Add(i); } return true; }

    public static int Main()
    {
        Check(GroupRules.Answer(true, false, false, false, false, false) == GroupAnswer.Comes, "un Sim libre vient");
        Check(GroupRules.Answer(false, true, true, true, true, true) == GroupAnswer.Away, "un absent reste absent");
        Check(GroupRules.Answer(true, true, false, true, false, false) == GroupAnswer.Asleep, "on ne reveille personne");
        Check(GroupRules.Answer(true, false, true, true, false, false) == GroupAnswer.Busy, "plus urgent");
        Check(GroupRules.Answer(true, false, false, false, true, false) == GroupAnswer.Refuses, "un ennemi refuse");
        Check(GroupRules.Answer(true, false, false, false, false, true) == GroupAnswer.Refuses, "un Sim furieux refuse");
        Check(GroupRules.Answer(true, false, false, true, true, true) == GroupAnswer.Comes, "les Sims du joueur obeissent");

        List<GroupSpot> three = new List<GroupSpot>(new GroupSpot[] { M(0, 0, 1), M(1, 0, 1), M(0, 1, 1) });
        int[] r = GroupRules.Seat(new List<SeatSpot>(), three, M(0, 0, 1), false);
        Check(r.Length == 3 && Seated(r) == 0, "aucun siege");

        // Une chaise tout pres, seule, ou un salon de trois places un peu plus loin.
        List<SeatSpot> room = new List<SeatSpot>(new SeatSpot[] { S(1, 1, 1, -1, -1), S(8, 0, 1, -1, -1), S(9, 0, 1, -1, -1), S(8, 1, 1, -1, -1) });
        r = GroupRules.Seat(room, three, M(0, 0, 1), false);
        Check(Seated(r) == 3 && Distinct(r) && Array.IndexOf(r, 0) < 0, "rester ensemble plutot qu'au plus pres");

        // Les murs separent : deux places ici, deux places derriere le mur.
        List<SeatSpot> walls = new List<SeatSpot>(new SeatSpot[] { S(2, 0, 1, -1, -1), S(3, 0, 1, -1, -1), S(2, 1, 2, -1, -1), S(3, 1, 2, -1, -1) });
        r = GroupRules.Seat(walls, three, M(0, 0, 1), false);
        Check(Seated(r) == 2 && r[0] >= 0 && r[0] < 2, "jamais deux pieces, et celui qui propose est assis");
        foreach (int i in r) Check(i < 2, "la piece du groupe d'abord");

        // Un etage plus haut, juste au-dessus : trop loin en hauteur ou autre piece.
        SeatSpot up = S(2, 0, 3, -1, -1); up.Y = 3f;
        r = GroupRules.Seat(new List<SeatSpot>(new SeatSpot[] { S(3, 0, 1, -1, -1), up }), new List<GroupSpot>(new GroupSpot[] { M(0, 0, 1) }), M(0, 0, 1), false);
        Check(r[0] == 0, "le meme etage");

        // Deja assis au bon endroit : ne pas bouger.
        List<SeatSpot> sofa = new List<SeatSpot>(new SeatSpot[] { S(4, 0, 1, -1, -1), S(5, 0, 1, -1, 2), S(6, 0, 1, -1, 0) });
        r = GroupRules.Seat(sofa, three, M(5, 0, 1), false);
        Check(r[2] == 1 && r[0] == 2 && r[1] == 0, "chacun garde sa place");
        // Un seul siege, pris par un autre membre : il revient a celui qui propose.
        r = GroupRules.Seat(new List<SeatSpot>(new SeatSpot[] { S(4, 0, 1, -1, 1) }), three, M(0, 0, 1), false);
        Check(r[0] == 0 && r[1] == -1, "le seul siege");

        // Manger : la table avant le canape plus proche ; s'asseoir : l'inverse.
        List<SeatSpot> both = new List<SeatSpot>();
        for (int i = 0; i < 3; i++) both.Add(S(1 + i * 0.7f, 0, 1, -1, -1));
        for (int i = 0; i < 3; i++) both.Add(S(7 + i, 0, 1, 4, -1));
        r = GroupRules.Seat(both, three, M(0, 0, 1), true);
        foreach (int i in r) Check(i >= 3, "manger a table");
        r = GroupRules.Seat(both, three, M(0, 0, 1), false);
        foreach (int i in r) Check(i < 3, "s'asseoir au plus pres");
        // Deux tables : tout le monde a la meme si elle suffit.
        List<SeatSpot> tables = new List<SeatSpot>();
        for (int i = 0; i < 2; i++) tables.Add(S(1 + i, 0, 1, 1, -1));
        for (int i = 0; i < 4; i++) tables.Add(S(4 + i, 0, 1, 2, -1));
        r = GroupRules.Seat(tables, three, M(0, 0, 1), true);
        foreach (int i in r) Check(i >= 2, "la meme table");

        // Parts : le plus proche d'abord, puis l'autre plat, puis rien.
        bool[] any = new bool[] { true, true }, second = new bool[] { false, true }, none = new bool[] { false, false };
        r = GroupRules.Serve(new int[] { 1, 2 }, new bool[][] { any, any, second, any });
        Check(r[0] == 0 && r[1] == 1 && r[2] == 1 && r[3] == -1, "partage des parts");
        r = GroupRules.Serve(new int[] { 5, 5 }, new bool[][] { none, any });
        Check(r[0] == -1 && r[1] == 0, "qui ne mange pas ne prend rien");
        Check(GroupRules.Serve(new int[0], new bool[][] { new bool[0] })[0] == -1, "aucun plat");

        // Une salle de 2000 sieges, huit Sims : toujours huit places distinctes, et vite.
        List<SeatSpot> hall = new List<SeatSpot>();
        for (int i = 0; i < 2000; i++) hall.Add(S(i % 50, i / 50, 1, -1, -1));
        List<GroupSpot> eight = new List<GroupSpot>();
        for (int i = 0; i < 8; i++) eight.Add(M(20 + i, 20, 1));
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
        r = GroupRules.Seat(hall, eight, M(24, 20, 1), false);
        Check(Seated(r) == 8 && Distinct(r), "grande salle");
        Check(w.ElapsedMilliseconds < 500, "grande salle en " + w.ElapsedMilliseconds + " ms");

        Console.WriteLine(sBad == 0 ? "Groupes : " + sAll + " verifications reussies" : sBad + " echec(s) sur " + sAll);
        return sBad == 0 ? 0 : 1;
    }
}
