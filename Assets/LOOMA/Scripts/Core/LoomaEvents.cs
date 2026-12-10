using System;
using UnityEngine;

namespace Looma
{
    /// <summary>Événements de gestes partagés par l'eau, les animaux, les plantes, le son et l'interface.</summary>
    public static class LoomaEvents
    {
        /// <summary>Toucher bref. point = monde, onWater = sur l'eau.</summary>
        public static event Action<Vector3, bool> Tapped;
        /// <summary>Appui long relâché : vague. strength = 0..1 selon la durée de l'appui.</summary>
        public static event Action<Vector3, float, bool> WaveReleased;
        /// <summary>Glisser : courant. velocity = vitesse du doigt projetée sur le sol (m/s).</summary>
        public static event Action<Vector3, Vector3, bool> Dragged;

        /// <summary>Le doigt frôle le monde en faisant glisser la carte : plantes et animaux proches réagissent (force 0..1).</summary>
        public static event Action<Vector3, float> Brushed;
        public static void RaiseBrush(Vector3 p, float strength) => Brushed?.Invoke(p, strength);

        public static void RaiseTap(Vector3 p, bool onWater) => Tapped?.Invoke(p, onWater);
        public static void RaiseWave(Vector3 p, float strength, bool onWater) => WaveReleased?.Invoke(p, strength, onWater);
        public static void RaiseDrag(Vector3 p, Vector3 velocity, bool onWater) => Dragged?.Invoke(p, velocity, onWater);
    }
}
