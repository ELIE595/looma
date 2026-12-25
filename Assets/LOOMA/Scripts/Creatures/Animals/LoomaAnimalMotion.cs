using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Anime un animal vedette d'après son déplacement réel : foulée au rythme de la marche, queue et nageoires qui ondulent,
    /// ailes ouvertes en vol. Les scripts de comportement n'ont rien à faire, sauf pour pencher un long cou (Bend).
    /// </summary>
    public class LoomaAnimalMotion : MonoBehaviour
    {
        /// <summary>Cou penché vers le sol, de 0 (droit) à 1.</summary>
        public float Bend;

        LoomaAnimal _animal;
        float _size, _stride, _swim, _amount, _fold, _beat;
        bool _leaps;
        Vector3 _last;
        Renderer _body;
        Transform _wingL, _wingR;
        Renderer _wingRendL, _wingRendR;
        MaterialPropertyBlock _mpb;

        /// <summary>Branche l'animation sur le corps déjà créé dans go. leaps : pattes tendues pendant les bonds (grenouilles).</summary>
        public static LoomaAnimalMotion Add(GameObject go, LoomaAnimal animal, float size, bool leaps = false)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh != animal.body) continue;
                var m = go.AddComponent<LoomaAnimalMotion>();
                m._animal = animal; m._size = size; m._leaps = leaps;
                m._body = mf.GetComponent<Renderer>();
                m._mpb = new MaterialPropertyBlock();
                m._last = go.transform.position;
                m._swim = Random.value * 6f;
                if (animal.wing != null && animal.foldedInBody)
                {
                    m._wingR = m.MakeWing(mf.transform, animal.wing, out m._wingRendR);
                    m._wingL = m.MakeWing(mf.transform, animal.wingL, out m._wingRendL);
                }
                return m;
            }
            return null;
        }

        Transform MakeWing(Transform parent, Mesh mesh, out Renderer rend)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, _animal.wingY, _animal.wingZ) * _size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = LoomaAnimalSkin.Wing(_animal);
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.enabled = false;
            return go.transform;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            Vector3 v = (transform.position - _last) / dt;
            _last = transform.position;
            float flat = new Vector2(v.x, v.z).magnitude, speed = v.magnitude;
            if (speed > 12f) flat = speed = 0f; // replacé d'un coup ailleurs

            bool fly = _wingR != null && speed > 1.1f;
            bool drop = fly && v.y < -2.5f; // plongeon : ailes fermées
            _fold = Mathf.MoveTowards(_fold, fly || (_leaps && speed > 1f) ? 1f : 0f, dt * 6f);
            Stride(ref _stride, ref _amount, flat * (1f - _fold), _animal.hip * _size, dt);
            _swim = Mathf.Repeat(_swim + dt * SwimRate(speed, _size), Mathf.PI * 20f);

            float w = _animal.flaps ? Mathf.Sin(_swim * 0.6f) : _fold;
            if (_animal.bends && Bend > 0f && _fold < 0.05f) w = -1f - Mathf.Clamp01(Bend);
            _mpb.SetVector(LoomaAnimalSkin.Anim, new Vector4(_stride, _amount, _swim, w));
            _body.SetPropertyBlock(_mpb);

            if (_wingR == null) return;
            bool open = fly && !drop;
            if (_wingRendR.enabled != open) _wingRendR.enabled = _wingRendL.enabled = open;
            if (!open) return;
            _beat += dt * BeatRate(_size) * Mathf.PI * 2f;
            float a = Mathf.Sin(_beat) * 48f + 6f;
            _wingR.localRotation = Quaternion.Euler(0f, 0f, a);
            _wingL.localRotation = Quaternion.Euler(0f, 0f, -a);
            _mpb.SetVector(LoomaAnimalSkin.Anim, new Vector4(0f, 0f, 0f, WingLag(_beat)));
            _wingRendR.SetPropertyBlock(_mpb);
            _wingRendL.SetPropertyBlock(_mpb);
        }

        // ------------------------------------------------------------------ Rythmes, partagés avec la faune d'ambiance

        /// <summary>Foulée : la patte posée recule à la vitesse du sol, donc pas de glissade tant que l'animal ne file pas.</summary>
        public static void Stride(ref float phase, ref float amount, float speed, float hip, float dt)
        {
            if (hip < 1e-4f) { amount = 0f; return; }
            float want = Mathf.Clamp01(speed / (hip * 0.9f));
            amount = Mathf.MoveTowards(amount, want, dt * 5f);
            phase += Mathf.Min(24f, speed * Mathf.PI / (0.84f * hip * Mathf.Max(0.35f, amount))) * dt;
            if (phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;
        }

        /// <summary>Ondulation en radians par seconde : lente au repos, plus vive avec la vitesse, plus lente chez les grands.</summary>
        public static float SwimRate(float speed, float size) => 1.8f + Mathf.Min(15f, 7f * speed / Mathf.Max(0.08f, size));

        /// <summary>Battements par seconde : mésange rapide, grue lente.</summary>
        public static float BeatRate(float size) => Mathf.Clamp(10f * Mathf.Pow(0.15f / Mathf.Max(0.02f, size), 0.85f), 1.8f, 12f);

        /// <summary>Le bout de l'aile suit avec un temps de retard.</summary>
        public static float WingLag(float beat) => -Mathf.Cos(beat) * 0.55f;
    }
}
