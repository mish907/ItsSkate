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

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(A, B);
        }
    }
}
