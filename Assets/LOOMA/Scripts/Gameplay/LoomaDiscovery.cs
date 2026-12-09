using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public enum SpeciesId { Frog, Minnow, Trout, Dragonfly, Butterfly, Snail, Kingfisher, Turtle, Salamander, Heron, Otter, Squirrel, Shrimp }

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
        };

        /// <summary>Espèces à découvrir dans le niveau en cours.</summary>
        public static SpeciesInfo[] All { get; private set; } = (SpeciesInfo[])Catalog.Clone();

        public static void SetSpecies(SpeciesId[] ids)
        {
            var list = new List<SpeciesInfo>();
            foreach (var id in ids) foreach (var s in Catalog) if (s.id == id) list.Add(s);
            All = list.ToArray();
            Found.Clear();
        }

        static bool InLevel(SpeciesId id)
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

        public static void Discover(SpeciesId id)
        {
            if (!InLevel(id) || !Found.Add(id)) return; // animal de décor (pas à découvrir ici)
            Discovered?.Invoke(Info(id));
            if (IsComplete) Completed?.Invoke();
        }

        public static void Reset() => Found.Clear();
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
