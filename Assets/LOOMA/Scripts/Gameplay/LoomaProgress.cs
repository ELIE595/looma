using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Progression sauvegardée sur l'appareil (fichier JSON local) : niveaux réussis et leurs étoiles, espèces
    /// découvertes (pour le carnet), Éclats (monnaie du jeu).
    /// Règle : un niveau se débloque quand le précédent est réussi ; un univers quand le dernier niveau du précédent
    /// est réussi. Stony 01 est toujours ouvert.
    /// </summary>
    public static class LoomaProgress
    {
        public const int LevelsPerUniverse = 6;

        [Serializable] class LevelRecord { public string id; public int stars; public int shards; public List<string> found = new List<string>(); }
        [Serializable] class SaveData
        {
            public int version = 1;
            public int shards;
            public List<LevelRecord> levels = new List<LevelRecord>();
            public List<string> species = new List<string>();
            // Récompenses (v1.4) : médailles vendues (« id_niveau:palier »), zones cachées achetées, récompenses déjà annoncées
            public List<string> soldMedals = new List<string>();
            public List<string> hiddenZones = new List<string>();
            public List<string> seenRewards = new List<string>();
        }

        static SaveData _data;
        static string FilePath => Path.Combine(Application.persistentDataPath, "looma_progress.json");

        static SaveData Data
        {
            get
            {
                if (_data != null) return _data;
                try { if (File.Exists(FilePath)) _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
                catch (Exception e) { Debug.LogWarning("[LOOMA] Sauvegarde illisible, nouvelle partie : " + e.Message); }
                return _data ?? (_data = new SaveData());
            }
        }

        static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning("[LOOMA] Sauvegarde impossible : " + e.Message); }
        }

        public static int Shards => Data.shards;
        public static event Action Changed;

        static LevelRecord Record(string id, bool create)
        {
            foreach (var r in Data.levels) if (r.id == id) return r;
            if (!create) return null;
            var nr = new LevelRecord { id = id };
            Data.levels.Add(nr);
            return nr;
        }

        public static bool IsComplete(string universe, int number) => Record(LoomaLayout.IdFor(universe, number), false)?.stars > 0;
        public static int Stars(string universe, int number) => Record(LoomaLayout.IdFor(universe, number), false)?.stars ?? 0;
        public static bool HasSpecies(SpeciesId id) => Data.species.Contains(id.ToString());
        /// <summary>Meilleur score d'un niveau (Éclats de la meilleure partie), 0 s'il n'a jamais été réussi.</summary>
        public static int BestShards(string universe, int number) => Record(LoomaLayout.IdFor(universe, number), false)?.shards ?? 0;
        /// <summary>Total des étoiles gagnées dans tout le jeu (sert au niveau du joueur affiché sur l'accueil).</summary>
        /// <summary>Nombre de niveaux réussis (au moins une étoile).</summary>
        public static int CompletedLevels { get { int n = 0; foreach (var r in Data.levels) if (r.stars > 0) n++; return n; } }
        public static int TotalStars { get { int n = 0; foreach (var r in Data.levels) n += r.stars; return n; } }
        public static int SpeciesCount => Data.species.Count;

        public static bool IsUnlocked(string universe, int number)
        {
            if (number > LevelsPerUniverse) return LoomaRewards.IsZoneOpen(universe); // zone cachée : achetée avec des Éclats
            if (number > 1) return IsComplete(universe, number - 1);
            int u = Array.IndexOf(LoomaLayout.UniverseOrder, universe);
            if (u <= 0) return true; // Stony 01, ou univers inconnu (contenu de test)
            return IsComplete(LoomaLayout.UniverseOrder[u - 1], LevelsPerUniverse);
        }

        /// <summary>Le dernier niveau débloqué qui existe dans le jeu (pour renvoyer un lancement direct d'un niveau bloqué).</summary>
        public static LoomaLayout LastUnlocked()
        {
            LoomaLayout best = null;
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LevelsPerUniverse; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    if (!IsUnlocked(u, n)) return best ?? LoomaLayout.Load("stony", 1);
                    best = LoomaLayout.Load(u, n);
                }
            return best ?? LoomaLayout.Load("stony", 1);
        }

        /// <summary>
        /// Étoiles de fin de niveau (choix d'Elie : uniquement les découvertes, sans chrono).
        /// 1 = niveau réussi (toutes les espèces principales) ; 2 = au moins une espèce rare trouvée ; 3 = tout trouvé.
        /// Seule fonction à changer pour modifier la règle.
        /// </summary>
        public static int ComputeStars(int mainFound, int mainTotal, int rareFound, int rareTotal)
        {
            if (mainFound < mainTotal) return 0;
            if (rareTotal == 0) return 3;
            if (rareFound >= rareTotal) return 3;
            return rareFound > 0 ? 2 : 1;
        }

        /// <summary>Éclats gagnés pour un résultat de niveau (seule la meilleure partie compte : pas de farm).</summary>
        public static int ComputeShards(int mainFound, int rareFound, int stars) => mainFound * 10 + rareFound * 20 + stars * 15;

        /// <summary>Note une découverte dans le carnet (toutes parties confondues).</summary>
        public static void AddSpecies(SpeciesId id)
        {
            string s = id.ToString();
            if (Data.species.Contains(s)) return;
            Data.species.Add(s);
            Save();
            Changed?.Invoke();
        }

        /// <summary>Enregistre le résultat du niveau en cours ; renvoie les Éclats gagnés en plus du meilleur précédent.</summary>
        public static int RecordLevel(LoomaLayout layout, int stars, int mainFound, int rareFound, IEnumerable<SpeciesId> found)
        {
            var r = Record(layout.id, true);
            int shards = ComputeShards(mainFound, rareFound, stars);
            int gained = Mathf.Max(0, shards - r.shards);
            r.stars = Mathf.Max(r.stars, stars);
            r.shards = Mathf.Max(r.shards, shards);
            foreach (var f in found) if (!r.found.Contains(f.ToString())) r.found.Add(f.ToString());
            Data.shards += gained;
            Save();
            Changed?.Invoke();
            return gained;
        }

        /// <summary>Ajoute des Éclats gagnés en jouant (découvertes bonus sous l'eau).</summary>
        public static void AddShards(int amount)
        {
            if (amount <= 0) return;
            Data.shards += amount;
            Save();
            Changed?.Invoke();
        }

        /// <summary>Dépense des Éclats (zones cachées) ; faux si le solde ne suffit pas.</summary>
        public static bool SpendShards(int amount)
        {
            if (amount <= 0 || Data.shards < amount) return false;
            Data.shards -= amount;
            Save();
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ Récompenses (données brutes ; règles dans LoomaRewards)

        public static bool HasLevelRecord(string levelId) => Record(levelId, false)?.stars > 0;
        public static int StarsOf(string levelId) => Record(levelId, false)?.stars ?? 0;
        public static IEnumerable<string> CompletedLevelIds { get { foreach (var r in Data.levels) if (r.stars > 0) yield return r.id; } }

        public static bool Has(string list, string value) => List(list).Contains(value);
        public static IReadOnlyList<string> Items(string list) => List(list);

        /// <summary>Ajoute une valeur à une liste de récompenses et des Éclats en une seule sauvegarde.</summary>
        public static void AddItem(string list, string value, int shards = 0)
        {
            var l = List(list);
            if (!l.Contains(value)) l.Add(value);
            if (shards > 0) Data.shards += shards;
            Save();
            Changed?.Invoke();
        }

        static List<string> List(string name)
        {
            var d = Data;
            switch (name)
            {
                case "sold": return d.soldMedals ?? (d.soldMedals = new List<string>());
                case "zones": return d.hiddenZones ?? (d.hiddenZones = new List<string>());
                default: return d.seenRewards ?? (d.seenRewards = new List<string>());
            }
        }

        public static void ResetAll()
        {
            _data = new SaveData();
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { /* rien à effacer */ }
            Changed?.Invoke();
        }
    }
}
