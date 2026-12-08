using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Builds every park editor piece (ParkKit) on a plain floor in an empty scene, checks that each one has its grind
    /// lines and that they move and turn with it, and renders each piece and the whole set to PNGs.
    /// Menu: Flick City → Render Park Pieces. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.ParkShots.RunBatch
    /// Writes to the folder in FLICK_SHOTS_OUT (else Temp/ParkShots).
    /// </summary>
    public static class ParkShots
    {
        const int W = 1280, H = 720;

        // how many grind lines each piece should have
        static readonly int[] Rails = { 0, 0, 1, 1, 1, 1, 2, 1, 1, 1, 2, 1, 1, 1, 2, 0, 6, 12 };

        [MenuItem("Flick City/Render Park Pieces", priority = 32)]
        public static void RunFromMenu() => Debug.Log(Run(out _));

        public static void RunBatch()
        {
            string log = Run(out bool ok);
            Debug.Log(log);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Run(out bool ok)
        {
            ok = true;
            string dir = System.Environment.GetEnvironmentVariable("FLICK_SHOTS_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "ParkShots");
            Directory.CreateDirectory(dir);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floor = new GameObject("Floor").transform;
            Shapes.Box(floor, "Floor", new Vector3(0f, -0.05f, 0f), new Vector3(120f, 0.1f, 120f), Palette.ParkConcrete);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.56f, 0.66f);

            var cam = new GameObject("Shot camera").AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.9f);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 30f, -40f), Quaternion.Euler(35f, 0f, 0f));
            Shoot(cam, rt, tex, null);   // the first frame comes out wrong: throw it away

            var sb = new StringBuilder("[Flick City] Park pieces in " + dir + "\n");
            var root = new GameObject("Park").transform;
            int n = ParkKit.Catalogue.Length;
            var pieces = new ParkPiece[n];
            for (int i = 0; i < n; i++)
            {
                var kind = (PieceKind)i;
                ParkPiece p = ParkKit.Build(root, kind);
                pieces[i] = p;
                // move it and turn it, then check its grind lines followed
                Vector3 at = new Vector3(-27f + 18f * (i % 4), 0f, -27f + 18f * (i / 4));
                p.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 30f, 0f));
                p.SyncRails();
                Bounds b = p.WorldBounds();
                string rails = "";
                bool good = p.RailCount == (i < Rails.Length ? Rails[i] : p.RailCount);
                foreach (GrindRail r in p.GetComponentsInChildren<GrindRail>())
                {
                    Vector3 la = p.transform.InverseTransformPoint(r.A), lb = p.transform.InverseTransformPoint(r.B);
                    rails += "  " + r.Kind + " " + F(la) + "→" + F(lb) + " (" + (r.B - r.A).magnitude.ToString("0.00") + " m)";
                    // a line must lie on the piece (within its drawn bounds, a little slack for copings)
                    Bounds slack = b;
                    slack.Expand(0.2f);
                    if (!slack.Contains(r.A) || !slack.Contains(r.B)) good = false;
                }
                if (!good) ok = false;
                sb.AppendLine((good ? "ok   " : "FAIL ") + ParkKit.Catalogue[i].Name + ": size " + F(b.size) + ", " + p.RailCount + " grind lines" + rails);

                // a three-quarter view of it, from the side it's ridden from
                Vector3 back = p.transform.rotation * new Vector3(-0.6f, 0f, -1f).normalized;
                float d = Mathf.Max(4f, b.extents.magnitude * 2.6f);
                cam.transform.position = b.center + back * d + Vector3.up * (d * 0.45f);
                cam.transform.LookAt(b.center);
                Shoot(cam, rt, tex, Path.Combine(dir, i.ToString("00") + " " + ParkKit.Catalogue[i].Name + ".png"));
            }

            cam.transform.position = new Vector3(0f, 48f, -62f);
            cam.transform.LookAt(new Vector3(0f, 0f, 0f));
            Shoot(cam, rt, tex, Path.Combine(dir, "all.png"));

            foreach (ParkPiece p in pieces) Object.DestroyImmediate(p.gameObject);
            sb.AppendLine(ok ? "ALL OK" : "SOMETHING FAILED");

            Object.DestroyImmediate(tex);
            rt.Release();
            return sb.ToString();
        }

        static string F(Vector3 v) => "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";

        static void Shoot(Camera cam, RenderTexture rt, Texture2D tex, string path)
        {
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(false);
            RenderTexture.active = prev;
            if (path != null) File.WriteAllBytes(path, tex.EncodeToPNG());
        }
    }
}
