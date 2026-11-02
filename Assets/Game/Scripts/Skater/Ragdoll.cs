using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// A physics ragdoll copied from the rig's current pose when the skater bails.
    /// It adds up how hard the body hits things: that's the slam score.
    /// </summary>
    public class Ragdoll : MonoBehaviour
    {
        const int RagdollLayer = 2;   // "Ignore Raycast": the skater's ground and camera rays skip it

        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        Rigidbody hips;
        float slam;

        public int SlamScore => Mathf.RoundToInt(slam * 6f);
        public Vector3 Center => hips != null ? hips.position : transform.position;

        public void AddImpact(float impulse)
        {
            if (impulse > 2f) slam += impulse;
        }

        public static Ragdoll Spawn(SkaterRig rig, Vector3 velocity)
        {
            var root = new GameObject("Ragdoll");
            var rd = root.AddComponent<Ragdoll>();
            var parts = new Rigidbody[rig.Segments.Count];
            var colliders = new List<Collider>();

            for (int i = 0; i < rig.Segments.Count; i++)
            {
                SkaterRig.Segment s = rig.Segments[i];
                var go = new GameObject("Ragdoll " + s.Name) { layer = RagdollLayer };
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(s.T.position, s.T.rotation);
                CopyVisuals(s.T, go.transform);

                Collider col;
                if (s.Capsule)
                {
                    var c = go.AddComponent<CapsuleCollider>();
                    c.direction = 1;
                    c.center = new Vector3(0f, -s.Length * 0.5f, 0f);
                    c.height = s.Length;
                    c.radius = s.Width * 0.5f;
                    col = c;
                }
                else
                {
                    var c = go.AddComponent<BoxCollider>();
                    c.center = s.BoxCenter;
                    c.size = s.BoxSize;
                    col = c;
                }
                colliders.Add(col);

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = s.Mass;
                rb.linearDamping = 0.05f;
                rb.angularDamping = 0.8f;
                rb.solverIterations = 12;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.linearVelocity = velocity + Random.insideUnitSphere * 0.5f;
                rb.angularVelocity = Random.insideUnitSphere * 2f;
                parts[i] = rb;
                rd.bodies.Add(rb);
                go.AddComponent<RagdollPart>().owner = rd;

                if (s.Parent >= 0)
                {
                    var j = go.AddComponent<CharacterJoint>();
                    j.connectedBody = parts[s.Parent];
                    j.anchor = Vector3.zero;
                    j.axis = Vector3.up;
                    j.swingAxis = Vector3.right;
                    j.lowTwistLimit = new SoftJointLimit { limit = -25f };
                    j.highTwistLimit = new SoftJointLimit { limit = 25f };
                    j.swing1Limit = new SoftJointLimit { limit = s.Swing };
                    j.swing2Limit = new SoftJointLimit { limit = s.Swing };
                    j.enableProjection = true;
                }
            }

            // Body parts never push each other apart (keeps the ragdoll from exploding).
            for (int a = 0; a < colliders.Count; a++)
                for (int b = a + 1; b < colliders.Count; b++)
                    Physics.IgnoreCollision(colliders[a], colliders[b]);

            rd.hips = parts[0];
            SkinBody(rig, root.transform, parts);
            rd.ThrowBoard(rig, velocity, colliders);
            return rd;
        }

        // The rig's skinned body, now hanging off the ragdoll's parts. Bones that aren't parts themselves
        // (chest, hands, hair) ride along on theirs, keeping where they were at the moment of the bail.
        static void SkinBody(SkaterRig rig, Transform root, Rigidbody[] parts)
        {
            if (rig.Human != null)
            {
                rig.Human.SkinOnto(rig, root, parts, RagdollLayer);
                return;
            }
            if (rig.Body == null || rig.Body.sharedMesh == null) return;
            var bones = new Transform[rig.Bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                int seg = rig.BoneSegment[b];
                Transform segT = rig.Segments[seg].T, part = parts[seg].transform;
                Transform bone = rig.Bones[b];
                if (bone == segT)
                {
                    bones[b] = part;
                    continue;
                }
                var t = new GameObject("Ragdoll " + bone.name).transform;
                t.SetParent(part, false);
                t.localPosition = segT.InverseTransformPoint(bone.position);
                t.localRotation = Quaternion.Inverse(segT.rotation) * bone.rotation;
                bones[b] = t;
            }
            var go = new GameObject("Ragdoll Body") { layer = RagdollLayer };
            go.transform.SetParent(root, false);
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = rig.Body.sharedMesh;
            smr.sharedMaterials = rig.Body.sharedMaterials;
            smr.bones = bones;
            smr.rootBone = parts[0].transform;
            smr.localBounds = rig.Body.localBounds;
        }

        // Copies the "Vis" meshes under a rig part. The board's trucks and wheels sit deeper down
        // (deep = true); a body part only owns its direct children (its child joints are other parts).
        static void CopyVisuals(Transform from, Transform to, bool deep = false)
        {
            foreach (MeshRenderer mr in from.GetComponentsInChildren<MeshRenderer>())
            {
                Transform child = mr.transform;
                if (!deep && child.parent != from) continue;
                if (!child.name.StartsWith("Vis")) continue;
                var mf = child.GetComponent<MeshFilter>();
                if (mf == null) continue;
                var v = new GameObject(child.name) { layer = RagdollLayer };
                v.transform.SetParent(to, false);
                v.transform.localPosition = from.InverseTransformPoint(child.position);
                v.transform.localRotation = Quaternion.Inverse(from.rotation) * child.rotation;
                v.transform.localScale = child.lossyScale;   // the rig's joints themselves aren't scaled
                v.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                v.AddComponent<MeshRenderer>().sharedMaterial = mr.sharedMaterial;
            }
        }

        void ThrowBoard(SkaterRig rig, Vector3 velocity, List<Collider> bodyColliders)
        {
            var go = new GameObject("Ragdoll Board") { layer = RagdollLayer };
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(rig.BoardPivot.position, rig.BoardPivot.rotation);
            CopyVisuals(rig.BoardPivot, go.transform, true);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.02f, 0f);
            col.size = new Vector3(0.22f, 0.09f, 0.82f);
            foreach (var c in bodyColliders) Physics.IgnoreCollision(col, c);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 2.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = velocity * 1.1f + Vector3.up * 1.5f;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }
    }
}
