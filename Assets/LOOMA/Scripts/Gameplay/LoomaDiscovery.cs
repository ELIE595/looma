using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public enum SpeciesId { Frog, Minnow, Trout, Dragonfly, Butterfly, Snail }

    /// <summary>Fiche courte d'une espèce pour le prototype (la fiche complète vit dans LOOMA_WORLD_DATABASE.json).</summary>
    public struct SpeciesInfo
    {
        public SpeciesId id;
        public string key;
        public string latin;
        public Color color;
    }

    /// <summary>
    /// Boucle de jeu du prototype : découvrir les 6 espèces du niveau en les touchant.
    /// </summary>
    public static class LoomaDiscovery
    {
        public static readonly SpeciesInfo[] All =
        {
            new SpeciesInfo { id = SpeciesId.Frog, key = "sp_frog", latin = "Pelophylax", color = new Color(0.45f, 0.75f, 0.30f) },
            new SpeciesInfo { id = SpeciesId.Minnow, key = "sp_minnow", latin = "Phoxinus phoxinus", color = new Color(0.75f, 0.78f, 0.70f) },
            new SpeciesInfo { id = SpeciesId.Trout, key = "sp_trout", latin = "Salmo trutta", color = new Color(0.72f, 0.60f, 0.40f) },
            new SpeciesInfo { id = SpeciesId.Dragonfly, key = "sp_dragonfly", latin = "Anax imperator", color = new Color(0.25f, 0.70f, 0.90f) },
            new SpeciesInfo { id = SpeciesId.Butterfly, key = "sp_butterfly", latin = "Gonepteryx rhamni", color = new Color(1.0f, 0.85f, 0.35f) },
            new SpeciesInfo { id = SpeciesId.Snail, key = "sp_snail", latin = "Cepaea nemoralis", color = new Color(0.85f, 0.70f, 0.40f) },
        };

        static readonly HashSet<SpeciesId> Found = new HashSet<SpeciesId>();

        public static event Action<SpeciesInfo> Discovered;
        public static event Action Completed;

        public static int Count => Found.Count;
        public static int Total => All.Length;
        public static bool IsFound(SpeciesId id) => Found.Contains(id);
        public static bool IsComplete => Found.Count >= All.Length;

        public static SpeciesInfo Info(SpeciesId id)
        {
            foreach (var s in All) if (s.id == id) return s;
            return All[0];
        }

        public static void Discover(SpeciesId id)
        {
            if (!Found.Add(id)) return;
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
