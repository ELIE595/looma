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
        public static LoomaLang Current = Detect();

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

        public static void Next() => Current = (LoomaLang)(((int)Current + 1) % 3);

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // FR, EN, ES
            { "world", new[] { "STONY", "STONY", "STONY" } },
            { "level", new[] { "01 — The Green Entrance", "01 — The Green Entrance", "01 — The Green Entrance" } },
            { "species_count", new[] { "Espèces découvertes : {0} / {1}", "Species discovered: {0} / {1}", "Especies descubiertas: {0} / {1}" } },
            { "hint_tap", new[] { "Touche l'eau pour faire des ondulations", "Tap the water to make ripples", "Toca el agua para hacer ondas" } },
            { "hint_long", new[] { "Garde le doigt appuyé pour créer une vague", "Hold your finger down to make a wave", "Mantén el dedo para crear una ola" } },
            { "hint_drag", new[] { "Fais glisser ton doigt pour créer un courant", "Slide your finger to make a current", "Desliza el dedo para crear una corriente" } },
            { "hint_animal", new[] { "Touche un animal pour le découvrir", "Tap an animal to discover it", "Toca un animal para descubrirlo" } },
            { "hint_camera", new[] { "Deux doigts : zoomer et déplacer la vue", "Two fingers: zoom and move the view", "Dos dedos: acercar y mover la vista" } },
            { "new_species", new[] { "Nouvelle espèce !", "New species!", "¡Nueva especie!" } },
            { "discoveries_count", new[] { "Découvertes {0}/{1}", "Discoveries {0}/{1}", "Descubrimientos {0}/{1}" } },
            { "rare_count", new[] { "Rares {0}/{1}", "Rare {0}/{1}", "Raras {0}/{1}" } },
            { "tasks", new[] { "Tâches", "Tasks", "Tareas" } },
            { "task_find", new[] { "Trouver : {0}", "Find: {0}", "Encontrar: {0}" } },
            { "rare_unknown", new[] { "Espèce rare cachée…", "Hidden rare species…", "Especie rara escondida…" } },
            { "rare_label", new[] { "Espèce rare !", "Rare species!", "¡Especie rara!" } },
            { "shards_gain", new[] { "+{0} Éclats   ·   total {1}", "+{0} Shards   ·   total {1}", "+{0} Destellos   ·   total {1}" } },
            { "stars_hint", new[] { "Trouve les espèces rares pour gagner plus d'étoiles.", "Find the rare species to earn more stars.", "Encuentra las especies raras para ganar más estrellas." } },
            { "sp_tree_frog", new[] { "Rainette du Japon", "Japanese tree frog", "Ranita arborícola japonesa" } },
            { "sp_tree_frog_fact", new[] { "Minuscule et vert vif, elle chante perchée sur les feuilles près de l'eau.", "Tiny and bright green, she sings perched on leaves near the water.", "Diminuta y verde vivo, canta posada en las hojas junto al agua." } },
            { "sp_red_dragonfly", new[] { "Libellule rouge", "Red dragonfly", "Libélula roja" } },
            { "sp_red_dragonfly_fact", new[] { "Symbole de l'automne au Japon, elle se pose sur la pointe des roseaux.", "A symbol of autumn in Japan, she lands on the tips of reeds.", "Símbolo del otoño en Japón, se posa en la punta de los juncos." } },
            { "sp_bush_warbler", new[] { "Bouscarle chanteuse", "Japanese bush warbler", "Ruiseñor japonés" } },
            { "sp_bush_warbler_fact", new[] { "On l'entend plus qu'on ne la voit : son chant annonce le printemps.", "You hear her more than you see her: her song announces spring.", "Se la oye más que se la ve: su canto anuncia la primavera." } },
            { "sp_varied_tit", new[] { "Mésange variée", "Varied tit", "Carbonero variado" } },
            { "sp_varied_tit_fact", new[] { "Curieuse, elle vient chercher des graines tout près des visiteurs.", "Curious, she comes to look for seeds close to visitors.", "Curioso, viene a buscar semillas muy cerca de los visitantes." } },
            { "sp_koi", new[] { "Carpe koï", "Koi carp", "Carpa koi" } },
            { "sp_koi_fact", new[] { "Sélectionnée depuis des siècles, elle glisse lentement sous le pont rouge.", "Bred for centuries, she glides slowly under the red bridge.", "Criada durante siglos, se desliza despacio bajo el puente rojo." } },
            { "sp_mandarin_duck", new[] { "Canard mandarin", "Mandarin duck", "Pato mandarín" } },
            { "sp_mandarin_duck_fact", new[] { "Le mâle porte des plumes orange en forme de voiles sur le dos.", "The male wears orange sail-shaped feathers on his back.", "El macho lleva plumas naranjas en forma de velas en la espalda." } },
            { "sp_sawagani", new[] { "Crabe sawagani", "Japanese freshwater crab", "Cangrejo sawagani" } },
            { "sp_sawagani_fact", new[] { "Ce petit crabe d'eau douce vit toute sa vie dans les ruisseaux clairs.", "This small freshwater crab spends its whole life in clear streams.", "Este pequeño cangrejo de agua dulce vive toda su vida en arroyos claros." } },
            { "sp_swallow", new[] { "Hirondelle rustique", "Barn swallow", "Golondrina común" } },
            { "sp_swallow_fact", new[] { "Elle rase l'eau en vol pour attraper les moucherons.", "She skims the water in flight to catch midges.", "Roza el agua en vuelo para atrapar mosquitos." } },
            { "sp_pond_turtle", new[] { "Tortue des marais japonaise", "Japanese pond turtle", "Galápago japonés" } },
            { "sp_pond_turtle_fact", new[] { "Elle ne vit qu'au Japon et se chauffe sur les feuilles de lotus.", "She lives only in Japan and basks on lotus leaves.", "Solo vive en Japón y toma el sol sobre las hojas de loto." } },
            { "sp_little_egret", new[] { "Aigrette garzette", "Little egret", "Garceta común" } },
            { "sp_little_egret_fact", new[] { "Toute blanche, elle remue l'eau avec ses pieds jaunes pour faire sortir les poissons.", "All white, she stirs the water with her yellow feet to flush out fish.", "Toda blanca, remueve el agua con sus patas amarillas para hacer salir a los peces." } },
            { "sp_loach", new[] { "Loche d'étang", "Pond loach", "Locha" } },
            { "sp_loach_fact", new[] { "Elle fouille la vase avec ses barbillons et sent venir la pluie.", "She searches the mud with her barbels and senses the rain coming.", "Rebusca en el fango con sus barbillas y presiente la lluvia." } },
            { "sp_giant_salamander", new[] { "Salamandre géante du Japon", "Japanese giant salamander", "Salamandra gigante japonesa" } },
            { "sp_giant_salamander_fact", new[] { "Elle peut dépasser un mètre et vivre plus de cinquante ans au fond des torrents.", "She can exceed one metre and live over fifty years at the bottom of torrents.", "Puede superar un metro y vivir más de cincuenta años en el fondo de los torrentes." } },
            { "sp_ayu", new[] { "Ayu", "Sweetfish (ayu)", "Ayu" } },
            { "sp_ayu_fact", new[] { "Ce poisson argenté remonte les rivières et sent… la pastèque !", "This silvery fish swims up rivers and smells of… watermelon!", "Este pez plateado remonta los ríos y huele a… ¡sandía!" } },
            { "sp_jp_squirrel", new[] { "Écureuil du Japon", "Japanese squirrel", "Ardilla japonesa" } },
            { "sp_jp_squirrel_fact", new[] { "Il ouvre les noix en deux d'un coup de dents précis.", "He splits walnuts in two with one precise bite.", "Abre las nueces en dos de un mordisco preciso." } },
            { "sp_higurashi", new[] { "Cigale higurashi", "Evening cicada (higurashi)", "Cigarra higurashi" } },
            { "sp_higurashi_fact", new[] { "Son chant « kana-kana » résonne au crépuscule dans les forêts.", "Its 'kana-kana' song echoes at dusk in the forests.", "Su canto «kana-kana» resuena al anochecer en los bosques." } },
            { "sp_genji_firefly", new[] { "Luciole du Genji", "Genji firefly", "Luciérnaga Genji" } },
            { "sp_genji_firefly_fact", new[] { "Elles clignotent toutes ensemble au-dessus des ruisseaux, les soirs d'été.", "They blink all together above the streams on summer evenings.", "Parpadean todas a la vez sobre los arroyos en las noches de verano." } },
            { "sp_dipper", new[] { "Cincle de Pallas", "Brown dipper", "Mirlo acuático pardo" } },
            { "sp_dipper_fact", new[] { "Il marche sous l'eau, au fond du torrent, pour chasser les larves.", "He walks underwater, on the torrent bed, to hunt larvae.", "Camina bajo el agua, en el fondo del torrente, para cazar larvas." } },
            { "sp_kajika_frog", new[] { "Grenouille kajika", "Kajika frog", "Rana kajika" } },
            { "sp_kajika_frog_fact", new[] { "Son chant clair, comme un oiseau, se mêle au bruit de la cascade.", "Its clear, bird-like song blends with the sound of the waterfall.", "Su canto claro, como de pájaro, se mezcla con el ruido de la cascada." } },
            { "sp_scops_owl", new[] { "Petit-duc oriental", "Oriental scops owl", "Autillo oriental" } },
            { "sp_scops_owl_fact", new[] { "Caché contre un tronc, il ressemble à un morceau d'écorce.", "Hidden against a trunk, he looks like a piece of bark.", "Escondido contra un tronco, parece un trozo de corteza." } },
            { "sp_crane", new[] { "Grue du Japon", "Red-crowned crane", "Grulla de Manchuria" } },
            { "sp_crane_fact", new[] { "Symbole de longue vie, elle danse en couple dans la neige.", "A symbol of long life, she dances in pairs in the snow.", "Símbolo de larga vida, baila en pareja en la nieve." } },
            { "sp_mejiro", new[] { "Zostérops du Japon (mejiro)", "Warbling white-eye (mejiro)", "Anteojitos japonés (mejiro)" } },
            { "sp_mejiro_fact", new[] { "Vert tendre avec un cercle blanc autour de l'œil, il boit le nectar des fleurs de cerisier.", "Soft green with a white ring around the eye, he drinks cherry-blossom nectar.", "Verde suave con un anillo blanco alrededor del ojo, bebe el néctar de las flores de cerezo." } },
            { "sp_jp_hare", new[] { "Lièvre du Japon", "Japanese hare", "Liebre japonesa" } },
            { "sp_jp_hare_fact", new[] { "Ses oreilles bougent sans cesse pour écouter le moindre bruit.", "His ears move constantly to hear the slightest sound.", "Sus orejas se mueven sin parar para oír el menor ruido." } },
            { "sp_green_pheasant", new[] { "Faisan versicolore", "Green pheasant", "Faisán verde" } },
            { "sp_green_pheasant_fact", new[] { "Oiseau national du Japon, le mâle brille de reflets verts et bleus.", "Japan's national bird, the male shines with green and blue reflections.", "Ave nacional de Japón, el macho brilla con reflejos verdes y azules." } },
            { "sp_crystal_fish", new[] { "Poisson de cristal", "Crystal fish", "Pez de cristal" } },
            { "sp_crystal_fish_fact", new[] { "Espèce imaginaire de LOOMA : il n'apparaît que lorsque trois cristaux brillent.", "An imaginary LOOMA species: it only appears when three crystals shine.", "Especie imaginaria de LOOMA: solo aparece cuando brillan tres cristales." } },
            { "sp_grass_snake", new[] { "Couleuvre à collier", "Grass snake", "Culebra de collar" } },
            { "sp_grass_snake_fact", new[] { "Inoffensive, elle nage en ondulant à la surface du bassin.", "Harmless, she swims in waves across the pool's surface.", "Inofensiva, nada ondulando en la superficie del estanque." } },
            { "sp_wall_lizard", new[] { "Lézard des murailles", "Wall lizard", "Lagartija roquera" } },
            { "sp_wall_lizard_fact", new[] { "Il se chauffe au soleil sur les pierres près de la cascade.", "He warms up in the sun on the stones near the waterfall.", "Se calienta al sol sobre las piedras cerca de la cascada." } },
            { "sp_robin", new[] { "Rouge-gorge", "Robin", "Petirrojo" } },
            { "sp_robin_fact", new[] { "Curieux, il s'approche quand tout est calme. Touche-le doucement.", "Curious, he comes close when everything is calm. Touch him gently.", "Curioso, se acerca cuando todo está tranquilo. Tócalo con suavidad." } },
            { "sp_hedgehog", new[] { "Hérisson", "Hedgehog", "Erizo" } },
            { "sp_hedgehog_fact", new[] { "Il dort sous un tas de feuilles et se roule en boule s'il a peur.", "He sleeps under a pile of leaves and rolls into a ball when scared.", "Duerme bajo un montón de hojas y se hace una bola si tiene miedo." } },
            { "sp_wagtail", new[] { "Bergeronnette des ruisseaux", "Grey wagtail", "Lavandera cascadeña" } },
            { "sp_wagtail_fact", new[] { "Elle hoche sans cesse la queue en sautant de pierre en pierre.", "She bobs her tail all the time, hopping from stone to stone.", "Mueve la cola sin parar mientras salta de piedra en piedra." } },
            { "sp_crayfish", new[] { "Écrevisse à pattes blanches", "White-clawed crayfish", "Cangrejo de patas blancas" } },
            { "sp_crayfish_fact", new[] { "Cachée sous une pierre, elle sort seulement quand l'eau est calme et pure.", "Hidden under a stone, she only comes out when the water is calm and clean.", "Escondido bajo una piedra, solo sale cuando el agua está tranquila y limpia." } },
            { "sp_woodpecker", new[] { "Pic épeiche", "Great spotted woodpecker", "Pico picapinos" } },
            { "sp_woodpecker_fact", new[] { "Écoute : il tambourine sur un tronc pour parler aux autres pics.", "Listen: he drums on a trunk to talk to other woodpeckers.", "Escucha: tamborilea en un tronco para hablar con otros picos." } },
            { "sp_stag_beetle", new[] { "Lucane cerf-volant", "Stag beetle", "Ciervo volante" } },
            { "sp_stag_beetle_fact", new[] { "Le plus grand coléoptère d'Europe ; il se pose sur les vieilles racines.", "Europe's largest beetle; he lands on old roots.", "El mayor escarabajo de Europa; se posa en las raíces viejas." } },
            { "complete_title", new[] { "Bravo !", "Well done!", "¡Bravo!" } },
            { "complete_body", new[] { "Tu as découvert toutes les espèces de The Green Entrance.", "You discovered every species in The Green Entrance.", "Descubriste todas las especies de The Green Entrance." } },
            { "level_02", new[] { "02 — Little River", "02 — Little River", "02 — Little River" } },
            { "complete_body_02", new[] { "Tu as découvert toutes les espèces de Little River.", "You discovered every species in Little River.", "Descubriste todas las especies de Little River." } },
            { "level_03", new[] { "03 — The Hidden Pond", "03 — The Hidden Pond", "03 — The Hidden Pond" } },
            { "complete_body_03", new[] { "Tu as découvert toutes les espèces de l'étang caché.", "You discovered every species of the hidden pond.", "Descubriste todas las especies del estanque escondido." } },
            { "next_level", new[] { "Niveau suivant", "Next level", "Siguiente nivel" } },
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
            { "sp_kingfisher", new[] { "Martin-pêcheur", "Kingfisher", "Martín pescador" } },
            { "sp_turtle", new[] { "Cistude", "Pond turtle", "Galápago europeo" } },
            { "sp_turtle_fact", new[] { "Elle se chauffe au soleil sur un rocher et plonge au moindre bruit.", "She warms up in the sun on a rock and dives at the slightest noise.", "Se calienta al sol sobre una roca y se zambulle al menor ruido." } },
            { "sp_salamander", new[] { "Salamandre tachetée", "Fire salamander", "Salamandra común" } },
            { "sp_salamander_fact", new[] { "Elle se cache sous les feuilles humides et sort quand il pleut.", "She hides under damp leaves and comes out when it rains.", "Se esconde bajo las hojas húmedas y sale cuando llueve." } },
            { "sp_heron", new[] { "Héron cendré", "Grey heron", "Garza real" } },
            { "sp_heron_fact", new[] { "Immobile dans l'eau peu profonde, il attend puis attrape un poisson d'un coup de bec.", "Standing still in shallow water, he waits, then catches a fish with one strike.", "Inmóvil en el agua poco profunda, espera y atrapa un pez de un picotazo." } },
            { "sp_otter", new[] { "Loutre", "Otter", "Nutria" } },
            { "sp_otter_fact", new[] { "Joueuse et agile, elle se faufile entre les racines et nage sur le dos.", "Playful and nimble, she slips between the roots and swims on her back.", "Juguetona y ágil, se cuela entre las raíces y nada boca arriba." } },
            { "sp_squirrel", new[] { "Écureuil roux", "Red squirrel", "Ardilla roja" } },
            { "sp_squirrel_fact", new[] { "Il court sur les racines et file en haut d'un arbre au moindre bruit.", "He runs along the roots and dashes up a tree at the slightest noise.", "Corre por las raíces y sube a un árbol al menor ruido." } },
            { "sp_shrimp", new[] { "Gammare (crevette d'eau douce)", "Freshwater shrimp", "Gamba de agua dulce" } },
            { "sp_shrimp_fact", new[] { "Cachée dans les racines, elle sort quand un courant lui apporte à manger.", "Hidden in the roots, she comes out when a current brings her food.", "Escondida en las raíces, sale cuando una corriente le trae comida." } },
            { "sp_kingfisher_fact", new[] { "Perché au-dessus de l'eau, il guette les petits poissons et plonge comme une flèche bleue.", "Perched above the water, he watches for small fish and dives like a blue arrow.", "Posado sobre el agua, acecha a los peces pequeños y se zambulle como una flecha azul." } },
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
