using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Builds each map in an empty scene, takes the mini map's picture from above (MiniMap.Shoot) and saves it, and the
    /// round mini map drawn from it at the map's first spots, as PNGs, so the mini map can be looked at without playing.
    /// Menu: Flick City → Render Mini Maps. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.MiniMapShots.RunBatch
    /// Writes to the folder in FLICK_SHOTS_OUT (else Temp/MiniMapShots). One map a run (the map builders share meshes
    /// that a new scene throws away): FLICK_SHOTS_MAP = 0 Flick City (the default), 1 World Spots, 2 MACBA, 3 World Parks.
    /// </summary>
    public static class MiniMapShots
    {
        [MenuItem("Flick City/Render Mini Maps", priority = 33)]
        public static void RunFromMenu() => Debug.Log(Run());

        public static void RunBatch()
        {
            Debug.Log(Run());
            EditorApplication.Exit(0);
        }

        static string Run()
        {
            string dir = System.Environment.GetEnvironmentVariable("FLICK_SHOTS_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetCurrentDirectory(), "Temp", "MiniMapShots");
            Directory.CreateDirectory(dir);
            var log = new System.Text.StringBuilder();
            int.TryParse(System.Environment.GetEnvironmentVariable("FLICK_SHOTS_MAP"), out int only);
            only = Mathf.Clamp(only, 0, Game.MapNames.Length - 1);
            for (int m = only; m <= only; m++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.5f;
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.5f, 0.56f, 0.66f);

                City city = m == 3 ? WorldParks.Build() : m == 2 ? Macba.Build() : m == 1 ? WorldSpots.Build() : CityBuilder.Build();
                var host = new GameObject("Mini map");
                var mini = host.AddComponent<MiniMap>();
                mini.Shoot(city);
                string name = Game.MapNames[m].Replace(" ", "");
                Save(mini.Picture, Path.Combine(dir, name + "_above.png"));
                log.AppendLine(Game.MapNames[m] + ": " + mini.MapSize.ToString("0") + " m across, " + mini.Picture.width + " px");

                Material mat = mini.Material;
                if (mat == null)
                {
                    log.AppendLine("  no mini map material (shader not found)");
                    continue;
                }
                var round = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGB32);
                for (int i = 0; i < Mathf.Min(3, city.Spots.Count); i++)
                {
                    City.Spot s = city.Spots[i];
                    float yaw = s.Yaw * Mathf.Deg2Rad;
                    mini.Aim(mat, s.Position, yaw, 0.4f);
                    var prev = RenderTexture.active;
                    RenderTexture.active = round;
                    GL.Clear(true, true, new Color(0.3f, 0.5f, 0.3f, 1f));
                    RenderTexture.active = prev;
                    Graphics.Blit(mini.Picture, round, mat);
                    RenderTexture.active = null;
                    Save(round, Path.Combine(dir, name + "_spot" + i + ".png"));
                }
                round.Release();
                Object.DestroyImmediate(host);
            }
            return "[Flick City] Mini maps written to " + dir + "\n" + log;
        }

        static void Save(RenderTexture rt, string path)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
