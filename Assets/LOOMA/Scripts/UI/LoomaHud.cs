using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// HUD des niveaux. Garde l'état du jeu (fiche de découverte, fin de niveau, images/s) et les zones d'interface
    /// où les gestes sont ignorés ; le dessin est fait par <see cref="LoomaHudUI"/> sur le design system LOOMA.
    /// </summary>
    public class LoomaHud : MonoBehaviour
    {
        static readonly List<Rect> UiRects = new List<Rect>();
        /// <summary>Zones d'interface d'autres composants (boutons de pouvoirs), en pixels écran IMGUI : les gestes y sont ignorés.</summary>
        public static readonly List<Rect> ExternalRects = new List<Rect>();

        LoomaHudUI _ui;
        float _fpsAccum; int _fpsFrames;

        /// <summary>Vrai si le jeu est en pause (fenêtre de pause ouverte).</summary>
        public static bool Paused { get; private set; }
        /// <summary>Vrai si une fenêtre (pause, personnage retrouvé, victoire) couvre le jeu : les autres boutons se cachent.</summary>
        public static bool ModalOpen { get; private set; }

        public static bool IsOverUI(Vector2 screenPos)
        {
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y);
            foreach (var r in LoomaHelpers.UiRects) if (r.Contains(p)) return true; // bouton « Va chercher ! » et sa liste
            foreach (var r in UiRects) if (r.Contains(p)) return true;
            foreach (var r in ExternalRects) if (r.Contains(p)) return true;
            foreach (var r in LoomaDive.UiRects) if (r.Contains(p)) return true; // boutons Plonger / Remonter
            foreach (var r in LoomaCameraControls.UiRects) if (r.Contains(p)) return true; // rotation à 360° et boussole
            return false;
        }

        LoomaHudUI UI => _ui ?? (_ui = new LoomaHudUI(r => UiRects.Add(r)));

        void OnEnable()
        {
            LoomaDiscovery.Discovered += OnDiscovered;
            LoomaDiscovery.Completed += OnCompleted;
        }

        void OnDisable()
        {
            LoomaDiscovery.Discovered -= OnDiscovered;
            LoomaDiscovery.Completed -= OnCompleted;
            UiRects.Clear();
            UI.Cleanup();
            Paused = false; ModalOpen = false;
        }

        void OnDiscovered(SpeciesInfo s)
        {
            UI.Card = s; UI.CardTimer = LoomaHudUI.CardDuration;
            UI.CheckCharacters(); // une découverte peut terminer la mission d'un personnage
        }

        void OnCompleted() { UI.CompleteShown = true; }

        void Update()
        {
            var ui = UI;
            ui.CardTimer -= Time.unscaledDeltaTime;
            _fpsAccum += Time.unscaledDeltaTime; _fpsFrames++;
            if (_fpsAccum >= 0.5f) { ui.Fps = _fpsFrames / _fpsAccum; _fpsAccum = 0f; _fpsFrames = 0; }
            Paused = ui.Paused;
            ModalOpen = ui.HasModal;
        }

        void OnApplicationPause(bool pause)
        {
            if (pause && !UI.CompleteShown) UI.SetPaused(true); // retour sur l'appli : le jeu attend en pause
        }

        void OnGUI()
        {
            UiRects.Clear();
            GUI.depth = 5;
            UI.OnGUI();
        }
    }
}
