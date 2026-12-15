using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public enum SpeciesId { Frog, Minnow, Trout, Dragonfly, Butterfly, Snail, Kingfisher, Turtle, Salamander, Heron, Otter, Squirrel, Shrimp,
        Robin, Hedgehog, Wagtail, Crayfish, Woodpecker, StagBeetle, GrassSnake, WallLizard, CrystalFish,
        // Dimerss
        TreeFrog, RedDragonfly, BushWarbler, VariedTit, Koi, MandarinDuck, SawaganiCrab, Swallow, PondTurtle, LittleEgret, Loach, GiantSalamander, Ayu, JapaneseSquirrel, Higurashi, GenjiFirefly, Dipper, KajikaFrog, ScopsOwl, RedCrownedCrane, Mejiro, JapaneseHare, GreenPheasant,
        Toucan, Coati, Heliconius, RedEyedTreeFrog, Armadillo, Sloth, Capybara, DartFrog, RiverTurtle, Hummingbird, NeonTetra, PinkDolphin, Hoatzin, GiantOtter, Jacana, Caiman, ScarletIbis, StrawberryFrog, AmazonKingfisher, Glasswing, ScarletMacaw, BlueMorpho, Basilisk, Discus, Arowana, Jaguar, Potoo,
        Clownfish, BlueTang, HermitCrab, FairyTern, ParrotFish, ButterflyFish, Starfish, CleanerShrimp, SeaTurtle, GardenEel, Pufferfish, GhostCrab, Seahorse, Dugong, Pipefish, QueenConch, EagleRay, NapoleonWrasse, Frigatebird, MantisShrimp, MantaRay, MandarinFish, GiantClam, Nudibranch,
        ArcticChar, WhiteThroatedDipper, Ptarmigan, MountainHare, Grayling, Lemming, SnowBunting, ArcticTern, AtlanticSalmon, BrownBear, Osprey, Stonefly, Ermine, Wallcreeper, HarlequinDuck, AlpineNewt, Reindeer, ArcticFox, GoldenEagle, AlpineBumblebee, SnowyOwl, MuskOx, WhooperSwan, RedThroatedLoon,
        FiddlerCrab, Mudskipper, RedMangroveCrab, Redshank, MangrovePeriwinkle, RoseateSpoonbill, Flamingo, Stingray, Archerfish, Manatee, LemonShark, UpsideDownJellyfish, ProboscisMonkey, CollaredKingfisher, FruitBat, GreenIguana, LanternCrab, SaltwaterCrocodile, SmallClawedOtter, BrownFishOwl,
        AzureDamselfly, GrassFrog, Curlew, ViviparousLizard, GreatDivingBeetle, ReedWarbler, Bittern, MarshHarrier, BeardedReedling, WaterVole, Axolotl, CrestedNewt, Stickleback, PondSkater, CommonCrane, Snipe, AlconBlue, Darter, AmberBeetle, ShortEaredOwl, EuropeanMink, BlackStork,
        NightHeron, CommonToad, Muskrat, GreatCrestedGrebe, Firefly, GlowWorm, HawkMoth, EuropeanTreeFrog, Beaver, Pike, Raccoon, WaterShrew, BarnOwl, Pipistrelle, Badger, LanternJelly, WelsCatfish, Eel, MoonStag, EagleOwl, Nightjar, MirrorCarp,
        Dolphin, FlyingFish, Leatherback, Gannet, Sunfish, WhaleShark, GoldenJelly, ReefShark, Nautilus, Barracuda, Sailfish, Squid, Hatchetfish, CrownJelly, DumboOctopus, Anglerfish, VampireSquid, Viperfish, DeepGlowShrimp, HumpbackWhale, SpermWhale, PilotWhale, SingingJelly,
        Triops, MidwifeToad, LittleOwl, Sculpin, Dormouse, ViperineSnake, HorseshoeCrab, Sturgeon, Lungfish, Bichir, Olm, CaveShrimp, HorseshoeBat, Coelacanth, Chimaera, GiantIsopod, SeaLily, Meganeura, WaterWatcher,
        Marmot, Apollo, AlpineAccentor, AlpineSalamander, CragMartin, Ibex, BeardedVulture, Chamois, CloudSwift, AlpineSwift, Snowfinch, CloudFish, RingOuzel, GoldenringedDragonfly, GriffonVulture, RainbowHummingbird, PeregrineFalcon, Capercaillie, TengmalmsOwl, RedDeer,
        Octopus }

    /// <summary>Fiche courte d'une espèce pour le prototype (la fiche complète vit dans LOOMA_WORLD_DATABASE.json).</summary>
    public struct SpeciesInfo
    {
        public SpeciesId id;
        public string key;
        public string latin;
        public Color color;
    }

    /// <summary>
    /// Boucle de jeu : découvrir toutes les espèces du niveau en les touchant (la liste dépend du niveau).
    /// </summary>
    public static class LoomaDiscovery
    {
        static readonly SpeciesInfo[] Catalog =
        {
            new SpeciesInfo { id = SpeciesId.Frog, key = "sp_frog", latin = "Pelophylax", color = new Color(0.45f, 0.75f, 0.30f) },
            new SpeciesInfo { id = SpeciesId.Minnow, key = "sp_minnow", latin = "Phoxinus phoxinus", color = new Color(0.75f, 0.78f, 0.70f) },
            new SpeciesInfo { id = SpeciesId.Trout, key = "sp_trout", latin = "Salmo trutta", color = new Color(0.72f, 0.60f, 0.40f) },
            new SpeciesInfo { id = SpeciesId.Dragonfly, key = "sp_dragonfly", latin = "Anax imperator", color = new Color(0.25f, 0.70f, 0.90f) },
            new SpeciesInfo { id = SpeciesId.Butterfly, key = "sp_butterfly", latin = "Gonepteryx rhamni", color = new Color(1.0f, 0.85f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Snail, key = "sp_snail", latin = "Cepaea nemoralis", color = new Color(0.85f, 0.70f, 0.40f) },
            new SpeciesInfo { id = SpeciesId.Kingfisher, key = "sp_kingfisher", latin = "Alcedo atthis", color = new Color(0.10f, 0.62f, 0.85f) },
            new SpeciesInfo { id = SpeciesId.Turtle, key = "sp_turtle", latin = "Emys orbicularis", color = new Color(0.40f, 0.42f, 0.24f) },
            new SpeciesInfo { id = SpeciesId.Salamander, key = "sp_salamander", latin = "Salamandra salamandra", color = new Color(0.98f, 0.80f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.Heron, key = "sp_heron", latin = "Ardea cinerea", color = new Color(0.66f, 0.70f, 0.74f) },
            new SpeciesInfo { id = SpeciesId.Otter, key = "sp_otter", latin = "Lutra lutra", color = new Color(0.45f, 0.32f, 0.22f) },
            new SpeciesInfo { id = SpeciesId.Squirrel, key = "sp_squirrel", latin = "Sciurus vulgaris", color = new Color(0.82f, 0.42f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.Shrimp, key = "sp_shrimp", latin = "Gammarus pulex", color = new Color(0.92f, 0.62f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.TreeFrog, key = "sp_tree_frog", latin = "Dryophytes japonicus", color = new Color(0.45f, 0.85f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.RedDragonfly, key = "sp_red_dragonfly", latin = "Sympetrum frequens", color = new Color(0.9f, 0.2f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.BushWarbler, key = "sp_bush_warbler", latin = "Horornis diphone", color = new Color(0.55f, 0.58f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.VariedTit, key = "sp_varied_tit", latin = "Sittiparus varius", color = new Color(0.85f, 0.45f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.Koi, key = "sp_koi", latin = "Cyprinus rubrofuscus", color = new Color(0.98f, 0.5f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.MandarinDuck, key = "sp_mandarin_duck", latin = "Aix galericulata", color = new Color(0.95f, 0.55f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.SawaganiCrab, key = "sp_sawagani", latin = "Geothelphusa dehaani", color = new Color(0.85f, 0.35f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.Swallow, key = "sp_swallow", latin = "Hirundo rustica", color = new Color(0.15f, 0.2f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.PondTurtle, key = "sp_pond_turtle", latin = "Mauremys japonica", color = new Color(0.5f, 0.42f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.LittleEgret, key = "sp_little_egret", latin = "Egretta garzetta", color = new Color(0.97f, 0.97f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Loach, key = "sp_loach", latin = "Misgurnus anguillicaudatus", color = new Color(0.55f, 0.48f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.GiantSalamander, key = "sp_giant_salamander", latin = "Andrias japonicus", color = new Color(0.42f, 0.34f, 0.24f) },
            new SpeciesInfo { id = SpeciesId.Ayu, key = "sp_ayu", latin = "Plecoglossus altivelis", color = new Color(0.75f, 0.8f, 0.7f) },
            new SpeciesInfo { id = SpeciesId.JapaneseSquirrel, key = "sp_jp_squirrel", latin = "Sciurus lis", color = new Color(0.55f, 0.4f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Higurashi, key = "sp_higurashi", latin = "Tanna japonensis", color = new Color(0.4f, 0.5f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.GenjiFirefly, key = "sp_genji_firefly", latin = "Luciola cruciata", color = new Color(0.85f, 1.0f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Dipper, key = "sp_dipper", latin = "Cinclus pallasii", color = new Color(0.35f, 0.25f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.KajikaFrog, key = "sp_kajika_frog", latin = "Buergeria buergeri", color = new Color(0.5f, 0.48f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.ScopsOwl, key = "sp_scops_owl", latin = "Otus sunia", color = new Color(0.5f, 0.42f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.RedCrownedCrane, key = "sp_crane", latin = "Grus japonensis", color = new Color(0.95f, 0.95f, 0.93f) },
            new SpeciesInfo { id = SpeciesId.Mejiro, key = "sp_mejiro", latin = "Zosterops japonicus", color = new Color(0.6f, 0.75f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.JapaneseHare, key = "sp_jp_hare", latin = "Lepus brachyurus", color = new Color(0.62f, 0.5f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.GreenPheasant, key = "sp_green_pheasant", latin = "Phasianus versicolor", color = new Color(0.2f, 0.45f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Toucan, key = "sp_toucan", latin = "Ramphastos sulfuratus", color = new Color(0.98f, 0.75f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.Coati, key = "sp_coati", latin = "Nasua narica", color = new Color(0.6f, 0.42f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.Heliconius, key = "sp_heliconius", latin = "Heliconius erato", color = new Color(0.85f, 0.15f, 0.1f) },
            new SpeciesInfo { id = SpeciesId.RedEyedTreeFrog, key = "sp_red_eyed_tree_frog", latin = "Agalychnis callidryas", color = new Color(0.35f, 0.85f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Armadillo, key = "sp_armadillo", latin = "Dasypus novemcinctus", color = new Color(0.6f, 0.55f, 0.48f) },
            new SpeciesInfo { id = SpeciesId.Sloth, key = "sp_sloth", latin = "Bradypus variegatus", color = new Color(0.55f, 0.5f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.Capybara, key = "sp_capybara", latin = "Hydrochoerus hydrochaeris", color = new Color(0.55f, 0.4f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.DartFrog, key = "sp_dart_frog", latin = "Dendrobates tinctorius", color = new Color(0.15f, 0.35f, 0.9f) },
            new SpeciesInfo { id = SpeciesId.RiverTurtle, key = "sp_river_turtle", latin = "Podocnemis unifilis", color = new Color(0.35f, 0.38f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Hummingbird, key = "sp_hummingbird", latin = "Phaethornis superciliosus", color = new Color(0.3f, 0.7f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.NeonTetra, key = "sp_neon_tetra", latin = "Paracheirodon innesi", color = new Color(0.2f, 0.75f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.PinkDolphin, key = "sp_pink_dolphin", latin = "Inia geoffrensis", color = new Color(0.95f, 0.6f, 0.65f) },
            new SpeciesInfo { id = SpeciesId.Hoatzin, key = "sp_hoatzin", latin = "Opisthocomus hoazin", color = new Color(0.6f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.GiantOtter, key = "sp_giant_otter", latin = "Pteronura brasiliensis", color = new Color(0.35f, 0.25f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.Jacana, key = "sp_jacana", latin = "Jacana jacana", color = new Color(0.5f, 0.2f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.Caiman, key = "sp_caiman", latin = "Caiman crocodilus", color = new Color(0.4f, 0.42f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.ScarletIbis, key = "sp_scarlet_ibis", latin = "Eudocimus ruber", color = new Color(0.95f, 0.25f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.StrawberryFrog, key = "sp_strawberry_frog", latin = "Oophaga pumilio", color = new Color(0.9f, 0.15f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.AmazonKingfisher, key = "sp_amazon_kingfisher", latin = "Chloroceryle amazona", color = new Color(0.2f, 0.45f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Glasswing, key = "sp_glasswing", latin = "Greta oto", color = new Color(0.85f, 0.9f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.ScarletMacaw, key = "sp_scarlet_macaw", latin = "Ara macao", color = new Color(0.9f, 0.12f, 0.1f) },
            new SpeciesInfo { id = SpeciesId.BlueMorpho, key = "sp_blue_morpho", latin = "Morpho peleides", color = new Color(0.15f, 0.45f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Basilisk, key = "sp_basilisk", latin = "Basiliscus plumifrons", color = new Color(0.3f, 0.7f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Discus, key = "sp_discus", latin = "Symphysodon aequifasciatus", color = new Color(0.6f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Arowana, key = "sp_arowana", latin = "Osteoglossum bicirrhosum", color = new Color(0.75f, 0.78f, 0.72f) },
            new SpeciesInfo { id = SpeciesId.Jaguar, key = "sp_jaguar", latin = "Panthera onca", color = new Color(0.85f, 0.65f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Potoo, key = "sp_potoo", latin = "Nyctibius griseus", color = new Color(0.5f, 0.45f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.Clownfish, key = "sp_clownfish", latin = "Amphiprion ocellaris", color = new Color(1.0f, 0.5f, 0.1f) },
            new SpeciesInfo { id = SpeciesId.BlueTang, key = "sp_blue_tang", latin = "Paracanthurus hepatus", color = new Color(0.15f, 0.35f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.HermitCrab, key = "sp_hermit_crab", latin = "Coenobita clypeatus", color = new Color(0.85f, 0.45f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.FairyTern, key = "sp_fairy_tern", latin = "Gygis alba", color = new Color(0.97f, 0.97f, 0.97f) },
            new SpeciesInfo { id = SpeciesId.ParrotFish, key = "sp_parrot_fish", latin = "Scarus quoyi", color = new Color(0.3f, 0.75f, 0.6f) },
            new SpeciesInfo { id = SpeciesId.ButterflyFish, key = "sp_butterfly_fish", latin = "Chaetodon auriga", color = new Color(0.98f, 0.88f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Starfish, key = "sp_starfish", latin = "Linckia laevigata", color = new Color(0.2f, 0.4f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.CleanerShrimp, key = "sp_cleaner_shrimp", latin = "Lysmata amboinensis", color = new Color(0.95f, 0.3f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.SeaTurtle, key = "sp_sea_turtle", latin = "Chelonia mydas", color = new Color(0.45f, 0.5f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.GardenEel, key = "sp_garden_eel", latin = "Heteroconger hassi", color = new Color(0.85f, 0.85f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.Pufferfish, key = "sp_pufferfish", latin = "Arothron nigropunctatus", color = new Color(0.75f, 0.7f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.GhostCrab, key = "sp_ghost_crab", latin = "Ocypode ceratophthalma", color = new Color(0.92f, 0.88f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.Seahorse, key = "sp_seahorse", latin = "Hippocampus kuda", color = new Color(0.98f, 0.8f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Dugong, key = "sp_dugong", latin = "Dugong dugon", color = new Color(0.6f, 0.6f, 0.58f) },
            new SpeciesInfo { id = SpeciesId.Pipefish, key = "sp_pipefish", latin = "Doryrhamphus dactyliophorus", color = new Color(0.9f, 0.6f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.QueenConch, key = "sp_queen_conch", latin = "Aliger gigas", color = new Color(0.98f, 0.65f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.EagleRay, key = "sp_eagle_ray", latin = "Aetobatus narinari", color = new Color(0.2f, 0.22f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.NapoleonWrasse, key = "sp_napoleon_wrasse", latin = "Cheilinus undulatus", color = new Color(0.25f, 0.55f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.Frigatebird, key = "sp_frigatebird", latin = "Fregata minor", color = new Color(0.1f, 0.1f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.MantisShrimp, key = "sp_mantis_shrimp", latin = "Odontodactylus scyllarus", color = new Color(0.3f, 0.75f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.MantaRay, key = "sp_manta_ray", latin = "Mobula alfredi", color = new Color(0.15f, 0.15f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.MandarinFish, key = "sp_mandarin_fish", latin = "Synchiropus splendidus", color = new Color(0.2f, 0.55f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.GiantClam, key = "sp_giant_clam", latin = "Tridacna gigas", color = new Color(0.3f, 0.6f, 0.85f) },
            new SpeciesInfo { id = SpeciesId.Nudibranch, key = "sp_nudibranch", latin = "Chromodoris annae", color = new Color(0.45f, 0.3f, 0.9f) },
            new SpeciesInfo { id = SpeciesId.ArcticChar, key = "sp_arctic_char", latin = "Salvelinus alpinus", color = new Color(0.9f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.WhiteThroatedDipper, key = "sp_white_throated_dipper", latin = "Cinclus cinclus", color = new Color(0.35f, 0.25f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.Ptarmigan, key = "sp_ptarmigan", latin = "Lagopus muta", color = new Color(0.95f, 0.95f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.MountainHare, key = "sp_mountain_hare", latin = "Lepus timidus", color = new Color(0.92f, 0.93f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Grayling, key = "sp_grayling", latin = "Thymallus thymallus", color = new Color(0.55f, 0.6f, 0.65f) },
            new SpeciesInfo { id = SpeciesId.Lemming, key = "sp_lemming", latin = "Lemmus lemmus", color = new Color(0.7f, 0.5f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.SnowBunting, key = "sp_snow_bunting", latin = "Plectrophenax nivalis", color = new Color(0.95f, 0.93f, 0.88f) },
            new SpeciesInfo { id = SpeciesId.ArcticTern, key = "sp_arctic_tern", latin = "Sterna paradisaea", color = new Color(0.92f, 0.92f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.AtlanticSalmon, key = "sp_atlantic_salmon", latin = "Salmo salar", color = new Color(0.72f, 0.75f, 0.78f) },
            new SpeciesInfo { id = SpeciesId.BrownBear, key = "sp_brown_bear", latin = "Ursus arctos", color = new Color(0.45f, 0.32f, 0.22f) },
            new SpeciesInfo { id = SpeciesId.Osprey, key = "sp_osprey", latin = "Pandion haliaetus", color = new Color(0.4f, 0.32f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Stonefly, key = "sp_stonefly", latin = "Perla marginata", color = new Color(0.5f, 0.42f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Ermine, key = "sp_ermine", latin = "Mustela erminea", color = new Color(0.96f, 0.96f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Wallcreeper, key = "sp_wallcreeper", latin = "Tichodroma muraria", color = new Color(0.85f, 0.25f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.HarlequinDuck, key = "sp_harlequin_duck", latin = "Histrionicus histrionicus", color = new Color(0.3f, 0.35f, 0.5f) },
            new SpeciesInfo { id = SpeciesId.AlpineNewt, key = "sp_alpine_newt", latin = "Ichthyosaura alpestris", color = new Color(0.3f, 0.38f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.Reindeer, key = "sp_reindeer", latin = "Rangifer tarandus", color = new Color(0.6f, 0.52f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.ArcticFox, key = "sp_arctic_fox", latin = "Vulpes lagopus", color = new Color(0.97f, 0.97f, 0.98f) },
            new SpeciesInfo { id = SpeciesId.GoldenEagle, key = "sp_golden_eagle", latin = "Aquila chrysaetos", color = new Color(0.45f, 0.33f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.AlpineBumblebee, key = "sp_alpine_bumblebee", latin = "Bombus alpinus", color = new Color(0.95f, 0.6f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.SnowyOwl, key = "sp_snowy_owl", latin = "Bubo scandiacus", color = new Color(0.97f, 0.97f, 0.96f) },
            new SpeciesInfo { id = SpeciesId.MuskOx, key = "sp_musk_ox", latin = "Ovibos moschatus", color = new Color(0.3f, 0.22f, 0.16f) },
            new SpeciesInfo { id = SpeciesId.WhooperSwan, key = "sp_whooper_swan", latin = "Cygnus cygnus", color = new Color(0.98f, 0.98f, 0.97f) },
            new SpeciesInfo { id = SpeciesId.RedThroatedLoon, key = "sp_red_throated_loon", latin = "Gavia stellata", color = new Color(0.5f, 0.5f, 0.52f) },
            new SpeciesInfo { id = SpeciesId.FiddlerCrab, key = "sp_fiddler_crab", latin = "Uca pugnax", color = new Color(0.95f, 0.55f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.Mudskipper, key = "sp_mudskipper", latin = "Periophthalmus barbarus", color = new Color(0.5f, 0.45f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.RedMangroveCrab, key = "sp_red_mangrove_crab", latin = "Goniopsis cruentata", color = new Color(0.85f, 0.2f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Redshank, key = "sp_redshank", latin = "Tringa totanus", color = new Color(0.55f, 0.45f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.MangrovePeriwinkle, key = "sp_mangrove_periwinkle", latin = "Littoraria angulifera", color = new Color(0.7f, 0.55f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.RoseateSpoonbill, key = "sp_roseate_spoonbill", latin = "Platalea ajaja", color = new Color(0.95f, 0.55f, 0.65f) },
            new SpeciesInfo { id = SpeciesId.Flamingo, key = "sp_flamingo", latin = "Phoenicopterus ruber", color = new Color(0.98f, 0.5f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.Stingray, key = "sp_stingray", latin = "Hypanus americanus", color = new Color(0.55f, 0.5f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.Archerfish, key = "sp_archerfish", latin = "Toxotes jaculatrix", color = new Color(0.85f, 0.85f, 0.8f) },
            new SpeciesInfo { id = SpeciesId.Manatee, key = "sp_manatee", latin = "Trichechus manatus", color = new Color(0.55f, 0.55f, 0.52f) },
            new SpeciesInfo { id = SpeciesId.LemonShark, key = "sp_lemon_shark", latin = "Negaprion brevirostris", color = new Color(0.85f, 0.8f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.UpsideDownJellyfish, key = "sp_upside_down_jellyfish", latin = "Cassiopea xamachana", color = new Color(0.6f, 0.75f, 0.85f) },
            new SpeciesInfo { id = SpeciesId.ProboscisMonkey, key = "sp_proboscis_monkey", latin = "Nasalis larvatus", color = new Color(0.8f, 0.5f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.CollaredKingfisher, key = "sp_collared_kingfisher", latin = "Todiramphus chloris", color = new Color(0.2f, 0.6f, 0.7f) },
            new SpeciesInfo { id = SpeciesId.FruitBat, key = "sp_fruit_bat", latin = "Pteropus vampyrus", color = new Color(0.35f, 0.25f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.GreenIguana, key = "sp_green_iguana", latin = "Iguana iguana", color = new Color(0.35f, 0.65f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.LanternCrab, key = "sp_lantern_crab", latin = "Lucicarcinus loomae (espèce imaginaire)", color = new Color(0.3f, 0.7f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.SaltwaterCrocodile, key = "sp_saltwater_crocodile", latin = "Crocodylus porosus", color = new Color(0.35f, 0.38f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.SmallClawedOtter, key = "sp_small_clawed_otter", latin = "Aonyx cinereus", color = new Color(0.5f, 0.38f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.BrownFishOwl, key = "sp_brown_fish_owl", latin = "Ketupa zeylonensis", color = new Color(0.5f, 0.38f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.AzureDamselfly, key = "sp_azure_damselfly", latin = "Coenagrion puella", color = new Color(0.2f, 0.5f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.GrassFrog, key = "sp_grass_frog", latin = "Rana temporaria", color = new Color(0.62f, 0.42f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Curlew, key = "sp_curlew", latin = "Numenius arquata", color = new Color(0.6f, 0.5f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.ViviparousLizard, key = "sp_viviparous_lizard", latin = "Zootoca vivipara", color = new Color(0.5f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.GreatDivingBeetle, key = "sp_great_diving_beetle", latin = "Dytiscus marginalis", color = new Color(0.3f, 0.25f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.ReedWarbler, key = "sp_reed_warbler", latin = "Acrocephalus scirpaceus", color = new Color(0.6f, 0.5f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Bittern, key = "sp_bittern", latin = "Botaurus stellaris", color = new Color(0.65f, 0.52f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.MarshHarrier, key = "sp_marsh_harrier", latin = "Circus aeruginosus", color = new Color(0.45f, 0.35f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.BeardedReedling, key = "sp_bearded_reedling", latin = "Panurus biarmicus", color = new Color(0.82f, 0.6f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.WaterVole, key = "sp_water_vole", latin = "Arvicola amphibius", color = new Color(0.45f, 0.35f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Axolotl, key = "sp_axolotl", latin = "Ambystoma mexicanum", color = new Color(0.98f, 0.7f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.CrestedNewt, key = "sp_crested_newt", latin = "Triturus cristatus", color = new Color(0.2f, 0.2f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.Stickleback, key = "sp_stickleback", latin = "Gasterosteus aculeatus", color = new Color(0.7f, 0.72f, 0.68f) },
            new SpeciesInfo { id = SpeciesId.PondSkater, key = "sp_pond_skater", latin = "Gerris lacustris", color = new Color(0.3f, 0.28f, 0.24f) },
            new SpeciesInfo { id = SpeciesId.CommonCrane, key = "sp_common_crane", latin = "Grus grus", color = new Color(0.6f, 0.62f, 0.65f) },
            new SpeciesInfo { id = SpeciesId.Snipe, key = "sp_snipe", latin = "Gallinago gallinago", color = new Color(0.55f, 0.45f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.AlconBlue, key = "sp_alcon_blue", latin = "Phengaris alcon", color = new Color(0.45f, 0.6f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Darter, key = "sp_darter", latin = "Sympetrum striolatum", color = new Color(0.85f, 0.3f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.AmberBeetle, key = "sp_amber_beetle", latin = "Electrocarabus loomae (espèce imaginaire)", color = new Color(0.95f, 0.65f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.ShortEaredOwl, key = "sp_short_eared_owl", latin = "Asio flammeus", color = new Color(0.82f, 0.7f, 0.5f) },
            new SpeciesInfo { id = SpeciesId.EuropeanMink, key = "sp_european_mink", latin = "Mustela lutreola", color = new Color(0.3f, 0.22f, 0.16f) },
            new SpeciesInfo { id = SpeciesId.BlackStork, key = "sp_black_stork", latin = "Ciconia nigra", color = new Color(0.12f, 0.14f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.NightHeron, key = "sp_night_heron", latin = "Nycticorax nycticorax", color = new Color(0.55f, 0.58f, 0.62f) },
            new SpeciesInfo { id = SpeciesId.CommonToad, key = "sp_common_toad", latin = "Bufo bufo", color = new Color(0.55f, 0.42f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.Muskrat, key = "sp_muskrat", latin = "Ondatra zibethicus", color = new Color(0.4f, 0.3f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.GreatCrestedGrebe, key = "sp_great_crested_grebe", latin = "Podiceps cristatus", color = new Color(0.6f, 0.45f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Firefly, key = "sp_firefly", latin = "Luciola italica", color = new Color(0.9f, 0.85f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.GlowWorm, key = "sp_glow_worm", latin = "Lampyris noctiluca", color = new Color(0.5f, 1.0f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.HawkMoth, key = "sp_hawk_moth", latin = "Agrius convolvuli", color = new Color(0.6f, 0.55f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.EuropeanTreeFrog, key = "sp_european_tree_frog", latin = "Hyla arborea", color = new Color(0.35f, 0.8f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Beaver, key = "sp_beaver", latin = "Castor fiber", color = new Color(0.45f, 0.3f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.Pike, key = "sp_pike", latin = "Esox lucius", color = new Color(0.4f, 0.5f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Raccoon, key = "sp_raccoon", latin = "Procyon lotor", color = new Color(0.55f, 0.55f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.WaterShrew, key = "sp_water_shrew", latin = "Neomys fodiens", color = new Color(0.15f, 0.15f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.BarnOwl, key = "sp_barn_owl", latin = "Tyto alba", color = new Color(0.95f, 0.88f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.Pipistrelle, key = "sp_pipistrelle", latin = "Pipistrellus pipistrellus", color = new Color(0.4f, 0.3f, 0.22f) },
            new SpeciesInfo { id = SpeciesId.Badger, key = "sp_badger", latin = "Meles meles", color = new Color(0.55f, 0.55f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.LanternJelly, key = "sp_lantern_jelly", latin = "Craspedacusta sowerbii", color = new Color(0.7f, 0.9f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.WelsCatfish, key = "sp_wels_catfish", latin = "Silurus glanis", color = new Color(0.35f, 0.3f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Eel, key = "sp_eel", latin = "Anguilla anguilla", color = new Color(0.35f, 0.35f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.MoonStag, key = "sp_moon_stag", latin = "Cervus lunaris (espèce imaginaire)", color = new Color(0.85f, 0.9f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.EagleOwl, key = "sp_eagle_owl", latin = "Bubo bubo", color = new Color(0.55f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Nightjar, key = "sp_nightjar", latin = "Caprimulgus europaeus", color = new Color(0.5f, 0.42f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.MirrorCarp, key = "sp_mirror_carp", latin = "Cyprinus carpio", color = new Color(0.85f, 0.7f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Dolphin, key = "sp_dolphin", latin = "Tursiops truncatus", color = new Color(0.55f, 0.6f, 0.68f) },
            new SpeciesInfo { id = SpeciesId.FlyingFish, key = "sp_flying_fish", latin = "Exocoetus volitans", color = new Color(0.45f, 0.6f, 0.85f) },
            new SpeciesInfo { id = SpeciesId.Leatherback, key = "sp_leatherback", latin = "Dermochelys coriacea", color = new Color(0.15f, 0.15f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.Gannet, key = "sp_gannet", latin = "Morus bassanus", color = new Color(0.97f, 0.97f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.Sunfish, key = "sp_sunfish", latin = "Mola mola", color = new Color(0.75f, 0.78f, 0.8f) },
            new SpeciesInfo { id = SpeciesId.WhaleShark, key = "sp_whale_shark", latin = "Rhincodon typus", color = new Color(0.3f, 0.4f, 0.5f) },
            new SpeciesInfo { id = SpeciesId.GoldenJelly, key = "sp_golden_jelly", latin = "Mastigias papua", color = new Color(0.95f, 0.8f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.ReefShark, key = "sp_reef_shark", latin = "Carcharhinus melanopterus", color = new Color(0.6f, 0.62f, 0.6f) },
            new SpeciesInfo { id = SpeciesId.Nautilus, key = "sp_nautilus", latin = "Nautilus pompilius", color = new Color(0.95f, 0.85f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.Barracuda, key = "sp_barracuda", latin = "Sphyraena barracuda", color = new Color(0.75f, 0.78f, 0.8f) },
            new SpeciesInfo { id = SpeciesId.Sailfish, key = "sp_sailfish", latin = "Istiophorus platypterus", color = new Color(0.2f, 0.35f, 0.7f) },
            new SpeciesInfo { id = SpeciesId.Squid, key = "sp_squid", latin = "Loligo vulgaris", color = new Color(0.95f, 0.75f, 0.7f) },
            new SpeciesInfo { id = SpeciesId.Hatchetfish, key = "sp_hatchetfish", latin = "Argyropelecus aculeatus", color = new Color(0.85f, 0.88f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.CrownJelly, key = "sp_crown_jelly", latin = "Atolla wyvillei", color = new Color(0.6f, 0.12f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.DumboOctopus, key = "sp_dumbo_octopus", latin = "Grimpoteuthis sp.", color = new Color(0.95f, 0.75f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.Anglerfish, key = "sp_anglerfish", latin = "Melanocetus johnsonii", color = new Color(0.25f, 0.22f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.VampireSquid, key = "sp_vampire_squid", latin = "Vampyroteuthis infernalis", color = new Color(0.55f, 0.15f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.Viperfish, key = "sp_viperfish", latin = "Chauliodus sloani", color = new Color(0.2f, 0.25f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.DeepGlowShrimp, key = "sp_deep_glow_shrimp", latin = "Acanthephyra purpurea", color = new Color(0.85f, 0.2f, 0.2f) },
            new SpeciesInfo { id = SpeciesId.HumpbackWhale, key = "sp_humpback_whale", latin = "Megaptera novaeangliae", color = new Color(0.25f, 0.28f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.SpermWhale, key = "sp_sperm_whale", latin = "Physeter macrocephalus", color = new Color(0.4f, 0.42f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.PilotWhale, key = "sp_pilot_whale", latin = "Globicephala melas", color = new Color(0.12f, 0.12f, 0.14f) },
            new SpeciesInfo { id = SpeciesId.SingingJelly, key = "sp_singing_jelly", latin = "Cantomedusa loomae (espèce imaginaire)", color = new Color(0.7f, 0.6f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.Triops, key = "sp_triops", latin = "Triops cancriformis", color = new Color(0.6f, 0.55f, 0.4f) },
            new SpeciesInfo { id = SpeciesId.MidwifeToad, key = "sp_midwife_toad", latin = "Alytes obstetricans", color = new Color(0.6f, 0.6f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.LittleOwl, key = "sp_little_owl", latin = "Athene noctua", color = new Color(0.6f, 0.5f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.Sculpin, key = "sp_sculpin", latin = "Cottus gobio", color = new Color(0.5f, 0.42f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.Dormouse, key = "sp_dormouse", latin = "Glis glis", color = new Color(0.6f, 0.6f, 0.6f) },
            new SpeciesInfo { id = SpeciesId.ViperineSnake, key = "sp_viperine_snake", latin = "Natrix maura", color = new Color(0.5f, 0.42f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.HorseshoeCrab, key = "sp_horseshoe_crab", latin = "Limulus polyphemus", color = new Color(0.55f, 0.45f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Sturgeon, key = "sp_sturgeon", latin = "Acipenser sturio", color = new Color(0.45f, 0.48f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.Lungfish, key = "sp_lungfish", latin = "Protopterus annectens", color = new Color(0.5f, 0.42f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Bichir, key = "sp_bichir", latin = "Polypterus senegalus", color = new Color(0.5f, 0.55f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.Olm, key = "sp_olm", latin = "Proteus anguinus", color = new Color(0.98f, 0.82f, 0.8f) },
            new SpeciesInfo { id = SpeciesId.CaveShrimp, key = "sp_cave_shrimp", latin = "Troglocaris anophthalmus", color = new Color(0.9f, 0.92f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.HorseshoeBat, key = "sp_horseshoe_bat", latin = "Rhinolophus ferrumequinum", color = new Color(0.5f, 0.38f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.Coelacanth, key = "sp_coelacanth", latin = "Latimeria chalumnae", color = new Color(0.25f, 0.3f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.Chimaera, key = "sp_chimaera", latin = "Chimaera monstrosa", color = new Color(0.82f, 0.82f, 0.85f) },
            new SpeciesInfo { id = SpeciesId.GiantIsopod, key = "sp_giant_isopod", latin = "Bathynomus giganteus", color = new Color(0.85f, 0.8f, 0.75f) },
            new SpeciesInfo { id = SpeciesId.SeaLily, key = "sp_sea_lily", latin = "Metacrinus rotundus", color = new Color(0.95f, 0.75f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.Meganeura, key = "sp_meganeura", latin = "Meganeura monyi (écho, espèce imaginaire)", color = new Color(0.4f, 0.7f, 0.6f) },
            new SpeciesInfo { id = SpeciesId.WaterWatcher, key = "sp_water_watcher", latin = "Custos aquarum (légendaire, imaginaire)", color = new Color(0.55f, 0.95f, 0.9f) },
            new SpeciesInfo { id = SpeciesId.Marmot, key = "sp_marmot", latin = "Marmota marmota", color = new Color(0.6f, 0.48f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.Apollo, key = "sp_apollo", latin = "Parnassius apollo", color = new Color(0.97f, 0.97f, 0.95f) },
            new SpeciesInfo { id = SpeciesId.AlpineAccentor, key = "sp_alpine_accentor", latin = "Prunella collaris", color = new Color(0.55f, 0.52f, 0.5f) },
            new SpeciesInfo { id = SpeciesId.AlpineSalamander, key = "sp_alpine_salamander", latin = "Salamandra atra", color = new Color(0.08f, 0.08f, 0.08f) },
            new SpeciesInfo { id = SpeciesId.CragMartin, key = "sp_crag_martin", latin = "Ptyonoprogne rupestris", color = new Color(0.5f, 0.42f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Ibex, key = "sp_ibex", latin = "Capra ibex", color = new Color(0.55f, 0.48f, 0.38f) },
            new SpeciesInfo { id = SpeciesId.BeardedVulture, key = "sp_bearded_vulture", latin = "Gypaetus barbatus", color = new Color(0.85f, 0.55f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Chamois, key = "sp_chamois", latin = "Rupicapra rupicapra", color = new Color(0.6f, 0.45f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.CloudSwift, key = "sp_cloud_swift", latin = "Nubapus loomae (espèce imaginaire)", color = new Color(0.85f, 0.92f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.AlpineSwift, key = "sp_alpine_swift", latin = "Tachymarptis melba", color = new Color(0.5f, 0.42f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Snowfinch, key = "sp_snowfinch", latin = "Montifringilla nivalis", color = new Color(0.6f, 0.58f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.CloudFish, key = "sp_cloud_fish", latin = "Nubichthys loomae (espèce imaginaire)", color = new Color(0.8f, 0.92f, 1.0f) },
            new SpeciesInfo { id = SpeciesId.RingOuzel, key = "sp_ring_ouzel", latin = "Turdus torquatus", color = new Color(0.12f, 0.12f, 0.12f) },
            new SpeciesInfo { id = SpeciesId.GoldenringedDragonfly, key = "sp_goldenringed_dragonfly", latin = "Cordulegaster boltonii", color = new Color(0.12f, 0.12f, 0.1f) },
            new SpeciesInfo { id = SpeciesId.GriffonVulture, key = "sp_griffon_vulture", latin = "Gyps fulvus", color = new Color(0.75f, 0.62f, 0.45f) },
            new SpeciesInfo { id = SpeciesId.RainbowHummingbird, key = "sp_rainbow_hummingbird", latin = "Iridotrochilus loomae (espèce imaginaire)", color = new Color(0.4f, 0.85f, 0.7f) },
            new SpeciesInfo { id = SpeciesId.PeregrineFalcon, key = "sp_peregrine_falcon", latin = "Falco peregrinus", color = new Color(0.4f, 0.45f, 0.55f) },
            new SpeciesInfo { id = SpeciesId.Capercaillie, key = "sp_capercaillie", latin = "Tetrao urogallus", color = new Color(0.15f, 0.15f, 0.18f) },
            new SpeciesInfo { id = SpeciesId.TengmalmsOwl, key = "sp_tengmalms_owl", latin = "Aegolius funereus", color = new Color(0.5f, 0.4f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.RedDeer, key = "sp_red_deer", latin = "Cervus elaphus", color = new Color(0.62f, 0.4f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Octopus, key = "sp_octopus", latin = "Octopus vulgaris", color = new Color(0.78f, 0.45f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.CrystalFish, key = "sp_crystal_fish", latin = "Crystallichthys loomae (espèce imaginaire)", color = new Color(0.55f, 0.95f, 1f) },
            new SpeciesInfo { id = SpeciesId.GrassSnake, key = "sp_grass_snake", latin = "Natrix helvetica", color = new Color(0.4f, 0.48f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.WallLizard, key = "sp_wall_lizard", latin = "Podarcis muralis", color = new Color(0.55f, 0.48f, 0.32f) },
            new SpeciesInfo { id = SpeciesId.Robin, key = "sp_robin", latin = "Erithacus rubecula", color = new Color(0.95f, 0.45f, 0.15f) },
            new SpeciesInfo { id = SpeciesId.Hedgehog, key = "sp_hedgehog", latin = "Erinaceus europaeus", color = new Color(0.55f, 0.42f, 0.3f) },
            new SpeciesInfo { id = SpeciesId.Wagtail, key = "sp_wagtail", latin = "Motacilla cinerea", color = new Color(0.98f, 0.88f, 0.25f) },
            new SpeciesInfo { id = SpeciesId.Crayfish, key = "sp_crayfish", latin = "Austropotamobius pallipes", color = new Color(0.5f, 0.42f, 0.28f) },
            new SpeciesInfo { id = SpeciesId.Woodpecker, key = "sp_woodpecker", latin = "Dendrocopos major", color = new Color(0.85f, 0.1f, 0.1f) },
            new SpeciesInfo { id = SpeciesId.StagBeetle, key = "sp_stag_beetle", latin = "Lucanus cervus", color = new Color(0.5f, 0.2f, 0.1f) },
        };

        /// <summary>Espèces à découvrir dans le niveau en cours.</summary>
        public static SpeciesInfo[] All { get; private set; } = (SpeciesInfo[])Catalog.Clone();

        /// <summary>Espèces rares du niveau (bonus : étoiles 2 et 3, pas nécessaires pour réussir le niveau).</summary>
        public static SpeciesInfo[] Rare { get; private set; } = new SpeciesInfo[0];

        public static void SetSpecies(SpeciesId[] ids, SpeciesId[] rare = null)
        {
            var list = new List<SpeciesInfo>();
            foreach (var id in ids) foreach (var s in Catalog) if (s.id == id) list.Add(s);
            All = list.ToArray();
            var rl = new List<SpeciesInfo>();
            if (rare != null) foreach (var id in rare) foreach (var s in Catalog) if (s.id == id && !list.Contains(s)) rl.Add(s);
            Rare = rl.ToArray();
            Found.Clear();
            FoundRare.Clear();
        }

        /// <summary>Garde-fou : retire une espèce obligatoire qui n'a aucun animal dans le niveau (sinon le niveau ne peut pas être fini).</summary>
        public static void RemoveRequired(SpeciesId id)
        {
            if (All.Length <= 1) return; // on ne vide jamais complètement la liste
            var list = new List<SpeciesInfo>(All);
            if (list.RemoveAll(s => s.id == id) == 0) return;
            All = list.ToArray();
            Found.Remove(id);
            ResultChanged?.Invoke();
            if (All.Length > 0 && IsComplete) Completed?.Invoke();
        }

        static bool InRare(SpeciesId id)
        {
            foreach (var s in Rare) if (s.id == id) return true;
            return false;
        }

        static readonly HashSet<SpeciesId> FoundRare = new HashSet<SpeciesId>();
        public static int RareCount => FoundRare.Count;
        public static int RareTotal => Rare.Length;
        public static bool IsRareFound(SpeciesId id) => FoundRare.Contains(id);
        public static IEnumerable<SpeciesId> AllFound { get { foreach (var f in Found) yield return f; foreach (var f in FoundRare) yield return f; } }
        public static int Stars => LoomaProgress.ComputeStars(Count, Total, RareCount, RareTotal);

        public static bool InLevel(SpeciesId id)
        {
            foreach (var s in All) if (s.id == id) return true;
            return false;
        }

        static readonly HashSet<SpeciesId> Found = new HashSet<SpeciesId>();

        public static event Action<SpeciesInfo> Discovered;
        public static event Action Completed;

        public static int Count => Found.Count;
        public static int Total => All.Length;
        public static bool IsFound(SpeciesId id) => Found.Contains(id);
        public static bool IsComplete => Found.Count >= All.Length;

        public static SpeciesInfo Info(SpeciesId id)
        {
            foreach (var s in Catalog) if (s.id == id) return s;
            return Catalog[0];
        }

        public static event Action ResultChanged;

        public static void Discover(SpeciesId id)
        {
            bool main = InLevel(id);
            if (main ? !Found.Add(id) : (!InRare(id) || !FoundRare.Add(id))) return; // animal de décor, ou déjà trouvé
            LoomaProgress.AddSpecies(id);
            Discovered?.Invoke(Info(id));
            if (main && IsComplete) Completed?.Invoke();
            ResultChanged?.Invoke();
        }

        public static void Reset() { Found.Clear(); FoundRare.Clear(); }

        // ---- Découvertes bonus (plongée) : espèces hors de la liste du niveau. Carnet + Éclats, sans changer les étoiles.
        static readonly HashSet<SpeciesId> FoundBonus = new HashSet<SpeciesId>();
        public const int BonusShards = 5;
        public static bool IsBonusFound(SpeciesId id) => FoundBonus.Contains(id);
        public static void ClearBonus() => FoundBonus.Clear();

        /// <summary>Découvre une espèce vue en plongée. Si elle fait partie du niveau, elle compte normalement.</summary>
        public static void DiscoverBonus(SpeciesId id)
        {
            if (InLevel(id) || InRare(id)) { Discover(id); return; }
            if (!FoundBonus.Add(id)) return;
            if (!LoomaProgress.HasSpecies(id)) LoomaProgress.AddShards(BonusShards); // première fois dans le carnet
            LoomaProgress.AddSpecies(id);
            Discovered?.Invoke(Info(id));
        }
    }

    /// <summary>Base des animaux : un collider « déclencheur » pour être touché, et une réaction.</summary>
    public abstract class LoomaCreature : MonoBehaviour
    {
        public SpeciesId species;

        protected void AddTouchCollider(float radius)
        {
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = radius;
        }

        /// <summary>Appelé quand le joueur touche l'animal.</summary>
        public virtual void OnTouched()
        {
            LoomaDiscovery.Discover(species);
        }
    }
}
