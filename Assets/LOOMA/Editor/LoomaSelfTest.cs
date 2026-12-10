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
