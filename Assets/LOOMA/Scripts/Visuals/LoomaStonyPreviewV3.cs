using UnityEngine;

namespace Looma
{
    // Seule la scène de vitrine v3 reçoit ce composant. Le comportement de LoomaFrog reste en place.
    [DefaultExecutionOrder(300)]
    public sealed class LoomaStonyPreviewV3 : MonoBehaviour
    {
        public int ReplacedFrogs { get; private set; }

        void Start()
        {
            var level = GetComponent<LoomaLevel>();
            if (level == null || level.universe != "stony" || level.levelNumber != 1) return;
            var model = Resources.Load<GameObject>("StudioStonyV3/Stony_Frog_v3");
            if (model == null) { Debug.LogError("[LOOMA] Grenouille v3 introuvable."); return; }
            foreach (var frog in GetComponentsInChildren<LoomaFrog>(true))
            {
                var filter = frog.GetComponentInChildren<MeshFilter>(true);
                if (filter == null || filter.sharedMesh == null) continue;
                var original = filter.GetComponent<MeshRenderer>();
                if (original == null) continue;
                Bounds target = filter.sharedMesh.bounds;
                var instance = Instantiate(model, filter.transform, false);
                instance.name = "Grenouille Stony v3";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                if (!LocalBounds(instance.transform, out Bounds source)) { Destroy(instance); continue; }
                Vector3 size = source.size;
                if (size.x < .001f || size.y < .001f || size.z < .001f) { Destroy(instance); continue; }
                Vector3 scale = new Vector3(target.size.x / size.x, target.size.y / size.y, target.size.z / size.z);
                instance.transform.localScale = scale;
                instance.transform.localPosition = target.center - Vector3.Scale(source.center, scale);
                original.enabled = false;
                ReplacedFrogs++;
            }
        }

        static bool LocalBounds(Transform root, out Bounds bounds)
        {
            bounds = new Bounds();
            bool found = false;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var b = filter.sharedMesh.bounds;
                var matrix = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i=0; i<8; i++)
                {
                    var p = b.center + Vector3.Scale(b.extents,
                        new Vector3((i&1)==0 ? -1 : 1, (i&2)==0 ? -1 : 1, (i&4)==0 ? -1 : 1));
                    p = matrix.MultiplyPoint3x4(p);
                    if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return found;
        }
    }
}
