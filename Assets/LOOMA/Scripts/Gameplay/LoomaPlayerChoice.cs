using UnityEngine;

namespace Looma
{
    /// <summary>
    /// « Choisir avec qui on joue » (demande d'Elie, 15/12/2026). Le personnage choisi est l'avatar du joueur :
    /// il apparaît sur l'accueil et le profil, et c'est lui qui part en premier quand on demande « Va le chercher ! ».
    /// Au départ, on peut jouer avec Stony ou Dimerss (les deux guides) ; chaque niveau réussi débloque un personnage
    /// (ordre de la planche), ainsi que chaque personnage retrouvé (mission finie). Les autres restent visibles mais verrouillés : il faut d'abord les retrouver.
    /// Garde la même clé que l'ancien choix d'avatar du profil, pour ne rien perdre.
    /// </summary>
    public static class LoomaPlayerChoice
    {
        public const string Key = "looma_avatar";
        const string ChosenKey = "looma_choice_done";

        public static bool IsStarter(LoomaMissions.Character c) => c != null && (c.name == "Stony" || c.name == "Dimerss");

        /// <summary>Rang de déblocage (1 = premier niveau réussi), dans l'ordre de la planche, guides exclus ; 0 pour un guide.</summary>
        public static int UnlockLevel(LoomaMissions.Character c)
        {
            if (c == null || IsStarter(c)) return 0;
            int rank = 0;
            foreach (var x in LoomaMissions.All)
            {
                if (IsStarter(x)) continue;
                rank++;
                if (x == c) return rank;
            }
            return int.MaxValue;
        }

        /// <summary>Demande d'Elie (15/12/2026) : un personnage se débloque à chaque niveau réussi. Calculé depuis la
        /// sauvegarde, donc les joueurs qui ont déjà réussi des niveaux reçoivent tout de suite les avatars correspondants.
        /// Retrouver un personnage par sa mission le débloque aussi.</summary>
        public static bool CanPlay(LoomaMissions.Character c) => c != null &&
            (IsStarter(c) || UnlockLevel(c) <= LoomaProgress.CompletedLevels || LoomaMissions.IsComplete(c));

        /// <summary>Le joueur a déjà fait son choix au moins une fois (sinon JOUER ouvre d'abord l'écran de choix).</summary>
        public static bool HasChosen => PlayerPrefs.GetInt(ChosenKey, 0) == 1 || PlayerPrefs.HasKey(Key);

        /// <summary>Personnage choisi ; à défaut Stony (ou le premier jouable).</summary>
        public static LoomaMissions.Character Current
        {
            get
            {
                string id = PlayerPrefs.GetString(Key, "");
                LoomaMissions.Character fallback = null;
                foreach (var c in LoomaMissions.All)
                {
                    if (!CanPlay(c)) continue;
                    if (c.id == id) return c;
                    if (fallback == null || (c.name == "Stony" && fallback.name != "Stony")) fallback = c;
                }
                return fallback;
            }
        }

        public static void Choose(LoomaMissions.Character c)
        {
            if (!CanPlay(c)) return;
            PlayerPrefs.SetString(Key, c.id);
            PlayerPrefs.SetInt(ChosenKey, 1);
            PlayerPrefs.Save();
        }
    }
}
