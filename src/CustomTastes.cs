using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI.Hud;

namespace EmotionsTS3
{
    // Une attirance ajoutee par un autre mod. Pour les ados, voir CustomTastes.ForTeen.
    public class CustomTaste
    {
        public int Id;                      // TasteRules.IdOf(Key), ecrit dans les sauvegardes
        public string Key, Name, Short, Icon;
        public int Group;                   // categorie du mod, 0 a 4 ; TasteRules.OtherGroup : une nouvelle
        public string Category, Title;      // nouvelle categorie : ce qui la reconnait, et son nom dans la langue du jeu
        public int Level = 5;               // niveau demande pour Skills
        public ulong[] Traits, Skills, Careers, Occults, Moodlets; // un seul suffit
    }

    // Une page de la grille : huit ou neuf attirances.
    public class TastePage
    {
        public string Title;
        public int[] Tastes;
    }

    // Lit les attirances d'autres mods : balises <CustomTaste> de leur fichier XML.
    public static class CustomTastes
    {
        private static readonly string[] sGroups = new string[] { "Hair", "Eyes", "Look", "Character", "Life" }; // ordre de TasteRules.Groups
        private static readonly List<CustomTaste> sAll = new List<CustomTaste>();
        private static readonly Dictionary<int, CustomTaste> sById = new Dictionary<int, CustomTaste>();
        private static int[] sLikes = new int[0], sOffs = new int[0]; // celles qui peuvent sortir au hasard

        public static int Count { get { return sAll.Count; } }
        public static List<CustomTaste> All { get { return sAll; } }

        public static void Clear()
        {
            sAll.Clear();
            sById.Clear();
            sLikes = sOffs = new int[0];
        }

        // null : son mod a ete retire, ou un reglage l'a coupee.
        public static CustomTaste Find(int id)
        {
            CustomTaste c;
            return sById.TryGetValue(id, out c) ? c : null;
        }

        public static bool Read(EmotionTable table, XmlDbData data)
        {
            XmlDbTable rows = EmotionMap.Rows(data, "CustomTaste");
            if (rows == null) return false;
            string locale = StringTable.GetLocale();
            List<int> likes = new List<int>(sLikes), offs = new List<int>(sOffs);
            foreach (XmlDbRow row in rows.Rows)
            {
                string key = row.GetString("Key");
                if (string.IsNullOrEmpty(key)) continue;
                string what = "attraction " + key;
                if (!CustomSettings.Allows(table, row, what)) continue;
                CustomTaste c = new CustomTaste();
                c.Key = key;
                c.Name = CustomEmotions.Text(row, "Name", locale);
                c.Short = CustomEmotions.Text(row, "Short", locale);
                if (c.Short == null) c.Short = c.Name;
                c.Icon = CustomEmotions.Text(row, "Icon", null);
                c.Category = CustomEmotions.Text(row, "Category", null);
                c.Title = CustomEmotions.Text(row, "Category", locale);
                c.Group = Array.IndexOf(sGroups, c.Category);
                if (c.Group < 0) c.Group = TasteRules.OtherGroup;
                c.Traits = List<TraitNames>(table, row, what, "Traits");
                c.Skills = List<SkillNames>(table, row, what, "Skills");
                c.Careers = List<OccupationNames>(table, row, what, "Careers");
                c.Occults = List<OccultTypes>(table, row, what, "Occults");
                c.Moodlets = List<BuffNames>(table, row, what, "Moodlets");
                string level = CustomEmotions.Text(row, "SkillLevel", null), random = CustomEmotions.Text(row, "Random", null), problem = Emotions.CheckKey(key);
                if (problem == null)
                {
                    c.Id = TasteRules.IdOf(key);
                    CustomTaste other = Find(c.Id);
                    if (other != null) problem = string.Compare(other.Key, key, StringComparison.OrdinalIgnoreCase) == 0 ? "already defined" : "same number as " + other.Key + ", choose another key";
                }
                if (problem == null && c.Name == null) problem = "Name is missing";
                if (problem == null && c.Category == null) problem = "Category is missing";
                if (problem == null && level != null && (!int.TryParse(level, out c.Level) || c.Level < 1 || c.Level > 10)) problem = "SkillLevel must be 1 to 10";
                if (problem == null && random != null && random != "Like" && random != "Off") problem = "Random must be Like, Off or empty";
                // Regle du mod : un physique n'est jamais une repulsion tiree au sort. Le joueur, lui, peut la choisir.
                if (problem == null && random == "Off" && (c.Group < 3 || c.Occults.Length > 0)) problem = "Random cannot be Off for looks or occults";
                if (problem != null) { table.Problem(what + " refused: " + problem); continue; }
                sAll.Add(c);
                sById[c.Id] = c;
                if (random == "Like") likes.Add(c.Id);
                if (random == "Off") offs.Add(c.Id);
            }
            sLikes = likes.ToArray();
            sOffs = offs.ToArray();
            return true;
        }

        // Noms du jeu, ou 0x... pour ce qui vient d'un autre mod, separes par des virgules.
        private static ulong[] List<T>(EmotionTable table, XmlDbRow row, string what, string column) where T : struct
        {
            List<ulong> list = new List<ulong>();
            string text = CustomEmotions.Text(row, column, null);
            if (text != null)
            {
                foreach (string part in text.Split(','))
                {
                    string name = part.Trim();
                    if (name.Length == 0) continue;
                    ulong id = 0;
                    T value;
                    if (EmotionTable.IsHex(name)) EmotionTable.TryParseHex(name, out id);
                    else if (Enum.IsDefined(typeof(T), name) && ParserFunctions.TryParseEnum<T>(name, out value, default(T))) id = Convert.ToUInt64(value);
                    if (id == 0) table.Problem(what + ": unknown name in " + column + ", " + name);
                    else if (!list.Contains(id)) list.Add(id);
                }
            }
            return list.ToArray();
        }

        // Un Sim sans choix du joueur : une case restee vide peut recevoir une attirance d'un autre mod.
        public static int[] Fill(int[] t, ulong id)
        {
            TasteRules.Fill(t, id, sLikes, sOffs);
            return t;
        }

        // Meme limite que pour les attirances du mod : un ado n'a que du caractere et des talents, et le mod doit pouvoir le verifier.
        // Donc ni physique, ni nouvelle categorie, ni audace en amour, ni regle ecrite seulement dans un script.
        public static bool ForTeen(int id)
        {
            CustomTaste c = Find(id);
            if (c == null || c.Group != 3 && c.Group != 4 || c.Occults.Length > 0) return false;
            foreach (TraitNames n in new TraitNames[] { TraitNames.Flirty, TraitNames.GreatKisser, TraitNames.HopelessRomantic }) if (Array.IndexOf(c.Traits, (ulong)n) >= 0) return false;
            return c.Traits.Length + c.Skills.Length + c.Careers.Length > 0;
        }

        // ----- Ce Sim correspond-il ? -----

        public static bool Has(Sim sim, int id)
        {
            CustomTaste c = Find(id);
            if (c == null || sim == null || sim.SimDescription == null) return false;
            SimDescription d = sim.SimDescription;
            if (sim.TraitManager != null) foreach (ulong n in c.Traits) if (sim.TraitManager.HasElement((TraitNames)n)) return true;
            if (sim.SkillManager != null) foreach (ulong n in c.Skills) if (sim.SkillManager.GetSkillLevel((SkillNames)n) >= c.Level) return true;
            if (sim.Occupation != null) foreach (ulong n in c.Careers) if ((ulong)sim.Occupation.Guid == n) return true;
            if (!d.YoungAdultOrAbove) return false; // plus jeune : traits, competences et metier seulement
            foreach (ulong n in c.Occults) if (d.OccultManager != null && d.OccultManager.HasOccultType((OccultTypes)n) || n == (ulong)OccultTypes.Ghost && d.IsGhost) return true;
            if (sim.BuffManager != null) foreach (ulong n in c.Moodlets) if (sim.BuffManager.HasElement((BuffNames)n)) return true;
            return TasteApi.Ask(c.Key, sim);
        }

        // ----- Page de choix -----

        public static bool HasCategories { get { return sAll.Exists(delegate(CustomTaste c) { return c.Group == TasteRules.OtherGroup; }); } }

        // Les pages d'une categorie. teen : seulement celles qui conviennent a un ado.
        public static List<TastePage> Pages(int group, bool teen)
        {
            List<TastePage> pages = new List<TastePage>();
            if (group < TasteRules.OtherGroup)
            {
                List<int> tastes = new List<int>(TasteRules.Groups[group]);
                if (teen) tastes.RemoveAll(delegate(int t) { return !TasteRules.ForTeen(t); });
                foreach (CustomTaste c in sAll) if (c.Group == group && (!teen || ForTeen(c.Id))) tastes.Add(c.Id);
                Cut(pages, EmotionText.Get("Group" + group), tastes, false);
                return pages;
            }
            if (teen) return pages;
            List<string> names = new List<string>();
            foreach (CustomTaste c in sAll) if (c.Group == group && !names.Contains(c.Category)) names.Add(c.Category);
            names.Sort(delegate(string a, string b) { return string.Compare(a, b, StringComparison.OrdinalIgnoreCase); });
            foreach (string name in names)
            {
                List<CustomTaste> mine = sAll.FindAll(delegate(CustomTaste c) { return c.Group == group && c.Category == name; });
                Cut(pages, mine[0].Title, mine.ConvertAll<int>(delegate(CustomTaste c) { return c.Id; }), names.Count > 1);
            }
            return pages;
        }

        // La grille a dix cases : "aucun", puis neuf attirances, ou huit et la fleche.
        private static void Cut(List<TastePage> pages, string title, List<int> tastes, bool arrow)
        {
            int size = arrow || tastes.Count > 9 ? 8 : 9, count = (tastes.Count + size - 1) / size;
            for (int i = 0; i < count; i++)
            {
                TastePage p = new TastePage();
                p.Title = count > 1 ? title + " (" + (i + 1) + "/" + count + ")" : title;
                p.Tastes = tastes.GetRange(i * size, Math.Min(size, tastes.Count - i * size)).ToArray();
                pages.Add(p);
            }
        }
    }

    // Pour les mods de script, par reflexion. Contrat public : ne plus changer ces methodes.
    // Adultes seulement : avec un Sim plus jeune, il n'y a jamais rien.
    public static class TasteApi
    {
        private const float kMost = 30f; // ce que toutes les regles ensemble peuvent ajouter ou retirer

        private static readonly Dictionary<string, Predicate<Sim>> sTests = new Dictionary<string, Predicate<Sim>>();
        private static readonly List<Converter<Sim[], float>> sRules = new List<Converter<Sim[], float>>();
        private static bool sBusy; // une regle qui redemande l'attirance ne tourne pas en rond
        internal static bool Busy { get { return sBusy; } }

        // test dit si ce Sim correspond a l'attirance key. S'ajoute aux listes du XML. null : enlever.
        public static bool Test(string key, Predicate<Sim> test)
        {
            if (Emotions.CheckKey(key) != null) return false;
            key = key.ToLowerInvariant();
            if (test == null) sTests.Remove(key); else sTests[key] = test;
            Intimacy.Reset();
            return true;
        }

        // rule recoit { le Sim qui regarde, l'autre } et renvoie des points d'attirance, en plus ou en moins.
        // Appelee seulement quand l'age, la famille et l'orientation le permettent.
        public static void Adjust(Converter<Sim[], float> rule)
        {
            if (rule == null || sRules.Contains(rule)) return;
            sRules.Add(rule);
            Intimacy.Reset();
        }

        // Ce qui lui plait : "Musical", "MonPseudo_Vampires"...
        public static string[] LikesOf(Sim sim) { return Keys(sim, 0, TasteRules.Likes); }

        public static string[] TurnOffsOf(Sim sim) { return Keys(sim, TasteRules.Likes, TasteRules.Slots); }

        // sim correspond-il a cette attirance ?
        public static bool Matches(Sim sim, string key)
        {
            if (key == null || Store.sDisabled || !Intimacy.Adult(sim)) return false;
            return Tastes.Has(sim, TasteRules.Find(key));
        }

        // 0 a 100 : ce que who ressent pour other. L'inverse peut etre tres different.
        public static float Attraction(Sim who, Sim other)
        {
            return Store.sDisabled || who == null || other == null ? 0f : Intimacy.Attraction(who, other);
        }

        private static string[] Keys(Sim sim, int from, int to)
        {
            List<string> keys = new List<string>();
            if (Store.sDisabled || !Main.kAttraction || !Intimacy.Adult(sim)) return keys.ToArray();
            int[] t = Tastes.Of(sim.SimDescription);
            for (int i = from; i < to; i++)
            {
                CustomTaste c = CustomTastes.Find(t[i]);
                if (t[i] >= 0) keys.Add(c != null ? c.Key : ((TasteName)t[i]).ToString());
            }
            return keys.ToArray();
        }

        internal static bool Ask(string key, Sim sim)
        {
            Predicate<Sim> test;
            if (sBusy || !sTests.TryGetValue(key.ToLowerInvariant(), out test)) return false;
            sBusy = true;
            try { return test(sim); }
            catch (Exception ex) { Log.Error(ex); return false; } // la panne d'un autre mod ne doit rien bloquer ici
            finally { sBusy = false; }
        }

        internal static float Bonus(Sim who, Sim other)
        {
            if (sBusy || sRules.Count == 0) return 0f;
            float sum = 0f;
            sBusy = true;
            try
            {
                foreach (Converter<Sim[], float> rule in sRules.ToArray())
                {
                    try
                    {
                        float points = rule(new Sim[] { who, other });
                        if (!float.IsNaN(points)) sum += Math.Max(-kMost, Math.Min(kMost, points));
                    }
                    catch (Exception ex) { Log.Error(ex); }
                }
            }
            finally { sBusy = false; }
            return Math.Max(-kMost, Math.Min(kMost, sum));
        }
    }
}
