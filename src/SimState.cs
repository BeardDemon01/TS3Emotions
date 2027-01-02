using System;
using System.Collections.Generic;
using Sims3.SimIFace;

namespace EmotionsTS3
{
    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum MemoryKind { Dispute = 0, Betrayal, FirstKiss, Marriage, Death, Birth, FamilyGrudge, FirstNight,
        Fight = 13, // 8 a 12 : pris par MemoryBook
        // Etapes de la vie, puis ce qui arrive a la famille : OtherId est alors le parent concerne.
        GrewUp = 14, Graduated, Promoted, Fired, FamilyMarriage, FamilyBirth, FamilyGraduate, FamilyFired }

    [Persistable]
    public class MemoryEntry
    {
        public int Kind;
        public ulong OtherId;
        public string OtherName;
        public int Emotion;
        public float Strength;
        public float Hour;
        public ulong LotId;             // 0 = chez soi ou dans la rue : pas de lieu marquant
        public int LastAnniversary;
        public float LastApology = -1000f;
        public float LastTalk;          // derniere conversation a ce sujet, 0 = jamais
        public int Talks;
        public float LastTold;          // raconte a un autre Sim
        public int Told;
        public bool Booked;             // deja inscrit dans le livre du jeu
        // Souvenir decrit par un autre mod (CustomMemories) ; null sinon. Titre et nature restent si ce mod est retire.
        public string Key, Title;
        public int Nature;              // MemoryNature

        public MemoryEntry() { }

        public void Shift(float gap)
        {
            Hour += gap;
            LastApology += gap;
            LastTalk = SimState.Moved(LastTalk, gap);
            LastTold = SimState.Moved(LastTold, gap);
        }

        public float Current(float now) { return EmotionResolver.MemoryStrength(Strength, (now - Hour) / 24f); }
    }

    // Ne pas changer l'ordre : valeurs ecrites dans les sauvegardes.
    public enum RumorKind { Dispute = 0, Betrayal, Burst, Fight }

    [Persistable]
    public class RumorEntry
    {
        public int Kind;
        public ulong CulpritId;
        public string CulpritName;
        public ulong VictimId;
        public string VictimName;
        public float Strength;
        public float Hour;      // heure des faits : identifie l'histoire
        public int Hops;        // 0 = temoin direct
        public bool Applied;    // la relation a deja ete touchee

        public RumorEntry() { }
        public RumorEntry Copy() { RumorEntry r = (RumorEntry)MemberwiseClone(); r.Applied = false; return r; }
    }

    // Un sentiment passager : reve, nuit, envie comblee, journee de travail, regret...
    [Persistable]
    public class Feeling
    {
        public string Label;
        public int Emotion;
        public float Weight;
        public float Until;
        public Feeling() { }
    }

    // Le lien entre un parent et son enfant, vu par l'un des deux. Jauges de 0 a 100.
    [Persistable]
    public class FamilyBond
    {
        public ulong OtherId;
        public string OtherName;
        public bool AsChild;            // vu par l'enfant
        public float Trust = 50f, Resent, Guilt, Worry;
        public float Tender, Strict, Listen; // facon d'elever de ce parent, notee par l'enfant
        public float LastCare;          // dernier bon moment ensemble
        public FamilyBond() { }
    }

    // Ce qu'il y a entre deux Sims qui se disputent (Feuds.cs). Ecrit a l'identique chez les deux, sauf LastTry.
    [Persistable]
    public class Feud
    {
        public ulong OtherId;
        public string OtherName;
        public int Stage;               // FeudStage, 0 = seulement des disputes
        public float Clashes, LastWorth, Eased;
        public int Broken;              // treves rompues
        public float Since, LastClash, Touched;
        public float LastTry;           // dernier geste de ce Sim envers l'autre, 0 = jamais
        public Feud() { }

        public void Take(Feud f)
        {
            Stage = f.Stage; Clashes = f.Clashes; LastWorth = f.LastWorth; Eased = f.Eased;
            Broken = f.Broken; Since = f.Since; LastClash = f.LastClash; Touched = f.Touched;
        }

        public void Shift(float gap)
        {
            Since = SimState.Moved(Since, gap);
            LastClash = SimState.Moved(LastClash, gap);
            LastTry = SimState.Moved(LastTry, gap);
            Touched += gap;
        }
    }

    // Le deuil d'un Sim (Grief.cs).
    [Persistable]
    public class GriefEntry
    {
        public ulong OtherId;
        public string OtherName;
        public int Stage;               // GriefStage
        public int Bond;                // GriefRules.Distant, Close ou Partner
        public float Since, Until;      // debut et fin de l'etape en cours
        public float LastHelp = -1000f;
        public bool Consoled;           // le reconfort du jeu a deja compte
        public GriefEntry() { }
    }

    // Une ligne de la frise de vie.
    [Persistable]
    public class LifeEntry
    {
        public string Key;
        public string Arg;
        public float Hour;
        public LifeEntry() { }
    }

    // Une oeuvre qui garde l'emotion de son auteur.
    [Persistable]
    public class AuraEntry
    {
        public ObjectGuid Id;
        public int Emotion;
        public int Level;
        public string Author;
        public string Type;     // classe de l'objet, et auteur : verifient que l'identifiant designe toujours la meme oeuvre
        public ulong AuthorId;
        public AuraEntry() { }
    }

    [Persistable]
    public class SimState
    {
        public int Emotion;
        public int Level;
        public int Secondary;
        public float Score;
        public string Cause = "";
        public float LastUpdate = -1f;
        public float LastNudge = -1000f;
        public float LastChoice = -1000f;
        public float LastRelief = -1000f;
        public float Pressure;          // emotions refoulees, de 0 a 100
        public float BurstUntil;
        public int DampEmotion;         // emotion apaisee par un choix du joueur
        public float DampFactor = 1f;
        public float DampUntil;
        public List<MemoryEntry> Memories = new List<MemoryEntry>();
        public Dictionary<ulong, float> Exposure = new Dictionary<ulong, float>();
        public Dictionary<ulong, float> ExposureHour = new Dictionary<ulong, float>();
        // Bonus de competence deja appliques, pour pouvoir les retirer exactement.
        public Dictionary<ulong, float> Skills = new Dictionary<ulong, float>();

        public bool Asleep;             // emotion suspendue
        public int Peak;                // niveau le plus haut de l'emotion en cours, tant que sa cause est la (Echoes.Relief)
        public int MissingDays;         // jours de suite ou le jeu ne trouve plus ce Sim
        public List<RumorEntry> Rumors = new List<RumorEntry>();

        // Nouveautes de la 0.6. Zero ou null = rien : c'est ce que donne une ancienne sauvegarde.
        public List<Feeling> Feelings = new List<Feeling>();
        public List<LifeEntry> Life = new List<LifeEntry>();
        public float SleepStart;
        public int WorkEmotion, WorkLevel;
        public int Wish;                // WishKind, 0 = aucune
        public float WishUntil, LastWish;
        public int Walk;                // demarche demandee au jeu
        public float ExtremeSince;      // debut d'une emotion poussee a bout
        public bool ExtremeWarned;
        public bool ExtremeRolled;      // la mort a deja ete tiree une fois pour cet episode
        public float Libido;            // 0 a 100, adultes seulement
        public float LastNight;
        public ulong LastNightWith;
        public float LastAffair;        // derniere infidelite
        public float Doubt;             // jalousie, 0 a 100
        public ulong DoubtId, RivalId;
        public string RivalName;
        public float LastDoubtTalk;
        public ulong MoveTarget;        // interaction d'emotion en attente
        public string MoveSocial;
        public int MoveEmotion;
        public int MoveRule;            // MoveRule.Id, 0 = interaction d'origine de MoveEmotion
        public float MoveUntil;
        public List<MemoryEntry> Moments = new List<MemoryEntry>(); // moments du livre dont on peut parler
        public string TalkSocial;       // conversation sur un souvenir en attente
        public ulong TalkTarget;
        public int TalkKind, TalkMode;
        public float TalkHour, TalkUntil;
        public bool OutOfSight;         // moment d'intimite en cours : le Sim est invisible
        public float LastRecall;        // dernier souvenir revenu de lui-meme
        public List<ulong> Triggers = new List<ulong>(); // moodlets presents qui ont deja laisse leur souvenir
        // Attirances. Les gouts sont ecrits avec 1 de plus : 0 = rien.
        public bool TastesSet;          // choisis par le joueur ; sinon tires au sort
        public bool TastesRead;         // choix faits ici, ou deja repris de l'ancien numero du Sim
        public int LikeOne, LikeTwo, TurnOff;
        public int LikeThree, LikeFour, TurnOffTwo; // apres la 0.12.1 ; vides dans les choix plus anciens
        public int Attracted, LoveStyle;
        public int Felt;                // ados : 1 a deja eu un beguin pour un garcon, 2 pour une fille
        public ulong CrushId;
        public string CrushName;
        public float CrushAt;
        public int OldMale, OldFemale;  // preference du jeu avant le choix du joueur
        public List<ulong> KnownTastes = new List<ulong>();      // Sims dont il connait les gouts
        public List<ulong> KnownOrientation = new List<ulong>(); // Sims qui lui en ont parle
        public string TasteSocial;      // conversation en attente
        public ulong TasteTarget;
        public int TasteTalk;
        public float TasteUntil;
        // Compteurs du caractere
        public int Betrayals, Bursts, Holds, WishesDone, StrongWorks, GreatNights, Sessions;
        public float LastEvolution;

        // Liens parent-enfant et crise d'adolescence (Family.cs)
        public List<FamilyBond> Bonds = new List<FamilyBond>();
        public int Crisis;              // CrisisPhase, 0 = aucune
        public float CrisisTension, CrisisStart, CrisisPhaseStart, CrisisRest; // Rest : pas de nouvelle crise avant cette heure
        public List<float> Growth = new List<float>();  // GrowthValue, de -100 a 100
        public bool Growing;            // un enfant dont le caractere se construit
        public List<int> Asked = new List<int>();       // dernieres questions posees au parent
        public float LastQuestion;
        public int Raised;              // ParentStyle recu, connu a l'age adulte
        public string FamilySocial;     // interaction en attente
        public ulong FamilyTarget;
        public int FamilyRule;
        public float FamilyUntil;

        // La lettre jamais envoyee (Letters.cs). L'auteur : a qui (0 = personne), quand (0 = aucune lettre a trouver), pourquoi (MemoryKind + 1).
        public ulong LetterTo;
        public float LetterHour;
        public int LetterCause;
        public bool LetterTorn;
        // Celui qui l'a lue, et ce qu'il a decide (LetterChoice).
        public ulong ReadFrom, ReadTo;
        public int ReadCause, ReadChoice;
        public string ReadSocial;
        public float ReadUntil;
        // Rivalites et treves (Feuds.cs)
        public List<Feud> Feuds = new List<Feud>();
        public string FeudSocial;       // interaction en attente
        public ulong FeudTarget;
        public int FeudRule;
        public float FeudUntil;
        // Deuils en cours (Grief.cs)
        public List<GriefEntry> Griefs = new List<GriefEntry>();
        public float DistressSince;     // un tout-petit va mal depuis cette heure (Little.cs), 0 = non
        public bool GriefKnown;         // faux : sauvegarde d'avant les etapes, un deuil peut deja etre en cours

        public SimState() { }

        // Change toutes les heures notees quand le Sim passe dans un monde dont l'horloge differe.
        // 0 ou moins : jamais arrive, a laisser tel quel.
        public void Shift(float gap)
        {
            Repair();
            foreach (MemoryEntry m in Memories) m.Shift(gap);
            foreach (MemoryEntry m in Moments) m.Shift(gap);
            foreach (RumorEntry r in Rumors) r.Hour += gap;
            foreach (Feeling f in Feelings) f.Until += gap;
            foreach (LifeEntry e in Life) e.Hour += gap;
            foreach (GriefEntry g in Griefs) { g.Since += gap; g.Until += gap; g.LastHelp += gap; }
            foreach (ulong key in new List<ulong>(ExposureHour.Keys)) ExposureHour[key] += gap;
            // Des durees comparees a l'heure actuelle : une valeur negative y est permise.
            LastNudge += gap; LastChoice += gap; LastRelief += gap;
            BurstUntil += gap; DampUntil += gap; WishUntil += gap; LastWish += gap;
            LastDoubtTalk += gap; LastRecall += gap; LastNight += gap;
            MoveUntil += gap; TalkHour += gap; TalkUntil += gap; TasteUntil += gap;
            FamilyUntil += gap; ReadUntil += gap;
            FeudUntil += gap;
            foreach (Feud f in Feuds) f.Shift(gap);
            // Ici, 0 ou moins veut dire "jamais".
            foreach (FamilyBond b in Bonds) b.LastCare = Moved(b.LastCare, gap);
            LastQuestion = Moved(LastQuestion, gap);
            LetterHour = Moved(LetterHour, gap);
            CrisisStart = Moved(CrisisStart, gap);
            CrisisPhaseStart = Moved(CrisisPhaseStart, gap);
            CrisisRest = Moved(CrisisRest, gap);
            LastUpdate = Moved(LastUpdate, gap);
            DistressSince = Moved(DistressSince, gap);
            SleepStart = Moved(SleepStart, gap);
            ExtremeSince = Moved(ExtremeSince, gap);
            LastAffair = Moved(LastAffair, gap);
            LastEvolution = Moved(LastEvolution, gap);
        }

        public static float Moved(float hour, float gap) { return hour <= 0f ? hour : Math.Max(0.01f, hour + gap); }

        // Une sauvegarde d'une version precedente ne contient pas les listes ajoutees depuis.
        public SimState Repair()
        {
            if (Memories == null) Memories = new List<MemoryEntry>();
            if (Exposure == null) Exposure = new Dictionary<ulong, float>();
            if (ExposureHour == null) ExposureHour = new Dictionary<ulong, float>();
            if (Skills == null) Skills = new Dictionary<ulong, float>();
            if (Rumors == null) Rumors = new List<RumorEntry>();
            if (Feelings == null) Feelings = new List<Feeling>();
            if (Triggers == null) Triggers = new List<ulong>();
            if (Moments == null) Moments = new List<MemoryEntry>();
            if (KnownTastes == null) KnownTastes = new List<ulong>();
            if (KnownOrientation == null) KnownOrientation = new List<ulong>();
            if (Bonds == null) Bonds = new List<FamilyBond>();
            if (Feuds == null) Feuds = new List<Feud>();
            if (Growth == null) Growth = new List<float>();
            while (Growth.Count < GrowthRules.Count) Growth.Add(0f);
            if (Asked == null) Asked = new List<int>();
            if (Griefs == null) Griefs = new List<GriefEntry>();
            if (Life == null) Life = new List<LifeEntry>();
            if (Cause == null) Cause = "";
            return this;
        }
    }

    public static class Store
    {
        [PersistableStatic]
        private static Dictionary<ulong, SimState> sStates;

        [PersistableStatic]
        public static bool sDisabled;

        // Choix du joueur : pas de souvenirs du mod dans le livre du jeu.
        [PersistableStatic]
        public static bool sNoBook;

        // Choix du joueur : rythme des changements d'emotion (Pace).
        [PersistableStatic]
        public static int sPace;

        // Choix du joueur : les emotions negatives ne coutent rien (Hardship).
        [PersistableStatic]
        public static bool sNoHardship;

        // Choix du joueur pour les reglages d'autres mods (CustomSettings) : cle en minuscules, valeur.
        [PersistableStatic]
        public static Dictionary<string, string> sSettings;

        [PersistableStatic]
        private static Dictionary<ulong, float> sLotMoods;

        // Heure du dernier entretien quotidien : survit aux sauvegardes, sinon les parties courtes n'en ont jamais.
        [PersistableStatic]
        public static float sLastDaily;

        // Meteo (Climate). Tout a zero : rien n'a encore ete observe.
        [PersistableStatic]
        public static float sClimateHour;   // dernier releve

        [PersistableStatic]
        public static float sWetHours;      // heures de pluie accumulees

        [PersistableStatic]
        public static float sFirstSnow;     // heure des premiers flocons

        [PersistableStatic]
        public static float sLastSnow;

        [PersistableStatic]
        public static bool sSnowSeen;       // la neige est deja tombee cet hiver

        [PersistableStatic]
        private static List<AuraEntry> sAuras;

        public static List<AuraEntry> Auras
        {
            get { if (sAuras == null) sAuras = new List<AuraEntry>(); return sAuras; }
        }

        public static float LotMood(ulong lot)
        {
            float v;
            return sLotMoods != null && sLotMoods.TryGetValue(lot, out v) ? v : 0f;
        }

        public static void SetLotMood(ulong lot, float value)
        {
            if (sLotMoods == null) sLotMoods = new Dictionary<ulong, float>();
            if (Math.Abs(value) < 0.05f) sLotMoods.Remove(lot); else sLotMoods[lot] = value;
        }

        // Une maison oublie peu a peu, en bien comme en mal.
        public static void FadeLotMoods()
        {
            if (sLotMoods == null) return;
            foreach (ulong lot in new List<ulong>(sLotMoods.Keys))
            {
                float v = sLotMoods[lot] * 0.93f;
                SetLotMood(lot, Math.Abs(v) < 0.5f ? 0f : v);
            }
        }

        public static void Put(ulong id, SimState state)
        {
            if (sStates == null) sStates = new Dictionary<ulong, SimState>();
            sStates[id] = state;
        }

        public static void Remove(ulong id) { if (sStates != null) sStates.Remove(id); }

        public static SimState Get(ulong id)
        {
            if (sStates == null) sStates = new Dictionary<ulong, SimState>();
            SimState state;
            if (!sStates.TryGetValue(id, out state))
            {
                state = new SimState();
                sStates.Add(id, state);
            }
            return state.Repair();
        }

        public static SimState Find(ulong id)
        {
            SimState state;
            return sStates != null && sStates.TryGetValue(id, out state) && state != null ? state.Repair() : null;
        }

        public static List<ulong> Ids()
        {
            return sStates == null ? new List<ulong>() : new List<ulong>(sStates.Keys);
        }

        public static void Clear() { sStates = null; sLotMoods = null; sAuras = null; sLastDaily = 0f; sNoBook = false; sNoHardship = false; sPace = 0; sSettings = null;
            sClimateHour = 0f; sWetHours = 0f; sFirstSnow = 0f; sLastSnow = 0f; sSnowSeen = false; }
    }
}
