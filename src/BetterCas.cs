using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;

namespace EmotionsTS3
{
    // Si BetterCAS est installe, EmotionsTS3 s'y adapte tout seul : la feuille du Sim
    // ("Sim Identity"), les boutons d'attirance du CAS et la derive du jeu suivent alors
    // l'orientation de ce mod (Attracted et LoveStyle, compteurs a +/-10) au lieu du
    // systeme Men / Women / Both de BetterCAS (compteurs a +/-50).
    //
    // Les adolescents (Better CAS 2.2.1) : sa ligne « Attirance » leur sert aussi, avec
    // « Still figuring it out ». Nos deux lignes restent aux jeunes adultes et plus, et
    // l'orientation d'un adolescent reste chez Better CAS.
    //
    // Jusqu'a huit methodes de BetterCAS sont remplacees par MonoPatcher (de LazyDuchess, l'outil
    // dont BetterCAS se sert lui-meme pour patcher le jeu ; son assembly s'appelle
    // « MonoPatcher », son type « MonoPatcherLib.MonoPatcher » : il est cherche par son type).
    // Son cote n'est touche que par reflexion, au moment du jeu : BetterCAS peut etre absent
    // (alors rien ne se passe, EmotionsTS3 marche exactement comme avant) et sa version peut
    // changer. Si un remplacement echoue, l'ancienne synchronisation reprend la main :
    // les clics de Better CAS sont recueillis chaque image (Sync).
    //
    // Priorite de lecture partout : le choix EmotionsTS3, puis les compteurs +/-50 de
    // BetterCAS, puis son magasin, puis ce que disent les compteurs du jeu. En retour,
    // un clic sur les boutons du CAS de BetterCAS s'ecrit dans les deux systemes :
    // retirer l'un des deux mods laisse toujours le choix en place.
    //
    // La feuille du Sim : PeekShown n'a qu'un lecteur, AttractionName. L'orientation
    // complete y voyage donc dans un octet : Attracted (0 a 4) en poids faible, LoveStyle
    // en poids fort (0 = Full). Les valeurs 1, 2 et 3 sans facon d'aimer restent celles
    // de BetterCAS : Men, Women, Both.
    //
    // L'interface du CAS reste celle d'avant : la ligne « Attirance » de Better CAS
    // (hommes, femmes, les deux) est gardee telle quelle, et deux lignes de boutons
    // s'y ajoutent dessous, ecrites avec nos textes : personne ou laisser le jeu
    // decider, puis la facon d'aimer. L'orientation se choisit a cet endroit seulement :
    // l'onglet « Attirances » de ce mod n'en parle alors plus.
    public static class BetterCas
    {
        private const byte kMen = 1, kWomen = 2, kBoth = 3, kNeither = 4; // valeurs de BetterCASAttraction
        private const int kAttracted = 50, kNotAttracted = -50;           // compteurs de BetterCAS
        private const BindingFlags kStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // La ligne « Attirance » du CAS de Better CAS : son etiquette et ses trois boutons.
        private const uint kLabel = 0x0bca5120, kMenButton = 0x0bca5121; // Femmes : +1 ; les deux : +2
        private const uint kSearching = 0x0bca5125; // « Still figuring it out », pour les adolescents (2.2.1)
        private const uint kOurLabel = 0x6e5a0000, kOurButton = 0x6e5a0010; // autres numeros : Better CAS ne les confond pas
        private const ulong kRowLayout = 0xcaec0fef346ba835; // la ligne « Attirance » du package de Better CAS
        private const float kExtra = 112f; // hauteur ajoutee, pour des boutons de 42

        // ----- Cote BetterCAS, par reflexion (charges quand son assembly apparait) -----
        private static MethodInfo sReplace;    // MonoPatcherLib.MonoPatcher.ReplaceMethod(MethodInfo, MethodInfo)
        private static MethodInfo sBcTryGet;  // BetterCASAttraction.TryGetChoice(ulong, out byte)
        private static MethodInfo sBcSet;     // BetterCASAttraction.Set(ulong, byte)
        private static MethodInfo sBcResolve; // BetterCASIdentityIds.Resolve(SimDescription) -> ulong

        private static bool sWatching;
        private static bool sReady;            // les magasins de BetterCAS sont branches
        private static bool sInstalled;        // les remplacements de methodes ont ete tentes une fois
        private static int sReplaced;
        private static bool sPatchedSet;        // SetChoice de BetterCAS remplace : ses clics arrivent dans notre SetChoice
        private static readonly List<string> sReported = new List<string>();
        private static bool sSeen;             // l'assembly BetterCAS est apparu
        private static bool sFailed;          // nos lignes du CAS ont renonce : Emotions reprend sa propre interface

        // Ce que nous avons deplace : si Better CAS refait sa mise en page, on recommence.
        private static WindowBase sHost;
        private static readonly WindowBase[] sRows = new WindowBase[2];
        private static readonly Button[] sButtons = new Button[5];
        private static readonly int[] sValues = new int[] { (int)Attracted.Nobody, (int)Attracted.Auto, 10 + (int)LoveStyle.Full, 10 + (int)LoveStyle.Asexual, 10 + (int)LoveStyle.Aromantic };
        private static readonly Dictionary<WindowBase, float> sMoved = new Dictionary<WindowBase, float>();
        private static float sHeight, sDelta;
        // Fonds et cadres etires : leur hauteur d'origine (0 : la fenetre n'est pas un cadre a etirer).
        private static readonly Dictionary<WindowBase, float> sStretched = new Dictionary<WindowBase, float>();
        private static bool sDumped;
        // Le bouton « Hommes » de Better CAS : l'ancre de la recherche. Le chercher une image sur huit suffit,
        // la fouille de toutes les fenetres a chaque image ne se voit pas.
        private static Button sMen;
        private static uint sScan;
        // La mise en page d'Arrange, refaite a chaque image : des listes gardees d'une image sur l'autre.
        private static readonly List<WindowBase> sMove = new List<WindowBase>();
        private static readonly List<float> sTo = new List<float>();

        // Better CAS est la et nos lignes du CAS tiennent encore : l'orientation se choisit chez lui.
        public static bool Present
        {
            get { return sSeen && !sFailed; }
        }

        // L'attirance de ce mod est allumee, et le mod n'est pas en preparation de desinstallation.
        private static bool Usable
        {
            get { return Main.kAttraction && !Store.sDisabled; }
        }

        // L'etat du Sim s'il a un choix du joueur ; sinon null (Auto sans facon d'aimer, ou rien).
        private static SimState ChoiceOf(SimDescription sim)
        {
            if (sim == null || !Usable) return null;
            SimState s = Tastes.StateOf(sim);
            return s != null && (s.Attracted != 0 || s.LoveStyle != 0) ? s : null;
        }

        // =====================================================================
        // Installation : appelee au demarrage, puis a chaque monde charge. BetterCAS
        // peut apparaitre avant ou apres : les deux ordres marchent.
        // =====================================================================

        public static void Install()
        {
            if (!sWatching)
            {
                sWatching = true;
                try { AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad; }
                catch (Exception ex) { Report("Install", ex); }
            }
            TryStart();
        }

        private static void TryStart()
        {
            try
            {
                Assembly bettercas = FindAssembly("BetterCAS");
                if (bettercas == null) return;
                sSeen = true;
                if (!sReady)
                {
                    sReady = true;
                    FindStores(bettercas);   // ses magasins, par reflexion : sans MonoPatcher non plus
                }
                if (sInstalled) return;
                sReplace = FindReplaceMethod();
                if (sReplace == null) return;   // pas de MonoPatcher : la synchronisation prendra le relais
                sInstalled = true;
                InstallAll();
            }
            catch (Exception ex) { Report("TryStart", ex); }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            try { TryStart(); }
            catch { }
        }

        // Les trois fonctions de BetterCAS lues ou ecrites par la synchronisation.
        private static void FindStores(Assembly bettercas)
        {
            Type attraction = bettercas.GetType("BetterCAS.BetterCASAttraction");
            if (attraction != null)
            {
                sBcTryGet = attraction.GetMethod("TryGetChoice", new Type[] { typeof(ulong), typeof(byte).MakeByRefType() });
                sBcSet = attraction.GetMethod("Set", new Type[] { typeof(ulong), typeof(byte) });
            }
            Type ids = bettercas.GetType("BetterCAS.BetterCASIdentityIds");
            if (ids != null) sBcResolve = ids.GetMethod("Resolve", new Type[] { typeof(SimDescription) });
        }

        private static void InstallAll()
        {
            try
            {
                Assembly bettercas = FindAssembly("BetterCAS");
                Type identity = bettercas.GetType("BetterCAS.BetterCASIdentity");
                Type profile = bettercas.GetType("BetterCAS.BetterCASSimProfileData");
                if (identity == null || profile == null) { Note("BetterCAS : classes introuvables"); return; }

                sReplaced += Replace(identity, "GetChoice", "GetChoice");
                sReplaced += Replace(identity, "GetShown", "GetShown");
                sReplaced += Replace(identity, "PeekShown", "PeekShown");
                int set = Replace(identity, "SetChoice", "SetChoice");
                sPatchedSet = set > 0;
                sReplaced += set;
                sReplaced += Replace(identity, "ApplyAttraction", "ApplyAttraction");
                sReplaced += Replace(identity, "ResetNeutral", "ResetNeutral");
                if (identity.GetMethod("ClearChoice", kStatic) != null) sReplaced += Replace(identity, "ClearChoice", "ClearChoice"); // depuis la 2.2.1
                sReplaced += Replace(profile, "AttractionName", "AttractionName");
            }
            catch (Exception ex) { Report("InstallAll", ex); }
        }

        // Remplace une methode statique de BetterCAS par la notre. Refuse si les signatures
        // ne collent pas : un echange de descripteurs sans meme signature planterait le jeu.
        private static int Replace(Type target, string name, string mine)
        {
            try
            {
                MethodInfo original = target.GetMethod(name, kStatic);
                MethodInfo replacement = typeof(BetterCas).GetMethod(mine, kStatic);
                if (original == null || replacement == null) { Note(name + " : introuvable, non remplace"); return 0; }
                if (original.ReturnType != replacement.ReturnType || !SameParameters(original, replacement))
                {
                    Note(name + " : signature differente, non remplace");
                    return 0;
                }
                sReplace.Invoke(null, new object[] { original, replacement });
                return 1;
            }
            catch (Exception ex) { Report("Replace " + name, ex); return 0; }
        }

        private static bool SameParameters(MethodInfo a, MethodInfo b)
        {
            ParameterInfo[] pa = a.GetParameters(), pb = b.GetParameters();
            if (pa.Length != pb.Length) return false;
            for (int i = 0; i < pa.Length; i++) if (pa[i].ParameterType != pb[i].ParameterType) return false;
            return true;
        }

        private static Assembly FindAssembly(string name)
        {
            try
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (asm.GetName().Name == name) return asm;
                }
            }
            catch { }
            return null;
        }

        // MonoPatcher, de LazyDuchess : l'assembly s'appelle « MonoPatcher », le type « MonoPatcherLib.MonoPatcher ».
        // Le chercher par son type, dans tous les assemblys charges : son nom a deja trompe une fois.
        private static MethodInfo FindReplaceMethod()
        {
            try
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = asm.GetType("MonoPatcherLib.MonoPatcher", false);
                    if (t == null) continue;
                    MethodInfo m = t.GetMethod("ReplaceMethod", new Type[] { typeof(MethodInfo), typeof(MethodInfo) });
                    if (m != null) return m;
                }
            }
            catch { }
            return null;
        }

        // =====================================================================
        // Lectures du magasin de BetterCAS (comme les originales, sans son assembly)
        // =====================================================================

        // Les combinaisons exactes +/-50 que BetterCAS ecrit lui-meme.
        internal static byte FromCounters(SimDescription sim)
        {
            try
            {
                if (sim == null) return 0;
                int male = sim.mGenderPreferenceMale, female = sim.mGenderPreferenceFemale;
                if (male == kNotAttracted && female == kAttracted) return kWomen;
                if (male == kAttracted && female == kNotAttracted) return kMen;
                if (male == kAttracted && female == kAttracted) return kBoth;
            }
            catch { }
            return 0;
        }

        // L'orientation du jeu par les signes, comme Reading de BetterCAS : Men, Women,
        // Both, Neither, ou 0 quand rien n'est encore decide (0/0, la valeur de depart).
        private static byte ReadingOf(SimDescription sim)
        {
            try
            {
                if (sim == null) return 0;
                int male = sim.mGenderPreferenceMale, female = sim.mGenderPreferenceFemale;
                if (male == 0 && female == 0) return 0;
                if (male > 0 || female > 0)
                {
                    if (female <= 0) return kMen;
                    if (male <= 0) return kWomen;
                    return kBoth;
                }
                if (male == 0) return kMen;
                if (female == 0) return kWomen;
                return kNeither;
            }
            catch { return 0; }
        }

        // Le choix enregistre, sauf si les compteurs disent maintenant autre chose : le
        // dernier changement gagne. Des compteurs revenus a 0/0 ne sont qu'une remise a
        // zero : le choix tient toujours.
        private static byte StillChosen(SimDescription sim, byte saved)
        {
            byte now = ReadingOf(sim);
            return now == 0 || now == saved ? saved : (byte)0;
        }

        private static void WriteCounters(SimDescription sim, byte choice)
        {
            try
            {
                if (sim == null || choice == 0) return;
                sim.mGenderPreferenceMale = choice == kWomen ? kNotAttracted : kAttracted;
                sim.mGenderPreferenceFemale = choice == kMen ? kNotAttracted : kAttracted;
            }
            catch { }
        }

        private static ulong ResolveId(SimDescription sim)
        {
            try
            {
                if (sim != null && sBcResolve != null) return (ulong)sBcResolve.Invoke(null, new object[] { sim });
            }
            catch { }
            return sim == null ? 0UL : sim.SimDescriptionId;
        }

        private static bool TryGetBc(ulong id, out byte value)
        {
            value = 0;
            try
            {
                if (sBcTryGet == null || id == 0UL) return false;
                object[] args = new object[] { id, (byte)0 };
                bool had = (bool)sBcTryGet.Invoke(null, args);
                value = (byte)args[1];
                return had && value != 0;
            }
            catch { return false; }
        }

        // BetterCASIdentity.GetChoice : compteurs d'abord, magasin ensuite.
        private static byte GetChoiceBc(SimDescription sim)
        {
            byte value = FromCounters(sim);
            if (value != 0) return value;
            byte stored;
            if (TryGetBc(ResolveId(sim), out stored)) return StillChosen(sim, stored);
            return 0;
        }

        // BetterCASIdentity.GetShown : le choix, sinon ce que disent les compteurs,
        // sinon Both (rien de decide : le jeu ne refuse personne).
        private static byte ShownBc(SimDescription sim)
        {
            byte value = GetChoiceBc(sim);
            if (value == 0) value = ReadingOf(sim);
            return value == 0 ? kBoth : value;
        }

        // =====================================================================
        // Methodes remplacees dans BetterCAS (signatures identiques)
        // =====================================================================

        // Le choix du joueur, 0 s'il n'y en a pas. Celui d'EmotionsTS3 passe avant ;
        // Nobody devient Neither, que BetterCAS n'affiche jamais comme un choix.
        public static byte GetChoice(SimDescription sim)
        {
            try
            {
                SimState s = ChoiceOf(sim);
                if (s != null)
                {
                    if (s.Attracted == (int)Attracted.Nobody) return kNeither;
                    if (s.Attracted != (int)Attracted.Auto) return (byte)s.Attracted;
                    return 0;   // Auto : pas de choix, meme avec une facon d'aimer
                }
                return GetChoiceBc(sim);
            }
            catch (Exception ex) { Report("GetChoice", ex); return 0; }
        }

        // Ce que les boutons du CAS cochent. Nobody ne coche rien (BetterCAS n'a pas de
        // bouton pour cela) ; Auto se comporte comme un Sim sans choix : ce que le jeu
        // sait deja par ses compteurs, sinon Both.
        public static byte GetShown(SimDescription sim)
        {
            try
            {
                SimState s = ChoiceOf(sim);
                if (s != null)
                {
                    if (s.Attracted == (int)Attracted.Nobody) return kNeither;
                    if (s.Attracted != (int)Attracted.Auto) return (byte)s.Attracted;
                }
                return ShownBc(sim);
            }
            catch (Exception ex) { Report("GetShown", ex); return kBoth; }
        }

        // La source de la feuille du Sim. Un choix EmotionsTS3 y voyage en entier :
        // Attracted (0 a 4) en poids faible, LoveStyle en poids fort.
        public static byte PeekShown(SimDescription sim, ulong id)
        {
            try
            {
                SimState s = ChoiceOf(sim);
                if (s != null) return (byte)(s.Attracted | (s.LoveStyle << 4));
                byte value = FromCounters(sim);
                byte stored;
                if (value == 0 && TryGetBc(id, out stored)) value = StillChosen(sim, stored);
                if (value == 0) value = ReadingOf(sim);
                return value == 0 ? kBoth : value;
            }
            catch (Exception ex) { Report("PeekShown", ex); return kBoth; }
        }

        // Un clic sur les boutons du CAS. D'abord EmotionsTS3 (Orientation.Choose garde
        // les preferences du jeu d'avant le choix), puis le magasin de BetterCAS et ses
        // compteurs : retirer l'un des deux mods laisse toujours le choix en place.
        // Un nouveau Sim du CAS (numero 0) n'est ecrit nulle part, comme BetterCAS seul.
        public static void SetChoice(SimDescription sim, byte choice)
        {
            try
            {
                if (sim == null) return;
                // Un adolescent sans choix chez nous n'en recoit pas : Better CAS le garde seul.
                if (Usable && sim.SimDescriptionId != 0UL && choice >= kMen && choice <= kBoth && (Grown(sim) || ChoiceOf(sim) != null))
                {
                    SimState s = Tastes.StateOf(sim);
                    if (s == null) s = Store.Get(sim.SimDescriptionId);
                    Orientation.Choose(sim, s, (Attracted)choice);
                }
                if (sBcSet != null) sBcSet.Invoke(null, new object[] { ResolveId(sim), choice });
                WriteCounters(sim, choice);
            }
            catch (Exception ex) { Report("SetChoice", ex); }
        }

        // « Still figuring it out » : plus de choix nulle part, et les compteurs du jeu a leur
        // valeur de depart. Sans ce remplacement, un ancien choix chez nous se recocherait.
        public static void ClearChoice(SimDescription sim)
        {
            try
            {
                if (sim == null) return;
                if (Usable && sim.SimDescriptionId != 0UL)
                {
                    SimState s = Tastes.StateOf(sim);
                    if (s != null && s.Attracted != 0) Orientation.Choose(sim, s, Attracted.Auto);
                }
                if (sBcSet != null) sBcSet.Invoke(null, new object[] { ResolveId(sim), (byte)0 });
                sim.mGenderPreferenceMale = 0;
                sim.mGenderPreferenceFemale = 0;
            }
            catch (Exception ex) { Report("ClearChoice", ex); }
        }

        private static bool Grown(SimDescription sim)
        {
            return (sim.Age & (CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
        }

        // Appelle par BetterCAS quand le jeu voudrait faire deriver la preference apres
        // un geste romantique. Un choix EmotionsTS3 re-impose ses compteurs (+/-10, avec
        // Nobody) et bloque la derive ; Auto et les autres Sims suivent BetterCAS.
        public static bool ApplyAttraction(SimDescription sim)
        {
            try
            {
                SimState s = ChoiceOf(sim);
                if (s != null && s.Attracted != (int)Attracted.Auto)
                {
                    Orientation.Apply(sim, s);
                    return true;
                }
                byte choice = GetChoiceBc(sim);
                if (choice == 0) return false;
                WriteCounters(sim, choice);
                return true;
            }
            catch (Exception ex) { Report("ApplyAttraction", ex); return false; }
        }

        // Appelle par BetterCAS quand un Sim entre dans un monde : le jeu remet les
        // compteurs a zero. Un choix EmotionsTS3 se re-impose (+/-10) ; les autres Sims
        // suivent BetterCAS (un choix +/-50 est garde, le reste est remis a zero).
        public static void ResetNeutral(SimDescription sim)
        {
            try
            {
                SimState s = ChoiceOf(sim);
                if (s != null && s.Attracted != (int)Attracted.Auto)
                {
                    Orientation.Apply(sim, s);
                    return;
                }
                if (sim == null || FromCounters(sim) != 0) return;
                sim.mGenderPreferenceMale = 0;
                sim.mGenderPreferenceFemale = 0;
            }
            catch (Exception ex) { Report("ResetNeutral", ex); }
        }

        // Le texte de la ligne "Attracted to" de la feuille du Sim : les chaines de ce
        // mod, facon d'aimer comprise, comme Orientation.Describe. Une valeur BetterCAS
        // sans facon d'aimer (1, 2, 3) garde donc aussi ces chaines : une seule voix.
        public static string AttractionName(byte attraction)
        {
            try
            {
                int a = attraction & 0x0F, love = attraction >> 4;
                string text = EmotionText.Get("Attracted" + a);
                if (love > 0 && a != (int)Attracted.Nobody)
                {
                    text = text + ", " + EmotionText.Get("Love" + love).ToLower();
                }
                return text;
            }
            catch (Exception ex) { Report("AttractionName", ex); return ""; }
        }

        // =====================================================================
        // L'interface du CAS : deux lignes sous celle de Better CAS
        // =====================================================================

        // Appele a chaque image par GameMenus.
        public static void Refresh()
        {
            if (!Present) return;
            try
            {
                if (CASPuck.Instance == null) { Reset(); return; }
                sScan++;
                if (!Alive(sMen) || sScan % 8 == 0) // une fouille complete une image sur huit : le reste du temps, l'ancre connue
                {
                    Button found = UIManager.GetMainWindow().GetChildByID(kMenButton, true) as Button;
                    if (found == null) { Reset(); return; }
                    sMen = found;
                }
                Button men = sMen;
                WindowBase label = men.Parent, panel = label.Parent;
                if (label != sHost) Create(label, panel);

                SimDescription d = CasTastes.Current();
                if (d != null && Tastes.Young(d)) d = null; // chez les ados, la ligne reste celle de Better CAS
                bool shown = d != null && label.Visible;
                foreach (WindowBase row in sRows) row.Visible = shown;
                Arrange(panel, label, men, shown);
                if (!shown) return;

                if (!sPatchedSet && Usable) Sync(d);   // sans SetChoice remplace : reprendre ses clics, comme avant
                SimState s = Tastes.StateOf(d);
                int attracted = (int)Orientation.Of(s), love = (int)Orientation.StyleOf(s);

                // Les trois boutons de Better CAS suivent l'orientation de ce mod : sans
                // choix, il n'en allume aucun (Better CAS allumerait « Les deux »).
                for (uint i = 0; i < 3; i++)
                {
                    Button b = label.GetChildByID(kMenButton + i, false) as Button;
                    if (b != null) Light(b, attracted == i + 1);
                }
                for (int i = 0; i < sButtons.Length; i++)
                {
                    bool style = sValues[i] >= 10;
                    sButtons[i].Enabled = !style || attracted != (int)Attracted.Nobody;
                    Light(sButtons[i], style ? attracted != (int)Attracted.Nobody && love == sValues[i] - 10 : attracted == sValues[i]);
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Le panneau peut se fermer sans que le CAS se ferme. Le jeu reprend alors l'enveloppe du bouton, parfois pour une autre fenetre.
        private static bool Alive(Button men)
        {
            if (men == null || men.Disposed || men.ID != kMenButton) return false;
            WindowBase label = men.Parent;
            return label != null && label.ID == kLabel && label.Parent != null;
        }

        private static void Light(Button b, bool on) { if (b.Selected != on) b.Selected = on; }

        // Un choix fait chez nous, au moment du clic : lui en faire part. Retirer l'un des deux mods
        // laisse donc toujours le choix en place. Auto et Personne eteignent aussi son magasin :
        // sans cela, un ancien choix dormirait la et ressusciterait a la premiere derive de ses
        // compteurs vers une paire +-50.
        public static void Push(SimDescription d, Attracted a)
        {
            try
            {
                if (d == null || !Present || !Usable || sBcSet == null) return;
                if (a == Attracted.Auto || a == Attracted.Nobody)
                {
                    sBcSet.Invoke(null, new object[] { ResolveId(d), (byte)0 });
                    // Auto : ses compteurs a +-50 seraient relus comme un choix.
                    if (a == Attracted.Auto && FromCounters(d) != 0) { d.mGenderPreferenceMale = 0; d.mGenderPreferenceFemale = 0; }
                    return;
                }
                sBcSet.Invoke(null, new object[] { ResolveId(d), (byte)a });
                WriteCounters(d, (byte)a);
            }
            catch (Exception ex) { Report("Push", ex); }
        }

        // Sans remplacement de SetChoice (MonoPatcher absent, ou signature changee) : les clics de
        // Better CAS tournent sur son propre code. Reprendre son choix chaque image, comme le faisait
        // l'ancienne version : le dernier qui bouge gagne. En retour, quand il n'a rien choisi,
        // notre choix lui est donne : sa ligne et sa feuille restent d'accord avec nous.
        private static void Sync(SimDescription d)
        {
            if (d == null) return;
            SimState s = Tastes.StateOf(d);
            byte theirs = GetChoiceBc(d);
            if (theirs == 0)
            {
                if (s == null || sBcSet == null) return;
                if (s.Attracted != 0 && s.Attracted != (int)Attracted.Nobody)
                {
                    sBcSet.Invoke(null, new object[] { ResolveId(d), (byte)s.Attracted });
                    WriteCounters(d, (byte)s.Attracted);
                }
                else
                {
                    sBcSet.Invoke(null, new object[] { ResolveId(d), (byte)0 });
                    // Auto : ses compteurs a +-50 seraient relus comme un choix ; Personne : rien chez lui.
                    if (s.Attracted == 0 && FromCounters(d) != 0) { d.mGenderPreferenceMale = 0; d.mGenderPreferenceFemale = 0; }
                }
                return;
            }
            // Un clic chez lui (Men, Women, Both) : le prendre, en direct comme l'ancienne version.
            // Personne n'y est jamais chez BetterCAS.
            if (s == null) s = Store.Get(d.SimDescriptionId);
            if (s.Attracted == theirs) return;
            if (s.Attracted == 0) s.OldMale = s.OldFemale = 0;
            s.Attracted = theirs;
            s.TastesRead = true;
            Intimacy.Reset();
        }

        // Deux copies de la ligne de Better CAS : meme apparence que ses boutons.
        // Les fenetres se comparent avec == (leur numero), jamais par reference : le jeu ne garde que
        // 100 enveloppes et en recree d'autres pour la meme fenetre quand le CAS en compte davantage.
        private static void Create(WindowBase label, WindowBase panel)
        {
            Reset();
            string[] texts = new string[] { "Attracted4", "Attracted0", "Love0", "Love1", "Love2" };
            string[] tips = new string[] { "AttractedTip4", "AttractedTip0", "LoveTip0", "LoveTip1", "LoveTip2" };
            for (int row = 0; row < 2; row++)
            {
                if (UIManager.LoadLayoutAndAddToWindow(new ResourceKey(kRowLayout, 0x025c95b6u, 0u), panel) == null)
                    throw new InvalidOperationException("Better CAS: row layout not found");
                WindowBase copy = null;
                for (uint i = 0; i < 300 && copy == null; i++)
                {
                    WindowBase child = panel.GetChildByIndex(i);
                    if (child == null) break;
                    if (child.ID == kLabel && child != label) copy = child;
                }
                if (copy == null) throw new InvalidOperationException("Better CAS: row not found");
                copy.ID = kOurLabel + (uint)row;
                sRows[row] = copy;
                ((Text)copy).Caption = row == 0 ? "" : EmotionText.Get("PickLove");
                WindowBase line = copy.GetChildByIndex(0);
                if (row == 0 && line != null && !(line is Button)) line.Visible = false;

                // Le bouton des adolescents, cache dans le modele : jamais chez nous, et sous un autre
                // numero pour que Better CAS ne prenne pas notre copie pour le sien.
                Button searching = copy.GetChildByID(kSearching, false) as Button;
                if (searching != null) { searching.ID = kOurButton + 8u + (uint)row; searching.Visible = false; }
                int count = row == 0 ? 2 : 3, first = row == 0 ? 0 : 2;
                for (uint i = 0; i < 3; i++)
                {
                    Button b = copy.GetChildByID(kMenButton + i, false) as Button;
                    if (b == null) throw new InvalidOperationException("Better CAS: button not found");
                    b.ID = kOurButton + (uint)(row * 3) + i;
                    if (i >= count) { b.Visible = false; continue; }
                    int at = first + (int)i;
                    b.Caption = EmotionText.Get(texts[at]);
                    b.TooltipText = EmotionText.Get(tips[at]);
                    int value = sValues[at];
                    b.Click += delegate(WindowBase sender, UIButtonClickEventArgs args) { args.Handled = true; Click(value); };
                    sButtons[at] = b;
                }
            }
            // Premiere ligne : deux boutons se partagent toute la largeur.
            Rect a = sButtons[0].Area, z = sButtons[1].Area;
            float left = a.TopLeft.x, width = (z.BottomRight.x + z.Width - left) / 2f;
            sButtons[0].Area = EmotionHud.Box(left, a.TopLeft.y, width, a.Height);
            sButtons[1].Area = EmotionHud.Box(left + width, a.TopLeft.y, width, a.Height);
            sHost = label;
        }

        // Place les deux lignes, descend ce qui suit et agrandit le panneau ; annule quand elles sont cachees.
        private static void Arrange(WindowBase panel, WindowBase label, Button men, bool shown)
        {
            float scale = men.Area.Height / 42f;
            Rect own = label.Area;
            for (int row = 0; row < 2; row++)
            {
                float y = own.TopLeft.y + (row == 0 ? 46f : 112f) * scale;
                if (Math.Abs(sRows[row].Area.TopLeft.y - y) > 0.5f) sRows[row].Area = EmotionHud.Box(own.TopLeft.x, y, own.Width, own.Height);
            }

            float delta = shown ? kExtra * scale : 0f;
            float limit = own.TopLeft.y + men.Area.BottomRight.y - 4f * scale;
            sMove.Clear();
            sTo.Clear();
            for (uint i = 0; i < 300; i++)
            {
                WindowBase w = panel.GetChildByIndex(i);
                if (w == null) break;
                if (w == label || w == sRows[0] || w == sRows[1]) continue;
                float y = w.Area.TopLeft.y, mine;
                bool ours = sMoved.TryGetValue(w, out mine) && Math.Abs(y - mine) < 0.5f;
                float original = ours ? y - sDelta : y;
                if (!ours && (!shown || original < limit)) continue;
                sMove.Add(w);
                sTo.Add(original + delta);
            }

            // La hauteur d'abord : des fenetres ancrees en bas bougent avec elle, puis sont replacees.
            Rect box = panel.Area;
            float height = Math.Abs(box.Height - sHeight) < 0.5f ? box.Height - sDelta + delta : box.Height + delta;
            if (Math.Abs(box.Height - height) > 0.5f) panel.Area = EmotionHud.Box(box.TopLeft.x, box.TopLeft.y, box.Width, height);
            sHeight = height;
            sDelta = delta;

            sMoved.Clear();
            for (int i = 0; i < sMove.Count; i++)
            {
                Rect r = sMove[i].Area;
                if (Math.Abs(r.TopLeft.y - sTo[i]) > 0.5f) sMove[i].Area = EmotionHud.Box(r.TopLeft.x, sTo[i], r.Width, r.Height);
                if (shown) sMoved[sMove[i]] = sTo[i];
            }

            // Le fond n'est pas la fenetre du panneau : etirer tout cadre de sa largeur qui traverse la nouvelle zone.
            Stretch(panel.Parent ?? panel, panel, Top(panel) + limit, delta, scale, 0);
            if (!shown) sStretched.Clear();
            else if (!sDumped) Dump(panel);
        }

        private static float Top(WindowBase w) { return w.WindowToScreen(new Vector2(0f, 0f)).y; }

        private static void Stretch(WindowBase w, WindowBase panel, float line, float delta, float scale, int depth)
        {
            if (w != panel && w != sRows[0] && w != sRows[1])
            {
                Rect r = w.Area;
                float original;
                if (!sStretched.TryGetValue(w, out original))
                {
                    float top = Top(w), ratio = r.Width / panel.Area.Width;
                    bool frame = delta > 0f && w.Visible && ratio > 0.7f && ratio < 1.5f && r.Height > 300f * scale && top < line && top + r.Height > line;
                    original = frame ? r.Height : 0f;
                    if (frame || w.Visible) sStretched[w] = original; // meme sans etre un cadre : Top(w) n'a plus a etre recalcule
                }
                if (original > 0f && Math.Abs(r.Height - original - delta) > 0.5f)
                    w.Area = EmotionHud.Box(r.TopLeft.x, r.TopLeft.y, r.Width, original + delta);
            }
            if (depth >= 3) return;
            for (uint i = 0; i < 300; i++)
            {
                WindowBase child = w.GetChildByIndex(i);
                if (child == null) break;
                Stretch(child, panel, line, delta, scale, depth + 1);
            }
        }

        // Une fois par session : la disposition des fenetres, dans un ScriptError_*.xml, pour corriger si le fond reste court.
        private static void Dump(WindowBase panel)
        {
            sDumped = true;
            StringBuilder text = new StringBuilder();
            Describe(text, panel.Parent ?? panel, panel, 0);
            Log.Write("Better CAS layout report (not an error)", text.ToString());
        }

        private static void Describe(StringBuilder text, WindowBase w, WindowBase panel, int depth)
        {
            Rect r = w.Area;
            text.Append('\n').Append(' ', depth).Append(w.GetType().Name).Append(' ').Append(w.ID.ToString("x"))
                .Append(' ').Append((int)r.TopLeft.x).Append(',').Append((int)r.TopLeft.y).Append(' ').Append((int)r.Width).Append('x').Append((int)r.Height)
                .Append(w.Visible ? "" : " hidden").Append(w == panel ? " PANEL" : "");
            if (depth >= 3) return;
            for (uint i = 0; i < 300 && text.Length < 20000; i++)
            {
                WindowBase child = w.GetChildByIndex(i);
                if (child == null) break;
                Describe(text, child, panel, depth + 1);
            }
        }

        private static void Click(int value)
        {
            try
            {
                SimDescription d = CasTastes.Current();
                if (d == null) return;
                TasteBoard.Choose(d, TasteRules.Slots, value);
                Intimacy.Reset();
            }
            catch (Exception ex) { Fail(ex); }
        }

        // Le jeu detruit ces fenetres avec les siennes.
        public static void Reset()
        {
            sHost = null;
            sMen = null;
            sMoved.Clear();
            sStretched.Clear();
            sHeight = sDelta = 0f;
        }

        // En cas d'erreur, Emotions reprend sa propre interface pour la session — et rend au CAS
        // sa mise en page d'origine, du mieux possible : mieux vaut un panneau d'origine qu'un
        // panneau deplace dont plus personne ne s'occupe.
        private static void Fail(Exception ex)
        {
            sFailed = true;
            try { PutBack(); }
            catch (Exception) { } // du mieux possible : la suite se debrouillera
            Reset();
            Main.Error(ex);
        }

        // Remonte les fenetres deplacees, rend aux cadres leur hauteur et au panneau la sienne.
        private static void PutBack()
        {
            if (sHost == null) return;
            WindowBase panel = sHost.Parent;
            foreach (WindowBase row in sRows) if (row != null) row.Visible = false;
            foreach (KeyValuePair<WindowBase, float> moved in sMoved)
            {
                Rect r = moved.Key.Area;
                float y = moved.Value - sDelta;
                if (Math.Abs(r.TopLeft.y - y) > 0.5f) moved.Key.Area = EmotionHud.Box(r.TopLeft.x, y, r.Width, r.Height);
            }
            foreach (KeyValuePair<WindowBase, float> stretched in sStretched)
            {
                if (stretched.Value <= 0f) continue; // pas un cadre : jamais etire
                Rect r = stretched.Key.Area;
                if (Math.Abs(r.Height - stretched.Value) > 0.5f) stretched.Key.Area = EmotionHud.Box(r.TopLeft.x, r.TopLeft.y, r.Width, stretched.Value);
            }
            if (panel != null && sDelta != 0f)
            {
                Rect box = panel.Area;
                float height = box.Height - sDelta;
                if (Math.Abs(box.Height - height) > 0.5f) panel.Area = EmotionHud.Box(box.TopLeft.x, box.TopLeft.y, box.Width, height);
            }
        }

        // =====================================================================
        // Erreurs : une seule fois par endroit, dans le ScriptError du mod.
        // =====================================================================

        private static void Report(string where, Exception ex)
        {
            try
            {
                if (sReported.Contains(where)) return;
                sReported.Add(where);
                if (ex != null) Log.Error(ex);
            }
            catch { }
        }

        // Une panne d'adaptation sans exception : dite une fois, et le jeu continue
        // avec le comportement de BetterCAS d'origine.
        private static void Note(string what)
        {
            try
            {
                if (sReported.Contains(what)) return;
                sReported.Add(what);
                Log.Write("BetterCAS", "EmotionsTS3 could not adapt to this BetterCAS version (" + what
                    + "). Everything else works; BetterCAS keeps its own behavior.");
            }
            catch { }
        }
    }
}
