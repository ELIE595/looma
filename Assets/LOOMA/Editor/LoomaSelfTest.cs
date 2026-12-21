using System.IO;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Vérifications automatiques de la progression (ligne de commande : -executeMethod Looma.EditorTools.LoomaSelfTest.Run).
    /// La sauvegarde du joueur est mise de côté puis remise à l'identique.
    /// </summary>
    public static class LoomaSelfTest
    {
        public static void Run()
        {
            string path = Path.Combine(Application.persistentDataPath, "looma_progress.json");
            string backup = File.Exists(path) ? File.ReadAllText(path) : null;
            int fails = 0;
            void Check(bool ok, string what) { if (!ok) fails++; Debug.Log((ok ? "[LOOMA] OK   " : "[LOOMA] ÉCHEC ") + what); }
            try
            {
                LoomaProgress.ResetAll();
                Check(LoomaProgress.IsUnlocked("stony", 1), "Stony 01 ouvert dès le départ");
                Check(!LoomaProgress.IsUnlocked("stony", 2), "Stony 02 bloqué au départ");
                Check(!LoomaProgress.IsUnlocked("dimerss", 1), "Dimerss bloqué au départ");
                Check(LoomaProgress.ComputeStars(3, 4, 0, 2) == 0, "étoiles : niveau pas fini = 0");
                Check(LoomaProgress.ComputeStars(4, 4, 0, 2) == 1, "étoiles : réussi sans rare = 1");
                Check(LoomaProgress.ComputeStars(4, 4, 1, 2) == 2, "étoiles : une rare = 2");
                Check(LoomaProgress.ComputeStars(4, 4, 2, 2) == 3, "étoiles : tout trouvé = 3");

                var l1 = LoomaLayout.Load("stony", 1);
                LoomaLayout.Current = l1;
                LoomaDiscovery.SetSpecies(l1.SpeciesIds, l1.RareIds);
                Check(LoomaDiscovery.RareTotal == 2, "Stony 01 : 2 espèces rares (rouge-gorge, hérisson) — trouvé " + LoomaDiscovery.RareTotal);
                bool completed = false;
                System.Action onC = () => completed = true;
                LoomaDiscovery.Completed += onC;
                LoomaDiscovery.Discover(SpeciesId.Robin);
                Check(!completed && LoomaDiscovery.RareCount == 1, "une espèce rare ne termine pas le niveau");
                foreach (var s in l1.SpeciesIds) LoomaDiscovery.Discover(s);
                LoomaDiscovery.Completed -= onC;
                Check(completed, "toutes les espèces principales : niveau réussi");
                Check(LoomaDiscovery.Stars == 2, "Stony 01 : 2 étoiles avec une rare — " + LoomaDiscovery.Stars);
                int gained = LoomaProgress.RecordLevel(l1, LoomaDiscovery.Stars, LoomaDiscovery.Count, LoomaDiscovery.RareCount, LoomaDiscovery.AllFound);
                Check(gained > 0 && LoomaProgress.Shards == gained, "Éclats gagnés : " + gained);
                Check(LoomaProgress.IsUnlocked("stony", 2), "Stony 02 débloqué après la réussite du 01");
                Check(!LoomaProgress.IsUnlocked("stony", 3), "Stony 03 toujours bloqué");
                int again = LoomaProgress.RecordLevel(l1, 2, LoomaDiscovery.Count, 1, LoomaDiscovery.AllFound);
                Check(again == 0, "rejouer pareil ne redonne pas d'Éclats");
                Check(LoomaProgress.HasSpecies(SpeciesId.Robin), "carnet : rouge-gorge noté");
                Check(LoomaProgress.LastUnlocked().id == "stony_02", "dernier niveau débloqué = stony_02 — " + LoomaProgress.LastUnlocked().id);
                Check(LoomaLayout.Load("stony", 4).ambient.Length > 5, "Stony 04 : faune d'ambiance dans les données");

                // Récompenses (v1.4) : médailles, vente, badges, zone cachée
                var med = LoomaRewards.MedalOf("stony", 1);
                Check(med.tier == LoomaRewards.Tier.Silver && !med.sold, "médaille : 2 étoiles = argent");
                int before = LoomaProgress.Shards;
                Check(LoomaRewards.Sell("stony", 1) == 40 && LoomaProgress.Shards == before + 40, "vendre l'argent rapporte 40 Éclats");
                Check(LoomaRewards.MedalOf("stony", 1).sold && LoomaRewards.Sell("stony", 1) == 0, "une médaille vendue ne se revend pas");
                Check(LoomaProgress.IsComplete("stony", 1) && LoomaProgress.Stars("stony", 1) == 2, "la vente garde les étoiles et le niveau");
                bool firstSale = false, firstSpecies = false;
                foreach (var bd in LoomaRewards.Badges()) { if (bd.id == "badge_first_sale") firstSale = bd.Earned; if (bd.id == "badge_first_species") firstSpecies = bd.Earned; }
                Check(firstSale && firstSpecies, "badges « Marchand » et « Premier regard » gagnés");
                Check(LoomaRewards.ZoneExists("stony") && !LoomaProgress.IsUnlocked("stony", LoomaRewards.ZoneNumber), "zone cachée de Stony : existe, fermée");
                Check(!LoomaRewards.CanBuyZone("stony"), "zone cachée pas achetable avant le niveau 06");
                for (int n = 2; n <= LoomaProgress.LevelsPerUniverse; n++) LoomaProgress.RecordLevel(LoomaLayout.Load("stony", n), 1, 1, 0, new SpeciesId[0]);
                LoomaProgress.AddShards(LoomaRewards.ZoneCost);
                int beforeZone = LoomaProgress.Shards;
                Check(LoomaRewards.BuyZone("stony") && LoomaProgress.Shards == beforeZone - LoomaRewards.ZoneCost, "achat de la zone cachée : " + LoomaRewards.ZoneCost + " Éclats");
                Check(LoomaProgress.IsUnlocked("stony", LoomaRewards.ZoneNumber) && !LoomaRewards.BuyZone("stony"), "zone ouverte, pas d'achat en double");
                bool explorer = false;
                foreach (var tr in LoomaRewards.Trophies()) if (tr.id == "trophy_explorer_stony") explorer = tr.Earned;
                Check(explorer, "trophée « Explorateur de Stony » après les 6 niveaux");
                foreach (var u in LoomaLayout.UniverseOrder)
                {
                    var z = LoomaLayout.Load(u, LoomaRewards.ZoneNumber);
                    var b3 = LoomaLayout.Load(u, 3);
                    Check(z.IsHiddenZone && z.DecorNumber == 3 && z.scene == b3.scene && string.IsNullOrEmpty(z.nextScene), "zone cachée " + u + " : scène " + z.scene);
                }

                // Textes des personnages en trois langues
                var lang = LoomaLoc.Current;
                foreach (var c in LoomaMissions.All)
                {
                    LoomaLoc.Current = LoomaLang.EN; string en = LoomaMissions.Riddle(c); int nEn = LoomaMissions.Steps(c).Length;
                    LoomaLoc.Current = LoomaLang.ES; string es = LoomaMissions.Riddle(c);
                    LoomaLoc.Current = LoomaLang.FR; string fr = LoomaMissions.Riddle(c);
                    Check(en != fr && es != fr && es != en && nEn == c.quest.steps_fr.Length, "énigme de " + c.name + " en FR / EN / ES");
                }
                LoomaLoc.Current = lang;
            }
            finally
            {
                LoomaProgress.ResetAll();
                if (backup != null) File.WriteAllText(path, backup);
            }
            Debug.Log(fails == 0 ? "[LOOMA] Vérifications : tout est bon." : $"[LOOMA] Vérifications : {fails} échec(s).");
        }
    }
}
