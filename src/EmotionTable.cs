// Fusion des classements de moodlets. AUCUNE dependance au jeu : ce fichier se teste hors des Sims 3.
using System;
using System.Collections.Generic;

namespace EmotionsTS3
{
    public class MapEntry
    {
        public Emotion Emotion;
        public float Weight;   // 0 = calcule d'apres la valeur d'humeur du moodlet
        public bool Comfort;
    }

    // Le classement du mod est lu en premier, puis ceux des autres mods. Le dernier lu gagne.
    public class EmotionTable
    {
        public const float MaxWeight = 10f; // au-dela, un moodlet bloquerait l'emotion pendant des jours

        public readonly Dictionary<ulong, MapEntry> Entries = new Dictionary<ulong, MapEntry>();
        public readonly List<string> Problems = new List<string>(); // en anglais, pour les moddeurs
        public int Extensions;       // classements d'autres mods lus
        public int ExtensionEntries; // lignes acceptees dans ces classements
        private readonly Dictionary<ulong, string> mOwners = new Dictionary<ulong, string>();
        private string mSource;      // null = classement du mod

        public void Begin(string source)
        {
            mSource = source;
            if (source != null) Extensions++;
        }

        // Seconde lecture d'une source deja comptee.
        public void Resume(string source) { mSource = source; }

        public void Problem(string text)
        {
            Problems.Add((mSource == null ? "EmotionsTS3_Map" : mSource) + ": " + text);
        }

        public void Add(string moodlet, ulong guid, Emotion emotion, float weight, bool comfort)
        {
            string owner;
            if (mSource != null && mOwners.TryGetValue(guid, out owner) && owner != mSource)
            {
                Problem(moodlet + " was already set by " + owner + ", now replaced");
            }
            if (!(weight > 0f)) weight = 0f; // negatif ou illisible : poids automatique
            MapEntry entry = new MapEntry();
            entry.Emotion = emotion;
            entry.Weight = Math.Min(weight, MaxWeight);
            entry.Comfort = comfort;
            Entries[guid] = entry;
            if (mSource == null) return;
            mOwners[guid] = mSource;
            ExtensionEntries++;
        }

        public static bool IsHex(string text)
        {
            return text != null && (text.StartsWith("0x") || text.StartsWith("0X") || text.IndexOf('=') >= 0);
        }

        // "0x1234", ou "NomDuMoodlet=0x1234" comme dans la colonne Hex des fichiers de moodlets.
        public static bool TryParseHex(string text, out ulong value)
        {
            value = 0;
            if (text == null) return false;
            string hex = text.Substring(text.IndexOf('=') + 1).Trim();
            if (hex.Length < 3 || hex.Length > 18 || hex[0] != '0' || (hex[1] != 'x' && hex[1] != 'X')) return false;
            ulong result = 0;
            for (int i = 2; i < hex.Length; i++)
            {
                char c = hex[i];
                int digit;
                if (c >= '0' && c <= '9') digit = c - '0';
                else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
                else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
                else return false;
                result = (result << 4) | (uint)digit;
            }
            value = result;
            return value != 0;
        }
    }
}
