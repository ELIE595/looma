using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Récompenses de LOOMA (v1.4) : médailles, trophées, badges, vente de médailles et zones cachées.
    /// Tout est calculé depuis la progression (LoomaProgress) : rien à recalculer après une mise à jour, et une
    /// sauvegarde ancienne reçoit tout de suite les récompenses déjà méritées. Seuls trois faits sont enregistrés :
    /// médailles vendues, zones cachées achetées, récompenses déjà annoncées au joueur.
    ///
    /// Règles (provisoires, à valider par Elie ; ce fichier est le seul à changer pour les modifier) :
    /// - Médaille d'un niveau = ses étoiles (choix d'Elie : uniquement les découvertes, sans chrono).
    ///   1 étoile = bronze, 2 = argent, 3 = or. Une seule médaille par niveau : la meilleure.
    /// - Vendre une médaille rapporte des Éclats (bronze 20, argent 40, or 80). Les étoiles et le niveau restent acquis ;
    ///   seule la médaille quitte la vitrine. Si le joueur fait mieux ensuite, il gagne la médaille du palier supérieur.
    /// - Trophées : par univers « Explorateur » (6 niveaux réussis) et « Maître » (18 étoiles), plus « Gardien de LOOMA »
    ///   (tous les niveaux). Un trophée ne se vend pas.
    /// - Badges : jalons de collection (espèces, niveaux, personnages, vente, zone cachée).
    /// - Zone cachée : une par univers, achetable quand le niveau 06 de l'univers est réussi. C'est le niveau 07 de l'univers
    ///   (Resources/LoomaLevels/&lt;univers&gt;_07.json), joué sur la scène d'un niveau existant.
    /// Le jeu reste gratuit : les Éclats se gagnent uniquement en jouant.
    /// </summary>
    public static class LoomaRewards
    {
        public enum Tier { None = 0, Bronze = 1, Silver = 2, Gold = 3 }

        public const int ZoneCost = 250;
        public const int ZoneNumber = LoomaProgress.LevelsPerUniverse + 1;

        public static int SellPrice(Tier t) => t == Tier.Gold ? 80 : t == Tier.Silver ? 40 : t == Tier.Bronze ? 20 : 0;

        static string Tx(string fr, string en, string es) => LoomaLoc.Current == LoomaLang.EN ? en : LoomaLoc.Current == LoomaLang.ES ? es : fr;

        public static string TierName(Tier t) => t == Tier.Gold ? Tx("Or", "Gold", "Oro") : t == Tier.Silver ? Tx("Argent", "Silver", "Plata") : Tx("Bronze", "Bronze", "Bronce");
        public static Color TierColor(Tier t) => t == Tier.Gold ? new Color(1f, 0.82f, 0.32f) : t == Tier.Silver ? new Color(0.82f, 0.88f, 0.94f) : new Color(0.86f, 0.56f, 0.32f);

        // ------------------------------------------------------------------ Médailles

        public struct Medal { public string levelId, universe; public int number; public Tier tier; public bool sold; }

        static Tier TierFor(int stars) => (Tier)Mathf.Clamp(stars, 0, 3);

        static int SoldTier(string levelId)
        {
            int best = 0;
            foreach (var s in LoomaProgress.Items("sold"))
            {
                int c = s.LastIndexOf(':');
                if (c > 0 && s.Substring(0, c) == levelId && int.TryParse(s.Substring(c + 1), out int t)) best = Mathf.Max(best, t);
            }
            return best;
        }

        /// <summary>Médaille d'un niveau (tier None s'il n'est pas réussi). sold = déjà vendue et pas encore regagnée plus haut.</summary>
        public static Medal MedalOf(string universe, int number)
        {
            string id = LoomaLayout.IdFor(universe, number);
            var t = TierFor(LoomaProgress.StarsOf(id));
            return new Medal { levelId = id, universe = universe, number = number, tier = t, sold = t != Tier.None && SoldTier(id) >= (int)t };
        }

        /// <summary>Toutes les médailles gagnées (vendues comprises, pour les afficher grisées), dans l'ordre du jeu.</summary>
        public static List<Medal> AllMedals()
        {
            var list = new List<Medal>();
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= ZoneNumber; n++)
                {
                    var m = MedalOf(u, n);
                    if (m.tier != Tier.None) list.Add(m);
                }
            return list;
        }

        public static int MedalCount(bool includeSold = false) { int n = 0; foreach (var m in AllMedals()) if (includeSold || !m.sold) n++; return n; }

        /// <summary>Vend la médaille d'un niveau ; renvoie les Éclats gagnés (0 si rien à vendre).</summary>
        public static int Sell(string universe, int number)
        {
            var m = MedalOf(universe, number);
            if (m.tier == Tier.None || m.sold) return 0;
            int price = SellPrice(m.tier);
            LoomaProgress.AddItem("sold", m.levelId + ":" + (int)m.tier, price);
            LoomaAudio.Reward();
            return price;
        }

        public static bool HasSoldAny => LoomaProgress.Items("sold").Count > 0;

        // ------------------------------------------------------------------ Zones cachées

        public static bool ZoneExists(string universe) => LoomaLayout.Exists(universe, ZoneNumber);
        public static bool IsZoneOpen(string universe) => LoomaProgress.Has("zones", universe);
        /// <summary>La zone peut être achetée : elle existe, le niveau 06 de l'univers est réussi, elle n'est pas déjà ouverte.</summary>
        public static bool CanBuyZone(string universe) => ZoneExists(universe) && !IsZoneOpen(universe) && LoomaProgress.IsComplete(universe, LoomaProgress.LevelsPerUniverse);
        public static bool CanAffordZone => LoomaProgress.Shards >= ZoneCost;

        public static bool BuyZone(string universe)
        {
            if (!CanBuyZone(universe) || !LoomaProgress.SpendShards(ZoneCost)) return false;
            LoomaProgress.AddItem("zones", universe);
            LoomaAudio.Medal();
            return true;
        }

        public static int ZonesOpen => LoomaProgress.Items("zones").Count;

        // ------------------------------------------------------------------ Trophées et badges

        public enum Kind { Trophy, Badge }

        public class Reward
        {
            public string id;
            public Kind kind;
            public string title, desc;
            public int have, need;
            public bool Earned => have >= need;
            public float Ratio => need <= 0 ? 1f : Mathf.Clamp01(have / (float)need);
        }

        static readonly Dictionary<string, string> _universeNames = new Dictionary<string, string>();
        static LoomaLang _namesLang = (LoomaLang)(-1);

        static string UniverseName(string u)
        {
            if (_namesLang != LoomaLoc.Current) { _universeNames.Clear(); _namesLang = LoomaLoc.Current; }
            if (_universeNames.TryGetValue(u, out var n)) return n;
            n = LoomaLayout.Exists(u, 1) ? LoomaLayout.Load(u, 1).UniverseName : u;
            return _universeNames[u] = n;
        }

        public static List<Reward> Trophies()
        {
            var list = new List<Reward>();
            int allDone = 0, allTotal = 0;
            foreach (var u in LoomaLayout.UniverseOrder)
            {
                int done = 0, stars = 0, total = 0;
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    total++;
                    if (LoomaProgress.IsComplete(u, n)) done++;
                    stars += LoomaProgress.Stars(u, n);
                }
                if (total == 0) continue;
                allDone += done; allTotal += total;
                string name = UniverseName(u);
                list.Add(new Reward
                {
                    id = "trophy_explorer_" + u, kind = Kind.Trophy, have = done, need = total,
                    title = Tx("Explorateur de ", "Explorer of ", "Explorador de ") + name,
                    desc = Tx("Réussir les " + total + " niveaux de " + name + ".", "Complete all " + total + " levels of " + name + ".", "Superar los " + total + " niveles de " + name + "."),
                });
                list.Add(new Reward
                {
                    id = "trophy_master_" + u, kind = Kind.Trophy, have = stars, need = total * 3,
                    title = Tx("Maître de ", "Master of ", "Maestro de ") + name,
                    desc = Tx("Toutes les étoiles de " + name + ".", "Every star in " + name + ".", "Todas las estrellas de " + name + "."),
                });
            }
            list.Add(new Reward
            {
                id = "trophy_guardian", kind = Kind.Trophy, have = allDone, need = Mathf.Max(1, allTotal),
                title = Tx("Gardien de LOOMA", "Guardian of LOOMA", "Guardián de LOOMA"),
                desc = Tx("Réussir tous les niveaux des 11 univers.", "Complete every level in all 11 universes.", "Superar todos los niveles de los 11 universos."),
            });
            return list;
        }

        public static List<Reward> Badges()
        {
            int species = LoomaProgress.SpeciesCount, levels = LoomaProgress.CompletedLevels, perfect = 0, universes = 0, friends = 0;
            foreach (var id in LoomaProgress.CompletedLevelIds) if (LoomaProgress.StarsOf(id) >= 3) perfect++;
            foreach (var u in LoomaLayout.UniverseOrder) if (LoomaProgress.IsComplete(u, 1)) universes++;
            foreach (var c in LoomaMissions.All) if (LoomaPlayerChoice.CanPlay(c) && !LoomaPlayerChoice.IsStarter(c)) friends++;
            var list = new List<Reward>();
            void Add(string id, int have, int need, string fr, string en, string es, string dfr, string den, string des) =>
                list.Add(new Reward { id = id, kind = Kind.Badge, have = have, need = need, title = Tx(fr, en, es), desc = Tx(dfr, den, des) });

            Add("badge_first_species", species, 1, "Premier regard", "First glance", "Primera mirada", "Découvrir une première espèce.", "Discover your first species.", "Descubrir una primera especie.");
            Add("badge_species_10", species, 10, "Petit naturaliste", "Young naturalist", "Pequeño naturalista", "Découvrir 10 espèces.", "Discover 10 species.", "Descubrir 10 especies.");
            Add("badge_species_25", species, 25, "Naturaliste", "Naturalist", "Naturalista", "Découvrir 25 espèces.", "Discover 25 species.", "Descubrir 25 especies.");
            Add("badge_species_50", species, 50, "Grand naturaliste", "Great naturalist", "Gran naturalista", "Découvrir 50 espèces.", "Discover 50 species.", "Descubrir 50 especies.");
            Add("badge_species_100", species, 100, "Mémoire vivante", "Living memory", "Memoria viva", "Découvrir 100 espèces.", "Discover 100 species.", "Descubrir 100 especies.");
            Add("badge_levels_10", levels, 10, "En chemin", "On the way", "En camino", "Réussir 10 niveaux.", "Complete 10 levels.", "Superar 10 niveles.");
            Add("badge_levels_33", levels, 33, "Voyageur", "Traveller", "Viajero", "Réussir 33 niveaux.", "Complete 33 levels.", "Superar 33 niveles.");
            Add("badge_perfect_10", perfect, 10, "Œil de lynx", "Eagle eye", "Ojo de lince", "Obtenir 3 étoiles dans 10 niveaux.", "Get 3 stars in 10 levels.", "Conseguir 3 estrellas en 10 niveles.");
            Add("badge_universes", universes, LoomaLayout.UniverseOrder.Length, "Tour du monde", "World tour", "Vuelta al mundo", "Réussir un niveau dans chaque univers.", "Complete a level in every universe.", "Superar un nivel en cada universo.");
            Add("badge_friends_5", friends, 5, "Bonne équipe", "Good team", "Buen equipo", "Débloquer 5 personnages.", "Unlock 5 characters.", "Desbloquear 5 personajes.");
            Add("badge_friends_all", friends, Mathf.Max(1, LoomaMissions.All.Length - 2), "Tous réunis", "All together", "Todos juntos", "Débloquer tous les personnages.", "Unlock every character.", "Desbloquear todos los personajes.");
            Add("badge_first_sale", HasSoldAny ? 1 : 0, 1, "Marchand", "Trader", "Comerciante", "Vendre une médaille.", "Sell a medal.", "Vender una medalla.");
            Add("badge_hidden_zone", ZonesOpen, 1, "Passage secret", "Secret passage", "Pasaje secreto", "Ouvrir une zone cachée.", "Open a hidden area.", "Abrir una zona oculta.");
            return list;
        }

        // ------------------------------------------------------------------ Nouveautés (pastille « nouveau » et annonce)

        static IEnumerable<string> EarnedIds()
        {
            foreach (var m in AllMedals()) yield return "medal_" + m.levelId + "_" + (int)m.tier;
            foreach (var r in Trophies()) if (r.Earned) yield return r.id;
            foreach (var r in Badges()) if (r.Earned) yield return r.id;
        }

        /// <summary>Nombre de récompenses gagnées que le joueur n'a pas encore vues.</summary>
        public static int UnseenCount()
        {
            int n = 0;
            foreach (var id in EarnedIds()) if (!LoomaProgress.Has("seen", id)) n++;
            return n;
        }

        public static bool IsNew(string id) => !LoomaProgress.Has("seen", id);
        public static string MedalKey(Medal m) => "medal_" + m.levelId + "_" + (int)m.tier;

        /// <summary>Le joueur a ouvert la vitrine : tout ce qui est gagné est désormais « vu ».</summary>
        public static void MarkAllSeen()
        {
            var add = new List<string>();
            foreach (var id in EarnedIds()) if (!LoomaProgress.Has("seen", id)) add.Add(id);
            foreach (var id in add) LoomaProgress.AddItem("seen", id);
        }
    }
}
