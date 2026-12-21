using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Missions des personnages (première version). Les personnages, leurs pouvoirs et leurs quêtes viennent du fichier
    /// Resources/Characters/looma_characters.json : sans ce fichier, il n'y a pas de mission. Textes en FR / EN / ES (v1.1 du fichier).
    /// Les étapes « Découvrir … » sont reliées automatiquement aux espèces du carnet et se cochent toutes seules ;
    /// les autres étapes (rythmes, mélodies, appuis longs…) sont affichées « à venir » tant que leur mécanique n'existe pas.
    /// </summary>
    public static class LoomaMissions
    {
        [Serializable] public class Power { public string name, effect, name_en, effect_en, name_es, effect_es; }
        [Serializable] public class Quest
        {
            public string riddle_fr, riddle_en, riddle_es; public string[] steps_fr, steps_en, steps_es;
            public int difficulty; public string difficulty_label; public int base_points;
        }
        [Serializable] public class Character
        {
            public string id, code, name, universe, universe_name, accent_color, portrait, personality_fr, personality_en, personality_es,
                companion_species, companion_en, companion_es, approval_status;
            public Power helper_power; public Quest quest;
        }
        [Serializable] class File { public string version; public Character[] characters; }

        public class Step { public string text; public SpeciesId? species; }

        static Character[] _all;
        static readonly Dictionary<string, Step[]> _steps = new Dictionary<string, Step[]>();
        static Dictionary<string, SpeciesId> _byFrName;

        /// <summary>Codes d'univers du fichier des personnages → identifiants des niveaux.</summary>
        static readonly Dictionary<string, string> UniverseIds = new Dictionary<string, string>
        {
            { "stony", "stony" }, { "dimerss", "dimerss" }, { "jungle", "wild_jungle" }, { "coral", "coral_kingdom" },
            { "frozen", "frozen_highlands" }, { "mangrove", "mangrove_world" }, { "amber", "amberfen" }, { "moon", "moonlit_lake" },
            { "deep", "deep_blue" }, { "forgotten", "forgotten_waters" }, { "sky", "skyfall_springs" }, { "all", "all" },
        };

        public static bool Available => All.Length > 0;

        public static Character[] All
        {
            get
            {
                if (_all != null) return _all;
                var ta = Resources.Load<TextAsset>("Characters/looma_characters");
                try { _all = ta != null ? JsonUtility.FromJson<File>(ta.text).characters ?? new Character[0] : new Character[0]; }
                catch (Exception e) { Debug.LogWarning("[LOOMA] Personnages illisibles : " + e.Message); _all = new Character[0]; }
                return _all;
            }
        }

        public static string UniverseOf(Character c) => UniverseIds.TryGetValue(c.universe ?? "", out var u) ? u : c.universe;

        public static List<Character> ForUniverse(string universe)
        {
            var list = new List<Character>();
            foreach (var c in All) if (UniverseOf(c) == universe) list.Add(c);
            return list;
        }

        // ------------------------------------------------------------------ Textes dans la langue du joueur (FR / EN / ES)
        // Le français reste la référence : si une traduction manque, on affiche le français.

        static string Pick(string fr, string en, string es)
        {
            string t = LoomaLoc.Current == LoomaLang.EN ? en : LoomaLoc.Current == LoomaLang.ES ? es : fr;
            return string.IsNullOrEmpty(t) ? fr : t;
        }

        public static string Riddle(Character c) => c.quest == null ? null : Pick(c.quest.riddle_fr, c.quest.riddle_en, c.quest.riddle_es);
        public static string Personality(Character c) => Pick(c.personality_fr, c.personality_en, c.personality_es);
        public static string Companion(Character c) => Pick(c.companion_species, c.companion_en, c.companion_es);
        public static string PowerName(Character c) => c.helper_power == null ? null : Pick(c.helper_power.name, c.helper_power.name_en, c.helper_power.name_es);
        public static string PowerEffect(Character c) => c.helper_power == null ? null : Pick(c.helper_power.effect, c.helper_power.effect_en, c.helper_power.effect_es);

        /// <summary>Étapes de la mission. Le lien avec les espèces se fait toujours sur le texte français ; le texte affiché suit la langue.</summary>
        public static Step[] Steps(Character c)
        {
            string key = c.id + "|" + LoomaLoc.Current;
            if (_steps.TryGetValue(key, out var s)) return s;
            var src = c.quest?.steps_fr ?? new string[0];
            var shown = LoomaLoc.Current == LoomaLang.EN ? c.quest?.steps_en : LoomaLoc.Current == LoomaLang.ES ? c.quest?.steps_es : null;
            s = new Step[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string text = shown != null && i < shown.Length && !string.IsNullOrEmpty(shown[i]) ? shown[i] : src[i];
                s[i] = new Step { text = text, species = MatchSpecies(src[i]) };
            }
            return _steps[key] = s;
        }

        public static bool IsDone(Step s) => s.species.HasValue && LoomaProgress.HasSpecies(s.species.Value);

        public static int DoneCount(Character c) { int n = 0; foreach (var s in Steps(c)) if (IsDone(s)) n++; return n; }

        /// <summary>Une mission est finie quand toutes ses étapes sont cochées (les étapes « à venir » l'en empêchent pour l'instant).</summary>
        public static bool IsComplete(Character c) => Steps(c).Length > 0 && DoneCount(c) == Steps(c).Length;

        // ------------------------------------------------------------------ Lien étape → espèce

        static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int p = s.IndexOf('('); if (p >= 0) s = s.Substring(0, p);
            var d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in d) if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch == '\'' || ch == '’' || ch == '-' ? ' ' : ch);
            return sb.ToString().Trim();
        }

        static SpeciesId? MatchSpecies(string step)
        {
            string t = Norm(step);
            if (!t.StartsWith("decouvrir ")) return null;
            t = t.Substring(10).Trim();
            foreach (var art in new[] { "le ", "la ", "les ", "l ", "un ", "une " }) if (t.StartsWith(art)) { t = t.Substring(art.Length); break; }
            foreach (var cut in new[] { " dans ", " en train ", " au ", " sous ", " et " }) { int i = t.IndexOf(cut); if (i > 0) t = t.Substring(0, i); }
            t = t.Trim();
            if (_byFrName == null)
            {
                _byFrName = new Dictionary<string, SpeciesId>();
                foreach (SpeciesId id in Enum.GetValues(typeof(SpeciesId)))
                {
                    var info = LoomaDiscovery.Info(id);
                    if (info.id != id) continue;
                    var fr = Norm(LoomaLoc.GetFr(info.key));
                    if (fr.Length > 0 && !_byFrName.ContainsKey(fr)) _byFrName[fr] = id;
                }
            }
            if (_byFrName.TryGetValue(t, out var exact)) return exact;
            // Nom du carnet plus précis (« Salamandre géante du Japon ») ou plus court (« Toucan toco ») que celui de l'étape.
            SpeciesId? best = null; int bestLen = int.MaxValue;
            foreach (var kv in _byFrName)
            {
                bool ok = kv.Key.StartsWith(t + " ") || t.StartsWith(kv.Key + " ");
                if (ok && Mathf.Abs(kv.Key.Length - t.Length) < bestLen) { best = kv.Value; bestLen = Mathf.Abs(kv.Key.Length - t.Length); }
            }
            return best;
        }
    }
}
