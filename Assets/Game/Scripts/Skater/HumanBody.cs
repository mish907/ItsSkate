using System.Collections.Generic;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// A real person worn instead of the code-built body: one of the Microsoft Rocketbox people in
    /// Resources/Skaters (MIT licence, see ROCKETBOX_LICENSE.txt there), with their own painted skin, hair and
    /// clothes. They have no animation of their own. Every frame they follow the rig's skeleton (SkaterRig's
    /// rider-space pose, already mirrored for goofy): the hips, spine and head turn the same way, and the arms and
    /// legs reach for the same hands and feet with two-bone IK, bending the knees and elbows the same way. The rig's
    /// skeleton is sized from this person (<see cref="Dims"/>), so the hands and feet land where the rig put them.
    /// </summary>
    public class HumanBody
    {
        public struct Person
        {
            public string Folder;
            public bool Female;
        }

        /// <summary>Wardrobe.People[i + 1] names them.</summary>
        public static readonly Person[] People =
        {
            new Person { Folder = "Male_Adult_04" },
            new Person { Folder = "Male_Adult_09" },
            new Person { Folder = "Female_Adult_12", Female = true },
            new Person { Folder = "Female_Adult_08", Female = true },
            new Person { Folder = "Male_Adult_16" },
            new Person { Folder = "Male_Adult_18" },
            new Person { Folder = "Male_Adult_17" },
            new Person { Folder = "Male_Adult_12" },
            new Person { Folder = "Female_Adult_17", Female = true },
        };

        class Limb
        {
            public Transform A, B, C;
            public float La, Lb;
            public Quaternion OffA, OffB, OffC;
            public Quaternion LocalC;   // the end's own rotation off its parent in the bind pose
        }

        public GameObject Root { get; private set; }
        public BodyDims Dims { get; private set; }

        Transform rig;
        static readonly int HeadPosId = Shader.PropertyToID("_HeadPos");
        SkinnedMeshRenderer[] renderers;
        readonly List<Material> materials = new List<Material>();
        Transform pelvis, spine, spine1, spine2, neck, head;
        Material hair;
        Vector3 hairMid;   // the middle of the hair, in the head bone's space
        Quaternion offPelvis, offSpine, offSpine1, offSpine2, offNeck, offHead;
        Vector3 hipMid;   // between the hip joints, in the pelvis' space
        Limb legL, legR, armL, armR;
        // which of the rig's bones each of this person's bones rides with in a ragdoll: a RigBone, and for a limb
        // its side (+1 left, -1 right), as the front limb's bone (the stance decides which side is in front)
        readonly Dictionary<Transform, (int bone, int side)> source = new Dictionary<Transform, (int, int)>();

        // a front limb bone's twin on the back limb (ThighF → ThighB, UpperF → UpperB ...)
        const int BackTwin = RigBone.ThighB - RigBone.ThighF;

        /// <param name="k">Height scale (Wardrobe.HeightScale).</param>
        public static HumanBody Create(Transform rig, int person, float k, int layer)
        {
            Person p = People[Mathf.Clamp(person, 0, People.Length - 1)];
            var prefab = Resources.Load<GameObject>("Skaters/" + p.Folder + "/" + p.Folder);
            if (prefab == null) return null;
            var h = new HumanBody { rig = rig };
            h.Root = Object.Instantiate(prefab, rig, false);
            h.Root.name = "Person";
            Transform root = h.Root.transform;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.Euler(0f, 90f, 0f);   // the file faces +Z; the rider faces rig +X
            root.localScale = Vector3.one * k;
            foreach (Transform t in h.Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            h.Setup(p, k);
            return h;
        }

        void Setup(Person p, float k)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in Root.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            Transform B(string n) => bones.TryGetValue("Bip01 " + n, out Transform t) ? t : null;
            pelvis = B("Pelvis");
            spine = B("Spine");
            spine1 = B("Spine1");
            spine2 = B("Spine2");
            neck = B("Neck");
            head = B("Head");

            // The library's skeleton hangs the thighs off the spine and the shoulders off the neck. Bending the spine
            // or the neck would drag the hips and shoulders with them, so they move to the pelvis and the chest.
            B("L Thigh").SetParent(pelvis, true);
            B("R Thigh").SetParent(pelvis, true);
            B("L Clavicle").SetParent(spine2, true);
            B("R Clavicle").SetParent(spine2, true);

            renderers = Root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer r in renderers)
            {
                r.updateWhenOffscreen = false;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.sharedMaterials = MakeMaterials(p.Folder, r.sharedMesh.subMeshCount);
            }

            // ----- measured in the bind pose: the rig's skeleton gets these proportions -----
            Vector3 P(Transform t) => rig.InverseTransformPoint(t.position);
            Transform lThigh = B("L Thigh"), lCalf = B("L Calf"), lFoot = B("L Foot"), lUpper = B("L UpperArm"),
                lFore = B("L Forearm"), lHand = B("L Hand");
            float sy = P(spine).y;
            Dims = new BodyDims
            {
                Female = p.Female,
                K = k,
                W = 1f,
                Head = p.Female ? 0.95f : 1f,
                Ankle = P(lFoot).y,
                Shin = Vector3.Distance(P(lCalf), P(lFoot)),
                Thigh = Vector3.Distance(P(lThigh), P(lCalf)),
                HipHalf = Mathf.Abs(P(lThigh).z),
                HipsUp = Mathf.Max(0f, P(pelvis).y - P(lThigh).y),
                SpineUp = sy - P(pelvis).y,
                ChestUp = P(spine2).y - sy,
                ShoulderUp = P(lUpper).y - sy,
                NeckUp = P(neck).y - sy,
                HeadUp = P(head).y - sy,
                ShoulderHalf = Mathf.Abs(P(lUpper).z),
                UpperArm = Vector3.Distance(P(lUpper), P(lFore)),
                ForeArm = Vector3.Distance(P(lFore), P(lHand)),
                Hand = 0.18f * k,
                Foot = p.Female ? 0.92f : 1f,
            };

            // ----- how each bone sits against the rig's own skeleton in its bind pose -----
            // The rig's spine, head and feet stand square to the rig there, so these are rotations from the rig.
            Quaternion inv = Quaternion.Inverse(rig.rotation);
            // (the middle of the hair: a little above the head bone, which sits at the top of the neck)
            hairMid = head.InverseTransformPoint(head.position + rig.up * (0.11f * k));
            offPelvis = inv * pelvis.rotation;
            offSpine = inv * spine.rotation;
            offSpine1 = inv * spine1.rotation;
            offSpine2 = inv * spine2.rotation;
            offNeck = inv * neck.rotation;
            offHead = inv * head.rotation;
            hipMid = pelvis.InverseTransformPoint((lThigh.position + B("R Thigh").position) * 0.5f);
            Vector3 front = rig.right;
            legL = MakeLimb(lThigh, lCalf, lFoot, front);
            legR = MakeLimb(B("R Thigh"), B("R Calf"), B("R Foot"), front);
            armL = MakeLimb(lUpper, lFore, lHand, -front);   // elbows bend back
            armR = MakeLimb(B("R UpperArm"), B("R Forearm"), B("R Hand"), -front);
            CurlFingers(bones, "L");
            CurlFingers(bones, "R");

            // for the ragdoll
            source[pelvis] = (RigBone.Hips, 0);
            source[spine] = (RigBone.Spine, 0);
            source[spine1] = (RigBone.Spine, 0);
            source[spine2] = (RigBone.Chest, 0);
            source[neck] = (RigBone.Head, 0);
            source[head] = (RigBone.Head, 0);
            foreach (string side in new[] { "L", "R" })
            {
                int s = side == "L" ? 1 : -1;
                source[B(side + " Clavicle")] = (RigBone.Chest, 0);
                source[B(side + " Thigh")] = (RigBone.ThighF, s);
                source[B(side + " Calf")] = (RigBone.ShinF, s);
                source[B(side + " Foot")] = (RigBone.FootF, s);
                source[B(side + " UpperArm")] = (RigBone.UpperF, s);
                source[B(side + " Forearm")] = (RigBone.ForeF, s);
            }
        }

        Material[] MakeMaterials(string folder, int count)
        {
            var template = Resources.Load<Material>("FlickCity_Human");
            Texture2D T(string n) => Resources.Load<Texture2D>("Skaters/" + folder + "/" + n);
            // the library's three materials: clothes and arms, the head, then hair and eyelash cards
            string[] parts = { "body", "head", "opacity" };
            var mats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                string part = parts[Mathf.Min(i, parts.Length - 1)];
                var m = template != null ? new Material(template) : new Material(Shader.Find("FlickCity/Human"));
                m.name = folder + " " + part;
                m.hideFlags = HideFlags.DontSave;
                if (part == "opacity")
                {
                    m.SetTexture("_BaseMap", T("opacity_color"));
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0f);
                    m.SetFloat("_Smoothness", 0.35f);
                    // a firmer cut for the solid part, the rest blended in after the sky by the soft-edge pass
                    m.SetFloat("_Cutoff", 0.55f);
                    m.renderQueue = 2501;
                    hair = m;
                }
                else
                {
                    m.SetShaderPassEnabled("SRPDefaultUnlit", false);
                    m.SetTexture("_BaseMap", T(part + "_color"));
                    m.SetTexture("_BumpMap", T(part + "_normal"));
                    m.SetTexture("_SpecMap", T(part + "_specular"));
                    m.SetFloat("_Skin", part == "head" ? 1f : 0.25f);
                }
                materials.Add(m);
                mats[i] = m;
            }
            return mats;
        }

        Limb MakeLimb(Transform a, Transform b, Transform c, Vector3 bend)
        {
            return new Limb
            {
                A = a, B = b, C = c,
                La = Vector3.Distance(a.position, b.position),
                Lb = Vector3.Distance(b.position, c.position),
                OffA = Quaternion.Inverse(Quaternion.LookRotation(b.position - a.position, bend)) * a.rotation,
                OffB = Quaternion.Inverse(Quaternion.LookRotation(c.position - b.position, bend)) * b.rotation,
                OffC = Quaternion.Inverse(rig.rotation) * c.rotation,
                LocalC = c.localRotation,
            };
        }

        // The library's hands are flat and open; curl the fingers in a little toward the palm, the way a relaxed
        // hand hangs. (Their local rotations then carry the curl wherever the hand goes.)
        void CurlFingers(Dictionary<string, Transform> bones, string side)
        {
            Vector3 palm = -rig.up;
            for (int f = 0; f <= 4; f++)
            {
                float[] curl = f == 0 ? new[] { 8f, 12f, 10f } : new[] { 18f, 28f, 22f };
                for (int j = 0; j < 3; j++)
                {
                    string n = "Bip01 " + side + " Finger" + f + (j == 0 ? "" : j.ToString());
                    if (!bones.TryGetValue(n, out Transform t)) continue;
                    Transform next = t.childCount > 0 ? t.GetChild(0) : null;
                    Vector3 dir = next != null ? next.position - t.position : t.position - t.parent.position;
                    Vector3 axis = Vector3.Cross(dir, palm);
                    if (axis.sqrMagnitude < 1e-8f) continue;
                    t.rotation = Quaternion.AngleAxis(curl[j], axis.normalized) * t.rotation;
                }
            }
        }

        /// <summary>Follows the rig's skeleton (its skinned bones, mirrored for goofy).</summary>
        public void Pose(Transform[] bones, bool goofy)
        {
            Quaternion hips = bones[RigBone.Hips].rotation, sp = bones[RigBone.Spine].rotation,
                ch = bones[RigBone.Chest].rotation, hd = bones[RigBone.Head].rotation;
            pelvis.rotation = hips * offPelvis;
            Vector3 hipMidRig = (bones[RigBone.ThighF].position + bones[RigBone.ThighB].position) * 0.5f;
            pelvis.position += hipMidRig - pelvis.TransformPoint(hipMid);
            spine.rotation = sp * offSpine;
            spine1.rotation = Quaternion.Slerp(sp, ch, 0.5f) * offSpine1;
            spine2.rotation = ch * offSpine2;
            neck.rotation = Quaternion.Slerp(ch, hd, 0.4f) * offNeck;
            head.rotation = hd * offHead;
            if (hair != null)
            {
                Vector3 c = head.TransformPoint(hairMid);
                hair.SetVector(HeadPosId, new Vector4(c.x, c.y, c.z, 1f));
            }

            // the rider faces the hips' +X in both stances (a goofy rig is turned round, not mirrored, there)
            Vector3 facing = hips * Vector3.right;
            // regular riders have the left foot forward, goofy the right
            Limb legF = goofy ? legR : legL, legB = goofy ? legL : legR;
            Limb armF = goofy ? armR : armL, armB = goofy ? armL : armR;
            Reach(armF, bones, RigBone.UpperF, -facing, false);
            Reach(armB, bones, RigBone.UpperB, -facing, false);
            Reach(legF, bones, RigBone.ThighF, facing, true);
            Reach(legB, bones, RigBone.ThighB, facing, true);
        }

        // Two-bone IK onto the rig's limb (its upper bone, the joint after it, the end after that), bending the same way.
        static void Reach(Limb l, Transform[] bones, int upper, Vector3 fallback, bool foot)
        {
            Vector3 sRoot = bones[upper].position, sMid = bones[upper + 1].position, sEnd = bones[upper + 2].position;
            Vector3 root = l.A.position;
            Vector3 d = sEnd - root;
            float dist = Mathf.Clamp(d.magnitude, 0.05f, l.La + l.Lb - 0.001f);
            Vector3 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            Vector3 bend = Vector3.ProjectOnPlane(sMid - (sRoot + sEnd) * 0.5f, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(fallback, dir);
            bend.Normalize();
            float cosA = Mathf.Clamp((l.La * l.La + dist * dist - l.Lb * l.Lb) / (2f * l.La * dist), -1f, 1f);
            Vector3 mid = root + dir * (l.La * cosA) + bend * (l.La * Mathf.Sqrt(1f - cosA * cosA));
            Vector3 end = root + dir * dist;
            l.A.rotation = Quaternion.LookRotation(mid - root, bend) * l.OffA;
            l.B.rotation = Quaternion.LookRotation(end - mid, bend) * l.OffB;
            // feet copy the rig's (standing square in its bind pose too); hands bend at the wrist as much as the rig's
            // do off their forearm (straight off it in the rig's bind pose)
            if (foot) l.C.rotation = bones[upper + 2].rotation * l.OffC;
            else
            {
                l.C.localRotation = l.LocalC;
                l.C.rotation = bones[upper + 2].rotation * Quaternion.Inverse(bones[upper + 1].rotation) * l.C.rotation;
            }
        }

        /// <summary>
        /// For a bail: copies of this person's meshes, skinned to new bones that ride on the ragdoll's parts, each
        /// where it was at the moment of the bail (like Ragdoll.SkinBody does for the code-built body).
        /// </summary>
        public void SkinOnto(SkaterRig skater, Transform ragdoll, Rigidbody[] parts, int layer)
        {
            var made = new Dictionary<Transform, Transform>();
            foreach (SkinnedMeshRenderer r in renderers)
            {
                Transform[] old = r.bones;
                var bones = new Transform[old.Length];
                for (int i = 0; i < old.Length; i++)
                {
                    Transform bone = old[i];
                    if (bone == null) continue;
                    if (!made.TryGetValue(bone, out Transform t))
                    {
                        int seg = skater.BoneSegment[RigBoneOf(bone, skater.Goofy)];
                        Transform segT = skater.Segments[seg].T;
                        t = new GameObject("Ragdoll " + bone.name).transform;
                        t.SetParent(parts[seg].transform, false);
                        t.localPosition = segT.InverseTransformPoint(bone.position);
                        t.localRotation = Quaternion.Inverse(segT.rotation) * bone.rotation;
                        t.localScale = bone.lossyScale;
                        made[bone] = t;
                    }
                    bones[i] = t;
                }
                var go = new GameObject("Ragdoll Person") { layer = layer };
                go.transform.SetParent(ragdoll, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = r.sharedMesh;
                smr.sharedMaterials = r.sharedMaterials;
                smr.bones = bones;
                smr.rootBone = made.TryGetValue(r.rootBone != null ? r.rootBone : pelvis, out Transform rb) ? rb : bones[0];
                smr.localBounds = r.localBounds;
                smr.updateWhenOffscreen = true;
            }
        }

        // The rig bone a bone of this person rides with: its own, or its nearest ancestor's (fingers, face).
        int RigBoneOf(Transform bone, bool goofy)
        {
            for (Transform t = bone; t != null; t = t.parent)
            {
                if (!source.TryGetValue(t, out (int bone, int side) s)) continue;
                int frontSide = goofy ? -1 : 1;   // regular riders have the left side in front
                return s.side == 0 || s.side == frontSide ? s.bone : s.bone + BackTwin;
            }
            return RigBone.Hips;
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root);
            foreach (Material m in materials)
                if (m != null) Object.Destroy(m);
            materials.Clear();
        }
    }
}
