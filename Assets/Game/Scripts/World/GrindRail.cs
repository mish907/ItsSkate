using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// A straight grindable line (rail top, ledge top, curb edge) in world space.
    /// The skater looks these up when it comes down near one.
    /// </summary>
    public class GrindRail : MonoBehaviour
    {
        public static readonly List<GrindRail> All = new List<GrindRail>();

        public Vector3 A, B;
        public string Kind = "Rail";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Adds a grind line between two points given in <paramref name="parent"/>'s space.</summary>
        public static GrindRail Add(Transform parent, Vector3 localA, Vector3 localB, string kind)
        {
            var go = new GameObject("Grind " + kind);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<GrindRail>();
            r.A = parent.TransformPoint(localA);
            r.B = parent.TransformPoint(localB);
            r.Kind = kind;
            return r;
        }

        /// <summary>
        /// Cuts the grind lines under a finished map where something solid sits on them (a kerb running under a
        /// building or a raised yard, a ledge under the wall between two places): the skater would snap onto a grind
        /// that can't be seen or reached. What's left of a line in the open stays, if it's 0.5 m or longer.
        /// </summary>
        public static void TrimBuried(Transform root)
        {
            Physics.SyncTransforms();
            const float Step = 0.25f;
            foreach (GrindRail r in root.GetComponentsInChildren<GrindRail>(true))
            {
                float len = (r.B - r.A).magnitude;
                if (len < 0.01f) continue;
                int n = Mathf.Max(2, Mathf.CeilToInt(len / Step) + 1);
                var open = new bool[n];
                bool anyBuried = false;
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = Vector3.Lerp(r.A, r.B, i / (float)(n - 1));
                    open[i] = !Physics.CheckSphere(p + Vector3.up * 0.4f, 0.12f, ~0, QueryTriggerInteraction.Ignore);
                    anyBuried |= !open[i];
                }
                if (!anyBuried) continue;
                for (int i = 0; i < n; )
                {
                    if (!open[i]) { i++; continue; }
                    int j = i;
                    while (j + 1 < n && open[j + 1]) j++;
                    Vector3 a = Vector3.Lerp(r.A, r.B, i / (float)(n - 1)), b = Vector3.Lerp(r.A, r.B, j / (float)(n - 1));
                    if ((b - a).magnitude >= 0.5f)
                    {
                        Transform parent = r.transform.parent;
                        Add(parent, parent.InverseTransformPoint(a), parent.InverseTransformPoint(b), r.Kind);
                    }
                    i = j + 1;
                }
                if (Application.isPlaying) Destroy(r.gameObject);
                else DestroyImmediate(r.gameObject);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(A, B);
        }
    }
}
