using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Caméra rapprochée des niveaux (choix validé : isométrique sur la carte, rapprochée dans les niveaux).
    /// Vue en trois-quarts plongeante sur le bassin, léger mouvement « respiration », zoom et déplacement limités.
    /// </summary>
    public class LoomaCameraRig : MonoBehaviour
    {
        public Vector3 target = new Vector3(0.6f, 0f, -0.8f);
        public float yaw = -18f;
        public float pitch = 42f;
        public float distance = 11f;
        public float minDistance = 6.5f;
        public float maxDistance = 17f;
        public Vector2 panMin = new Vector2(-7f, -5.5f);
        public Vector2 panMax = new Vector2(7f, 7.5f);
        public float breathing = 0.12f;

        /// <summary>Champ vertical : 38° en paysage ; en portrait (le jeu se joue à la verticale) on l'ouvre et on recule
        /// pour garder le bassin entier en largeur, et la caméra plonge un peu plus pour montrer le diorama de haut en bas.</summary>
        public float landscapeFov = 38f;
        public float portraitFov = 58f;
        public float portraitPitchBonus = 7f;

        float Aspect => _cam != null && _cam.aspect > 0.01f ? _cam.aspect : (float)Screen.width / Mathf.Max(1, Screen.height);
        bool Portrait => Aspect < 1f;
        float Fov => Portrait ? portraitFov : landscapeFov;

        /// <summary>Recul supplémentaire pour voir la même largeur qu'en paysage (borné pour rester proche des animaux).</summary>
        float DistanceScale
        {
            get
            {
                if (!Portrait) return 1f;
                float wantHalf = Mathf.Tan(landscapeFov * 0.5f * Mathf.Deg2Rad) * 1.6f;          // largeur de référence (format ~16:10)
                float haveHalf = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Aspect;
                return Mathf.Clamp(wantHalf / Mathf.Max(haveHalf, 0.01f), 1f, 1.9f);
            }
        }

        Camera _cam;
        Vector3 _targetSmooth;
        float _distSmooth;

        public Camera Camera => _cam;

        public void Init(Camera cam)
        {
            _cam = cam;
            _targetSmooth = target;
            _distSmooth = distance;
            Apply(0f);
        }

        public void Zoom(float factor)
        {
            distance = Mathf.Clamp(distance * factor, minDistance, maxDistance);
        }

        /// <summary>Déplace la vue d'un décalage écran (pixels), comme si on faisait glisser la maquette.</summary>
        public void PanScreen(Vector2 screenDelta)
        {
            if (_cam == null) return;
            float worldPerPixel = 2f * distance * DistanceScale * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(Screen.height, 1);
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = yawRot * Vector3.right;
            Vector3 forward = yawRot * Vector3.forward;
            target -= (right * screenDelta.x + forward * screenDelta.y / Mathf.Sin(pitch * Mathf.Deg2Rad)) * worldPerPixel;
            target.x = Mathf.Clamp(target.x, panMin.x, panMax.x);
            target.z = Mathf.Clamp(target.z, panMin.y, panMax.y);
        }

        void LateUpdate()
        {
            Apply(Time.deltaTime);
        }

        void Apply(float dt)
        {
            if (_cam == null) return;
            float k = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 6f);
            _targetSmooth = Vector3.Lerp(_targetSmooth, target, k);
            _distSmooth = Mathf.Lerp(_distSmooth, distance, k);

            float t = Time.time;
            float y = yaw + Mathf.Sin(t * 0.13f) * 1.6f * breathing / 0.12f;
            float p = pitch + Mathf.Sin(t * 0.17f + 1.3f) * 0.8f * breathing / 0.12f;
            // Plus on zoome, plus la caméra se redresse un peu (vue plus « à hauteur d'animal »)
            float zoom01 = Mathf.InverseLerp(minDistance, maxDistance, _distSmooth);
            p = Mathf.Lerp(p - 8f, p + 6f, zoom01);
            if (Portrait) p += portraitPitchBonus;
            _cam.fieldOfView = Fov;

            Quaternion rot = Quaternion.Euler(p, y, 0f);
            Vector3 pos = _targetSmooth + Vector3.up * 0.4f - rot * Vector3.forward * (_distSmooth * DistanceScale);
            _cam.transform.SetPositionAndRotation(pos, rot);
        }
    }
}
