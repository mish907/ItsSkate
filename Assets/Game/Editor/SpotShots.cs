using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Builds the World Spots map in an empty scene and renders spots to PNGs, so a map change can be looked at without
    /// playing: for each, a high three-quarter view of its block and the view from where you start there.
    /// Menu: Flick City → Render World Spots. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.SpotShots.RunBatch
    /// Writes to the folder in FLICK_SHOTS_OUT (else Temp/SpotShots); FLICK_SHOTS_ONLY limits it to spots whose names
    /// contain any of its comma-separated words ("Paris,Rio").
    /// </summary>
    public static class SpotShots
    {
        const int W = 1280, H = 720;

        [MenuItem("Flick City/Render World Spots", priority = 31)]
        public static void RunFromMenu() => Debug.Log(Run());

        public static void RunBatch()
        {
            Debug.Log(Run());
            EditorApplication.Exit(0);
        }

        static string Run()
        {
            string dir = System.Environment.GetEnvironmentVariable("FLICK_SHOTS_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "SpotShots");
            Directory.CreateDirectory(dir);
            string only = System.Environment.GetEnvironmentVariable("FLICK_SHOTS_ONLY");
            string[] words = string.IsNullOrEmpty(only) ? new string[0] : only.Split(',');

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            City city = WorldSpots.Build();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.56f, 0.66f);

            var cam = new GameObject("Shot camera").AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.9f);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            // the first frame rendered comes out with the wrong exposure and colours: render one and throw it away
            cam.transform.SetPositionAndRotation(new Vector3(0f, 60f, -150f), Quaternion.Euler(30f, 0f, 0f));
            Shoot(cam, rt, tex, null);

            var sb = new StringBuilder("[Flick City] Spot shots in " + dir + "\n");
            for (int i = 0; i < city.Spots.Count; i++)
            {
                City.Spot s = city.Spots[i];
                if (words.Length > 0 && System.Array.TrueForAll(words, w => s.Name.IndexOf(w.Trim(), System.StringComparison.OrdinalIgnoreCase) < 0))
                    continue;
                // the block the spot is on
                int col = Mathf.RoundToInt((s.Position.x + 90f) / 60f), row = Mathf.RoundToInt((s.Position.z + 90f) / 60f);
                var c = new Vector3(-90f + 60f * col, 0f, -90f + 60f * row);
                string file = i.ToString("00") + " " + Safe(s.Name);

                cam.transform.position = c + new Vector3(-30f, 36f, -40f);
                cam.transform.LookAt(c + new Vector3(0f, 0f, 3f));
                Shoot(cam, rt, tex, Path.Combine(dir, file + " - overview.png"));

                Vector3 fwd = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
                cam.transform.position = s.Position + Vector3.up * 2.2f - fwd * 4f;
                cam.transform.rotation = Quaternion.LookRotation(fwd * 10f - Vector3.up * 1.5f);
                Shoot(cam, rt, tex, Path.Combine(dir, file + " - start.png"));
                sb.AppendLine(file);
            }
            Object.DestroyImmediate(tex);
            rt.Release();
            return sb.ToString();
        }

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

        static string Safe(string name)
        {
            var sb = new StringBuilder();
            foreach (char ch in name) sb.Append(char.IsLetterOrDigit(ch) || ch == ' ' ? ch : '-');
            return sb.ToString().Trim();
        }
    }
}
