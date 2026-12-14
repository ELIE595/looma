using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public enum LoomaLang { FR = 0, EN = 1, ES = 2 }

    /// <summary>
    /// Textes du prototype en français, anglais et espagnol.
    /// Pour le jeu complet, ces textes passeront dans Unity Localization (ou le serveur de contenu).
    /// </summary>
    public static class LoomaLoc
    {
        const string LanguagePreference = "LOOMA_Language";

        public static LoomaLang Current = Load();

        static LoomaLang Load()
        {
            if (!PlayerPrefs.HasKey(LanguagePreference)) return Detect();
            int language = PlayerPrefs.GetInt(LanguagePreference);
            return language >= 0 && language <= 2 ? (LoomaLang)language : Detect();
        }

        static LoomaLang Detect()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.French: return LoomaLang.FR;
                case SystemLanguage.Spanish: return LoomaLang.ES;
                case SystemLanguage.English: return LoomaLang.EN;
                default: return LoomaLang.FR;
            }
        }

        public static void Next() => Set((LoomaLang)(((int)Current + 1) % 3));

        static void Set(LoomaLang language)
        {
            Current = language;
            PlayerPrefs.SetInt(LanguagePreference, (int)language);
            PlayerPrefs.Save();
        }

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // FR, EN, ES
            { "world", new[] { "STONY", "STONY", "STONY" } },
            { "level", new[] { "01 — L'Entrée verdoyante", "01 — The Green Entrance", "01 — La entrada verde" } },
            { "home_eyebrow", new[] { "UN MONDE VIVANT À EXPLORER", "A LIVING WORLD TO EXPLORE", "UN MUNDO VIVO POR EXPLORAR" } },
            { "home_title", new[] { "L'eau a tant à raconter.", "Water has stories to tell.", "El agua tiene mucho que contar." } },
            { "home_body", new[] { "Entre dans un petit monde sauvage. Fais naître des ondes, suis le courant et rencontre les habitants du ruisseau.", "Step into a small wild world. Make ripples, follow the current and meet the creatures of the stream.", "Entra en un pequeño mundo salvaje. Crea ondas, sigue la corriente y conoce a quienes viven en el arroyo." } },
            { "home_play", new[] { "Explorer le ruisseau", "Explore the stream", "Explorar el arroyo" } },
            { "home_level", new[] { "TON PREMIER VOYAGE", "YOUR FIRST JOURNEY", "TU PRIMER VIAJE" } },
            { "home_collection", new[] { "Carnet du vivant", "Field journal", "Cuaderno naturalista" } },
            { "home_collection_hint", new[] { "6 espèces discrètes t'attendent", "6 quiet lives are waiting to be found", "6 pequeñas vidas esperan ser descubiertas" } },
            { "home_card_footer", new[] { "De petits gestes révèlent la vie du ruisseau.", "Gentle gestures reveal the life of the stream.", "Los gestos suaves revelan la vida del arroyo." } },
            { "home_gesture_hint", new[] { "Touche l'eau · explore à ton rythme", "Touch the water · explore at your pace", "Toca el agua · explora a tu ritmo" } },
            { "journal_button", new[] { "Carnet", "Journal", "Diario" } },
            { "journal_species_slot", new[] { "Espèce {0}", "Species {0}", "Especie {0}" } },
            { "journal_hidden", new[] { "Espèce à découvrir", "Species undiscovered", "Especie por descubrir" } },
            { "journal_prompt", new[] { "Touche les animaux pendant l'exploration pour révéler leurs fiches et compléter ton carnet.", "Tap creatures while exploring to reveal their notes and complete your journal.", "Toca a los animales mientras exploras para revelar sus fichas y completar tu cuaderno." } },
            { "journal_close", new[] { "Fermer", "Close", "Cerrar" } },
            { "audio_on", new[] { "SON · OUI", "SOUND · ON", "SONIDO · SÍ" } },
            { "audio_off", new[] { "SON · NON", "SOUND · OFF", "SONIDO · NO" } },
            { "species_count", new[] { "Espèces découvertes : {0} / {1}", "Species discovered: {0} / {1}", "Especies descubiertas: {0} / {1}" } },
            { "collection_progress", new[] { "CARNET  ·  {0} / {1}", "JOURNAL  ·  {0} / {1}", "CUADERNO  ·  {0} / {1}" } },
            { "hint_tap", new[] { "Touche l'eau pour faire des ondulations", "Tap the water to make ripples", "Toca el agua para hacer ondas" } },
            { "hint_long", new[] { "Garde le doigt appuyé pour créer une vague", "Hold your finger down to make a wave", "Mantén el dedo para crear una ola" } },
            { "hint_drag", new[] { "Fais glisser ton doigt pour créer un courant", "Slide your finger to make a current", "Desliza el dedo para crear una corriente" } },
            { "hint_animal", new[] { "Touche un animal pour le découvrir", "Tap an animal to discover it", "Toca un animal para descubrirlo" } },
            { "hint_camera", new[] { "Deux doigts : zoomer et déplacer la vue", "Two fingers: zoom and move the view", "Dos dedos: acercar y mover la vista" } },
            { "new_species", new[] { "Nouvelle espèce !", "New species!", "¡Nueva especie!" } },
            { "dismiss", new[] { "OK", "OK", "OK" } },
            { "complete_title", new[] { "Bravo !", "Well done!", "¡Bravo!" } },
            { "complete_body", new[] { "Tu as découvert toutes les espèces de The Green Entrance.", "You discovered every species in The Green Entrance.", "Descubriste todas las especies de The Green Entrance." } },
            { "replay", new[] { "Rejouer", "Play again", "Jugar otra vez" } },
            { "continue", new[] { "Continuer à explorer", "Keep exploring", "Seguir explorando" } },
            { "prototype", new[] { "Prototype — visuels provisoires", "Prototype — placeholder visuals", "Prototipo — visuales provisionales" } },

            { "sp_frog", new[] { "Grenouille verte", "Green frog", "Rana verde" } },
            { "sp_frog_fact", new[] { "Elle se cache sur les nénuphars et plonge au moindre remous.", "She hides on lily pads and dives at the slightest ripple.", "Se esconde en los nenúfares y se zambulle con la menor onda." } },
            { "sp_minnow", new[] { "Vairon", "Minnow", "Piscardo" } },
            { "sp_minnow_fact", new[] { "Petit poisson qui nage en groupe. Il est curieux quand l'eau est calme.", "A small fish that swims in groups. Curious when the water is calm.", "Pez pequeño que nada en grupo. Es curioso cuando el agua está tranquila." } },
            { "sp_trout", new[] { "Truite fario", "Brown trout", "Trucha común" } },
            { "sp_trout_fact", new[] { "Elle aime l'eau fraîche et claire, et monte gober les insectes en surface.", "She loves cool, clear water and rises to catch insects at the surface.", "Le gusta el agua fresca y clara, y sube a atrapar insectos en la superficie." } },
            { "sp_dragonfly", new[] { "Libellule", "Dragonfly", "Libélula" } },
            { "sp_dragonfly_fact", new[] { "Elle chasse au-dessus de l'eau et se pose sur les roseaux.", "She hunts above the water and rests on the reeds.", "Caza sobre el agua y se posa en los juncos." } },
            { "sp_butterfly", new[] { "Papillon", "Butterfly", "Mariposa" } },
            { "sp_butterfly_fact", new[] { "Il butine les fleurs de la rive et aide les plantes à se reproduire.", "It feeds on the flowers by the bank and helps plants grow new seeds.", "Liba las flores de la orilla y ayuda a las plantas a reproducirse." } },
            { "sp_snail", new[] { "Escargot", "Snail", "Caracol" } },
            { "sp_snail_fact", new[] { "Il avance doucement sur le bois mort et rentre dans sa coquille si on le touche.", "It crawls slowly on dead wood and hides in its shell when touched.", "Avanza despacio sobre la madera muerta y se esconde en su concha si lo tocas." } },
        };

        public static string Get(string key)
        {
            if (T.TryGetValue(key, out var arr)) return arr[(int)Current];
            return key;
        }

        public static string LangLabel => Current.ToString();
    }
}
