using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Motion capture of a real skater, dropped into Assets/Game/Mocap as FBX files (Mixamo's, say, downloaded without
    /// skin), is baked into a MocapClip in Resources/Mocap with the same name, which SkaterRig plays over its own pose.
    /// Only the bake goes into the game: the FBX files stay out of the build (and out of git, see .gitignore).
    ///
    /// The baking: the clip is played on its own skeleton, and every frame each joint the rig needs is written down in
    /// rider space, measured in leg lengths from the front ankle's spot on the board. The board points the way the front
    /// foot travels over the clip (a clip that stays put: across the hips, which face the toe side); each foot's turn
    /// comes from its ankle and toe, so the file needn't start in a T-pose (Mixamo's "without skin" files don't), and
    /// the body keeps however far it's turned toward the nose (SkaterRig turns it to its own). The front foot is the one that
    /// stays on the board when one foot comes off and touches the ground (a push), else the left (regular), or the
    /// right if the file's name says "goofy". A recording with the right foot in front is mirrored to regular. For a
    /// push, the moments the back foot leaves the board, touches the ground, lifts and gets back on are found from how
    /// high it is, so the rig can stretch the clip to its own push timing.
    ///
    /// A tracked clip (a .json beside them, from a pose tracker run over a video of a real skater: see Tracked) is baked
    /// the same way.
    /// </summary>
    public class MocapImport : AssetPostprocessor
    {
        const string Folder = "Assets/Game/Mocap/";
        const string Out = "Assets/Game/Resources/Mocap";
        const float Fps = 30f;

        bool Ours => assetPath.StartsWith(Folder);

        public override uint GetVersion() => 4;

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            m.animationType = ModelImporterAnimationType.Generic;
            m.importAnimation = true;
            m.animationCompression = ModelImporterAnimationCompression.Off;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.importVisibility = false;
            m.importConstraints = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.optimizeGameObjects = false;
        }

        static bool IsJson(string p) => p.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase);

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string p in imported)
                if (p.StartsWith(Folder) && (p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) || IsJson(p))) Bake(p);
        }

        /// <summary>Bakes every FBX and tracked clip in Assets/Game/Mocap again (Flick City menu, or -executeMethod in batch mode).</summary>
        [MenuItem("Flick City/Bake motion capture")]
        public static void BakeAll()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
                Bake(AssetDatabase.GUIDToAssetPath(guid));
            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { Folder.TrimEnd('/') }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (IsJson(p)) Bake(p);
            }
        }

        /// <summary>
        /// A tracked clip (JSON): a pose tracker run over a video of a real skater gives where each joint is, every frame,
        /// in metres with +Y up (the F slots the left side, B the right, as an FBX's are read), at real-time speed. A
        /// video's camera follows the skater, so it can't say which way the board travels: `along` gives the board's line
        /// toward the left foot. `jump`, if there's one, gives its moments (seconds), found where the video shows them
        /// (the feet over the board as the picture has them), since the tracker's own heights are only about the hips.
        /// </summary>
        [System.Serializable]
        class Tracked
        {
            public float fps = 60f;
            public int frames;
            public bool goofy;
            public float[] along;
            public TrackedJump jump;
            public float[] points;
        }

        [System.Serializable]
        class TrackedJump
        {
            public float crouch, low, takeOff, peak, touch, absorb;
        }

        static void BakeTracked(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            const int J = MocapJoint.Count;
            Tracked t = null;
            try { t = JsonUtility.FromJson<Tracked>(File.ReadAllText(path)); }
            catch (System.Exception e) { Debug.LogError("[Mocap] " + name + ": can't read " + path + " (" + e.Message + ")"); }
            if (t == null || t.frames < 2 || t.fps <= 0f || t.points == null || t.points.Length != t.frames * J * 3)
            {
                Debug.LogError("[Mocap] " + name + ": " + path + " isn't a tracked clip (fps, frames and frames × " + J + " × 3 points)");
                return;
            }
            var world = new Vector3[t.frames * J];
            for (int i = 0; i < world.Length; i++) world[i] = new Vector3(t.points[i * 3], t.points[i * 3 + 1], t.points[i * 3 + 2]);
            float leg = 0f, arm = 0f;
            float D(int f, int p, int q) => Vector3.Distance(world[f * J + p], world[f * J + q]);
            for (int f = 0; f < t.frames; f++)
            {
                leg += (D(f, MocapJoint.HipF, MocapJoint.KneeF) + D(f, MocapJoint.KneeF, MocapJoint.AnkleF)
                        + D(f, MocapJoint.HipB, MocapJoint.KneeB) + D(f, MocapJoint.KneeB, MocapJoint.AnkleB)) * 0.5f;
                arm += (D(f, MocapJoint.ShF, MocapJoint.ElF) + D(f, MocapJoint.ElF, MocapJoint.WrF)
                        + D(f, MocapJoint.ShB, MocapJoint.ElB) + D(f, MocapJoint.ElB, MocapJoint.WrB)) * 0.5f;
            }
            Vector3 along = t.along != null && t.along.Length == 3 ? new Vector3(t.along[0], 0f, t.along[2]) : Vector3.zero;
            TrackedJump j = t.jump != null && t.jump.touch > 0f ? t.jump : null;
            Finish(name, world, t.frames, t.fps, leg / t.frames, arm / t.frames, false, t.goofy || name.ToLowerInvariant().Contains("goofy"),
                   along, j, "tracked");
        }

        // the joints by the names the common skeletons give them (Mixamo, Reallusion CC / ActorCore, 3ds Max biped,
        // Unreal), left side; the right's are the same with Left/L/_l swapped
        static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            { "Hips", new[] { "Hips", "CC_Base_Hip", "Bip01 Pelvis", "pelvis" } },
            { "Spine", new[] { "Spine1", "CC_Base_Spine01", "Bip01 Spine1", "spine_02" } },
            { "Neck", new[] { "Neck", "CC_Base_NeckTwist01", "Bip01 Neck", "neck_01" } },
            { "Head", new[] { "Head", "CC_Base_Head", "Bip01 Head", "head" } },
            { "UpLeg", new[] { "LeftUpLeg", "CC_Base_L_Thigh", "Bip01 L Thigh", "thigh_l" } },
            { "Leg", new[] { "LeftLeg", "CC_Base_L_Calf", "Bip01 L Calf", "calf_l" } },
            { "Foot", new[] { "LeftFoot", "CC_Base_L_Foot", "Bip01 L Foot", "foot_l" } },
            { "Toe", new[] { "LeftToeBase", "CC_Base_L_ToeBase", "Bip01 L Toe0", "ball_l" } },
            { "Arm", new[] { "LeftArm", "CC_Base_L_Upperarm", "Bip01 L UpperArm", "upperarm_l" } },
            { "ForeArm", new[] { "LeftForeArm", "CC_Base_L_Forearm", "Bip01 L Forearm", "lowerarm_l" } },
            { "Hand", new[] { "LeftHand", "CC_Base_L_Hand", "Bip01 L Hand", "hand_l" } },
        };

        static string Right(string n) => n.Replace("Left", "Right").Replace("_L_", "_R_").Replace(" L ", " R ").Replace("_l", "_r");

        // a bone's name without any namespace ("mixamorig:LeftFoot" → "LeftFoot")
        static string Bare(string n)
        {
            int c = n.LastIndexOf(':');
            return (c >= 0 ? n.Substring(c + 1) : n).ToLowerInvariant();
        }

        static Transform Find(Dictionary<string, Transform> bones, string key, bool right)
        {
            foreach (string n in Names[key])
                if (bones.TryGetValue((right ? Right(n) : n).ToLowerInvariant(), out Transform t)) return t;
            return null;
        }

        public static void Bake(string path)
        {
            if (IsJson(path))
            {
                BakeTracked(path);
                return;
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).OrderByDescending(c => c.length).FirstOrDefault();
            string name = Path.GetFileNameWithoutExtension(path);
            if (model == null || clip == null)
            {
                Debug.LogError("[Mocap] " + name + ": no skeleton or no animation in " + path);
                return;
            }
            GameObject go = Object.Instantiate(model);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var bones = new Dictionary<string, Transform>();
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) bones[Bare(t.name)] = t;
                string[] keys = { "UpLeg", "Leg", "Foot", "Toe", "Arm", "ForeArm", "Hand" };
                Transform hips = Find(bones, "Hips", false), spine = Find(bones, "Spine", false),
                    neck = Find(bones, "Neck", false), head = Find(bones, "Head", false);
                var L = new Transform[keys.Length];
                var R = new Transform[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    L[i] = Find(bones, keys[i], false);
                    R[i] = Find(bones, keys[i], true);
                }
                var missing = new List<string>();
                if (hips == null) missing.Add("Hips");
                if (spine == null) missing.Add("Spine");
                if (neck == null) missing.Add("Neck");
                if (head == null) missing.Add("Head");
                for (int i = 0; i < keys.Length; i++)
                {
                    if (L[i] == null) missing.Add("Left " + keys[i]);
                    if (R[i] == null) missing.Add("Right " + keys[i]);
                }
                if (missing.Count > 0)
                {
                    Debug.LogError("[Mocap] " + name + ": can't find the " + string.Join(", ", missing) + " bones");
                    return;
                }
                const int UpLeg = 0, Leg = 1, Foot = 2, Toe = 3, Arm = 4, ForeArm = 5, Hand = 6;

                int frames = Mathf.Max(2, Mathf.RoundToInt(clip.length * Fps) + 1);
                const int J = MocapJoint.Count;
                // left/right for now: F slots hold the left side, B the right
                var world = new Vector3[frames * J];
                float leg = 0f, arm = 0f;
                for (int f = 0; f < frames; f++)
                {
                    clip.SampleAnimation(go, Mathf.Min(f / Fps, clip.length));
                    int o = f * J;
                    world[o + MocapJoint.HipF] = L[UpLeg].position;
                    world[o + MocapJoint.HipB] = R[UpLeg].position;
                    world[o + MocapJoint.Pelvis] = (L[UpLeg].position + R[UpLeg].position) * 0.5f;
                    world[o + MocapJoint.KneeF] = L[Leg].position;
                    world[o + MocapJoint.KneeB] = R[Leg].position;
                    world[o + MocapJoint.AnkleF] = L[Foot].position;
                    world[o + MocapJoint.AnkleB] = R[Foot].position;
                    world[o + MocapJoint.ToeF] = L[Toe].position;
                    world[o + MocapJoint.ToeB] = R[Toe].position;
                    world[o + MocapJoint.Spine] = spine.position;
                    world[o + MocapJoint.Neck] = neck.position;
                    world[o + MocapJoint.Head] = head.position;
                    world[o + MocapJoint.ShF] = L[Arm].position;
                    world[o + MocapJoint.ShB] = R[Arm].position;
                    world[o + MocapJoint.ElF] = L[ForeArm].position;
                    world[o + MocapJoint.ElB] = R[ForeArm].position;
                    world[o + MocapJoint.WrF] = L[Hand].position;
                    world[o + MocapJoint.WrB] = R[Hand].position;
                    leg += (Vector3.Distance(L[UpLeg].position, L[Leg].position) + Vector3.Distance(L[Leg].position, L[Foot].position)
                            + Vector3.Distance(R[UpLeg].position, R[Leg].position) + Vector3.Distance(R[Leg].position, R[Foot].position)) * 0.5f;
                    arm += (Vector3.Distance(L[Arm].position, L[ForeArm].position) + Vector3.Distance(L[ForeArm].position, L[Hand].position)
                            + Vector3.Distance(R[Arm].position, R[ForeArm].position) + Vector3.Distance(R[ForeArm].position, R[Hand].position)) * 0.5f;
                }
                Finish(name, world, frames, Fps, leg / frames, arm / frames, true, name.ToLowerInvariant().Contains("goofy"),
                       Vector3.zero, null, null);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // The joints of a clip (world: frames × MocapJoint.Count, the F slots the left side, B the right, metres, +Y up)
        // into a MocapClip in rider space, saved in Resources/Mocap. mayPush: look for a push (an FBX; a tracked clip says
        // what it is). along: the board's line toward the left foot, if the clip says (else the way it travels, or across
        // the hips). events: a jump's moments, if the clip says (else they're looked for). from: what it was, for the log.
        static void Finish(string name, Vector3[] world, int frames, float fps, float leg, float arm, bool mayPush, bool goofyName,
                           Vector3 along, TrackedJump events, string from)
        {
            const int J = MocapJoint.Count;
            Vector3 facing = Vector3.zero;
            for (int f = 0; f < frames; f++)
            {
                Vector3 side = world[f * J + MocapJoint.HipF] - world[f * J + MocapJoint.HipB];
                facing += Vector3.Cross(Vector3.up, new Vector3(side.x, 0f, side.z)).normalized;
            }
            facing.y = 0f;
            facing.Normalize();
            Vector3 left = Vector3.Cross(facing, Vector3.up);

            // which foot comes off and down onto the ground (lower than the other ever is)
            float MinY(int j) { float m = float.MaxValue; for (int f = 0; f < frames; f++) m = Mathf.Min(m, world[f * J + j].y); return m; }
            float MaxY(int j) { float m = float.MinValue; for (int f = 0; f < frames; f++) m = Mathf.Max(m, world[f * J + j].y); return m; }
            float rangeL = MaxY(MocapJoint.AnkleF) - MinY(MocapJoint.AnkleF), rangeR = MaxY(MocapJoint.AnkleB) - MinY(MocapJoint.AnkleB);
            bool push = mayPush && Mathf.Max(rangeL, rangeR) > leg * 0.12f
                        && Mathf.Abs(MinY(MocapJoint.AnkleF) - MinY(MocapJoint.AnkleB)) > leg * 0.05f;
            bool pushL = push && rangeL > rangeR;
            // the front foot is the left one (regular) unless the left one is the one that pushes
            bool mirror = push ? pushL : goofyName;

            // rider space: from the front ankle's average spot, in leg lengths, mirrored if the right foot's in front.
            // The board points the way the front foot (on it) travels; +Z of the frame is the rider's left, so the
            // nose for a regular rider and the tail for a mirrored one (mirroring turns it round)
            int frontAnkle = mirror ? MocapJoint.AnkleB : MocapJoint.AnkleF;
            Vector3 origin = Vector3.zero;
            for (int f = 0; f < frames; f++) origin += world[f * J + frontAnkle];
            origin /= frames;
            Vector3 travel = world[(frames - 1) * J + frontAnkle] - world[frontAnkle];
            travel.y = 0f;
            bool given = along.sqrMagnitude > 1e-6f;
            bool rolls = !given && travel.magnitude > leg * 0.3f;
            Vector3 axis = given ? along.normalized : rolls ? (mirror ? -travel : travel).normalized : left;
            float turned = Vector3.SignedAngle(left, axis, Vector3.up);
            Quaternion frame = Quaternion.LookRotation(axis, Vector3.up), toRider = Quaternion.Inverse(frame);
            var mc = ScriptableObject.CreateInstance<MocapClip>();
            mc.name = name;
            mc.FrameRate = fps;
            mc.Frames = frames;
            mc.ArmLength = arm / leg;
            mc.Points = new Vector3[frames * J];
            mc.Feet = new Quaternion[frames * 2];
            for (int f = 0; f < frames; f++)
            {
                for (int j = 0; j < J; j++)
                {
                    Vector3 p = toRider * (world[f * J + (mirror ? MocapJoint.Twin(j) : j)] - origin) / leg;
                    if (mirror) p.z = -p.z;
                    mc.Points[f * J + j] = p;
                }
            }
            // The ankle sits higher than the ball of the foot, so a foot flat on the board already points its ankle-to-
            // toe line down (some 40° on Mixamo's skeleton): that much is taken as flat, measured on the front foot,
            // which is flat on the board all through. Without it a flat foot came out tipped onto its toes, and one
            // with the heel up stood straight up on its toes.
            float flat = 0f;
            for (int f = 0; f < frames; f++)
            {
                Vector3 v = mc.Points[f * J + MocapJoint.ToeF] - mc.Points[f * J + MocapJoint.AnkleF];
                flat += Mathf.Atan2(-v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
            }
            flat /= frames;
            Quaternion level = Quaternion.AngleAxis(flat, Vector3.forward);
            for (int f = 0; f < frames; f++)
            {
                int o = f * J;
                mc.Feet[f * 2] = FootTurn(mc.Points[o + MocapJoint.ToeF] - mc.Points[o + MocapJoint.AnkleF]) * level;
                mc.Feet[f * 2 + 1] = FootTurn(mc.Points[o + MocapJoint.ToeB] - mc.Points[o + MocapJoint.AnkleB]) * level;
            }

            string pushed = "";
            if (push) pushed = FindPush(mc);
            mc.Push = push && mc.Down > mc.Leave && mc.Lift > mc.Down;
            string jump = push ? "" : events != null ? SetJump(mc, events) : FindJump(mc);

            if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/Game/Resources", "Mocap");
            string outPath = Out + "/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<MocapClip>(outPath);
            if (old != null)
            {
                EditorUtility.CopySerialized(mc, old);
                old.name = name;
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(mc);
            }
            else AssetDatabase.CreateAsset(mc, outPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Mocap] " + name + ": " + frames + " frames (" + ((frames - 1) / fps).ToString("0.00") + " s"
                      + (from != null ? ", " + from + " at " + fps.ToString("0") + " fps" : "") + "), leg " + leg.ToString("0.00")
                      + " m, " + (mirror ? "goofy, mirrored" : "regular") + (push ? ", push " + pushed : mc.Jump ? ", jump: " + jump : ", no push" + jump)
                      + (given ? ", the board along the line given, " + turned.ToString("0") + "° off the hips' line"
                         : rolls ? ", the board " + turned.ToString("0") + "° off the hips' line" : ", stays put (the board along the hips)")
                      + ", the hips turned " + (-mc.HipYaw()).ToString("0") + "° toward the nose on average, a flat foot's ankle-to-toe line "
                      + flat.ToString("0") + "° down");
        }

        // a jump's moments as the clip gives them
        static string SetJump(MocapClip mc, TrackedJump e)
        {
            mc.Jump = true;
            mc.Crouch = e.crouch;
            mc.Low = e.low;
            mc.TakeOff = e.takeOff;
            mc.Peak = e.peak;
            mc.Touch = e.touch;
            mc.Absorb = e.absorb;
            return "as given: crouches " + e.crouch.ToString("0.00") + " s, lowest " + e.low.ToString("0.00") + ", takes off "
                   + e.takeOff.ToString("0.00") + ", knees highest " + e.peak.ToString("0.00") + ", touches down " + e.touch.ToString("0.00")
                   + ", soaks it up " + e.absorb.ToString("0.00") + ", ends " + mc.Length.ToString("0.00");
        }

        // A jump: both feet off the ground at once for a while (or from the first frame: a fall). How high the hips are over
        // the feet (pelvis over the ankles' middle) gives the crouch before it, the knees coming up in the air and soaking
        // up the landing. Times in seconds.
        static string FindJump(MocapClip mc)
        {
            int n = mc.Frames, J = MocapJoint.Count;
            float Low(int f) => Mathf.Min(mc.Points[f * J + MocapJoint.AnkleF].y, mc.Points[f * J + MocapJoint.AnkleB].y);
            float Over(int f) => mc.Points[f * J + MocapJoint.Pelvis].y
                                 - (mc.Points[f * J + MocapJoint.AnkleF].y + mc.Points[f * J + MocapJoint.AnkleB].y) * 0.5f;
            float ground = float.MaxValue;
            for (int f = 0; f < n; f++) ground = Mathf.Min(ground, Low(f));
            bool Off(int f) => Low(f) > ground + 0.06f;
            // off the ground for at least a tenth of a second
            int take = -1;
            for (int f = 0; f + 3 < n && take < 0; f++)
                if (Off(f) && Off(f + 1) && Off(f + 2) && Off(f + 3)) take = f;
            if (take < 0) return " (the feet never leave the ground together)";
            int touch = -1;
            for (int f = take; f < n; f++) if (!Off(f)) { touch = f; break; }
            if (touch < 0) return " (never comes down)";
            int ArgMin(int from, int to)
            {
                int best = from;
                for (int f = from; f <= to; f++) if (Over(f) < Over(best)) best = f;
                return best;
            }
            int low = take > 0 ? ArgMin(0, take) : 0;
            int crouch = low;
            while (crouch > 0 && Over(crouch - 1) > Over(crouch) + 0.002f && Over(crouch - 1) < Over(0) - 0.02f) crouch--;
            int peak = take > 0 ? ArgMin(take, touch) : 0;
            int absorb = ArgMin(touch, n - 1);
            float r = mc.FrameRate;
            mc.Jump = true;
            mc.Crouch = crouch / r;
            mc.Low = low / r;
            mc.TakeOff = take / r;
            mc.Peak = peak / r;
            mc.Touch = touch / r;
            mc.Absorb = absorb / r;
            return (take > 0 ? "crouches " + mc.Crouch.ToString("0.00") + " s, lowest " + mc.Low.ToString("0.00") + ", takes off "
                               + mc.TakeOff.ToString("0.00") + ", knees highest " + mc.Peak.ToString("0.00") + " (hips "
                               + Over(peak).ToString("0.00") + " leg over the feet, " + Over(0).ToString("0.00") + " standing), "
                             : "starts in the air, ")
                   + "touches down " + mc.Touch.ToString("0.00") + ", soaks it up " + mc.Absorb.ToString("0.00") + " (hips "
                   + Over(absorb).ToString("0.00") + " leg over the feet), ends " + ((n - 1) / r).ToString("0.00");
        }

        // a foot's turn in rider space from its ankle to its toe: toes along +X and sole down when it's 1 (no roll)
        static Quaternion FootTurn(Vector3 toe)
        {
            if (toe.sqrMagnitude < 1e-8f) return Quaternion.identity;
            Vector3 x = toe.normalized;
            Vector3 y = Vector3.up - x * Vector3.Dot(x, Vector3.up);
            if (y.sqrMagnitude < 1e-6f) return Quaternion.identity;
            y.Normalize();
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }

        // The back foot's push: it leaves its spot on the board, touches the ground (as low as it goes), lifts off it and
        // gets back on the board. Times in seconds, the first whole push in the clip.
        static string FindPush(MocapClip mc)
        {
            int n = mc.Frames, J = MocapJoint.Count;
            Vector3 P(int f) => mc.Points[f * J + MocapJoint.AnkleB];
            float ground = float.MaxValue;
            for (int f = 0; f < n; f++) ground = Mathf.Min(ground, P(f).y);
            // the back foot's spot on the board: where it is (on average) while it's as high as the front ankle
            Vector3 spot = Vector3.zero;
            int count = 0;
            for (int f = 0; f < n; f++)
                if (Mathf.Abs(P(f).y) < 0.05f) { spot += P(f); count++; }
            if (count == 0) return "(the back foot's never on the board)";
            spot /= count;
            bool OnGround(int f) => P(f).y < ground + 0.04f;
            bool OnBoard(int f) => Mathf.Abs(P(f).y - spot.y) < 0.05f && new Vector2(P(f).x - spot.x, P(f).z - spot.z).magnitude < 0.2f;
            int down = -1;
            for (int f = 0; f < n; f++) if (OnGround(f)) { down = f; break; }
            if (down < 0) return "(never on the ground)";
            int lift = down;
            while (lift + 1 < n && OnGround(lift + 1)) lift++;
            lift = Mathf.Min(lift + 1, n - 1);
            // leaving: where it's last on the board, or where it starts down onto the ground from higher up (a clip that
            // swings the foot about first, as Mixamo's does, starts there)
            int leave = 0;
            for (int f = down; f >= 0; f--)
                if (OnBoard(f) || P(f).y > ground + 0.2f) { leave = f; break; }
            int back = n - 1;
            for (int f = lift; f < n; f++) if (OnBoard(f)) { back = f; break; }
            mc.Leave = leave / mc.FrameRate;
            mc.Down = down / mc.FrameRate;
            mc.Lift = lift / mc.FrameRate;
            mc.Back = back / mc.FrameRate;
            return "leaves " + mc.Leave.ToString("0.00") + " s, down " + mc.Down.ToString("0.00") + ", lifts " + mc.Lift.ToString("0.00")
                   + ", back on " + mc.Back.ToString("0.00");
        }
    }
}
