using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Builds every map and looks for mistakes a builder can make without noticing: a start point in the air, inside
    /// something or facing a wall; a goal whose boxes have no ground in them, no grind line, too short a line or too
    /// small a drop to be done; a goal for a spot that doesn't exist; grind lines with nothing under them or buried in
    /// something; meshes with no triangles or with NaN in them; errors logged while building.
    /// Prints one line per problem: FAIL (can't work), WARN (worth a look). Ends with "MAP CHECKS: n FAIL, m WARN".
    /// Command line (editor closed):
    ///   Unity.exe -batchmode -nographics -projectPath . -executeMethod FlickCity.EditorTools.MapChecks.RunBatch -logFile maps.log
    /// </summary>
    public static class MapChecks
    {
        static readonly StringBuilder report = new StringBuilder();
        static int fails, warns;
        static string map;

        [MenuItem("Flick City/Check Maps", priority = 36)]
        public static void RunFromMenu() => Debug.Log(Run());

        public static void RunBatch()
        {
            Debug.Log(Run());
            EditorApplication.Exit(fails > 0 ? 1 : 0);
        }

        static void Fail(string s) { fails++; report.AppendLine("FAIL [" + map + "] " + s); }
        static void Warn(string s) { warns++; report.AppendLine("WARN [" + map + "] " + s); }

        static string Run()
        {
            report.Clear();
            fails = warns = 0;
            var builders = new (string, System.Func<City>)[]
            {
                ("Flick City", CityBuilder.Build), ("World Spots", WorldSpots.Build), ("MACBA", Macba.Build),
                ("World Parks", WorldParks.Build), ("World Streets", WorldStreets.Build),
            };
            string only = System.Environment.GetEnvironmentVariable("FLICK_CHECK_MAP");
            int index = -1;
            foreach (var (name, build) in builders)
            {
                index++;
                if (!string.IsNullOrEmpty(only) && name.IndexOf(only, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                map = name;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var logged = new List<string>();
                void OnLog(string m, string st, LogType t)
                {
                    if (m.Contains("Destroy may not be called from edit mode")) return;   // the game's Destroy, run in the editor
                    if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert || t == LogType.Warning)
                        logged.Add(t + ": " + m.Split('\n')[0]);
                }
                Application.logMessageReceived += OnLog;
                City city;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                long extrasMs;
                try
                {
                    city = build();
                    Physics.SyncTransforms();
                    watch.Restart();
                    SpotExtras.Add(city, index);   // as the game does (Game.BuildMap)
                    extrasMs = watch.ElapsedMilliseconds;
                }
                catch (System.Exception e) { Fail("building threw " + e.GetType().Name + ": " + e.Message); continue; }
                finally { Application.logMessageReceived -= OnLog; }
                Physics.SyncTransforms();
                foreach (string l in logged) Fail("logged while building: " + l);
                var rails = new List<GrindRail>(Object.FindObjectsByType<GrindRail>(FindObjectsSortMode.None));
                report.AppendLine($"[{name}] {city.Spots.Count} spots, {city.Goals.Count} goals, {rails.Count} grind lines, {SpotExtras.LastCount} extra pieces placed in {extrasMs} ms");
                foreach (string l in SpotExtras.LastLog) report.AppendLine("  extra: " + l);
                CheckSpots(city);
                CheckGoals(city, rails);
                CheckRails(rails);
                CheckMeshes(city);
            }
            report.Insert(0, $"[Flick City] MAP CHECKS: {fails} FAIL, {warns} WARN\n");
            report.AppendLine($"MAP CHECKS: {fails} FAIL, {warns} WARN");
            return report.ToString();
        }

        // ------------------------------------------------------------------ start points

        static void CheckSpots(City city)
        {
            var names = new HashSet<string>();
            var all = new List<City.Spot>(city.Spots) { city.Battle };
            for (int i = 0; i < all.Count; i++)
            {
                City.Spot s = all[i];
                string label = (i == all.Count - 1 ? "battle spot " : "spot ") + "\"" + s.Name + "\"";
                if (i < all.Count - 1 && !names.Add(s.Name)) Fail(label + " is there twice");
                Vector3 p = s.Position;
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) { Fail(label + " is NaN"); continue; }
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit g, 4f))
                {
                    Fail($"{label} at {p:F1} has no ground under it");
                    continue;
                }
                float gap = p.y - g.point.y;
                if (gap > 0.3f || gap < -0.3f) Fail($"{label} at {p:F1} is {gap:F2} m off the ground ({g.collider.name})");
                if (Vector3.Angle(g.normal, Vector3.up) > 20f) Warn($"{label} starts on a {Vector3.Angle(g.normal, Vector3.up):F0} degree slope ({g.collider.name})");
                Collider[] inside = Physics.OverlapCapsule(g.point + Vector3.up * 0.45f, g.point + Vector3.up * 1.6f, 0.3f);
                foreach (Collider c in inside)
                    if (!c.isTrigger) Fail($"{label} at {p:F1}: the skater would stand inside \"{Path(c.transform)}\"");
                Vector3 fwd = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
                if (Physics.Raycast(g.point + Vector3.up * 0.6f, fwd, out RaycastHit w, 6f) && Vector3.Angle(w.normal, Vector3.up) > 50f)
                {
                    if (w.distance < 2.5f) Fail($"{label} faces \"{Path(w.collider.transform)}\" {w.distance:F1} m ahead");
                    else Warn($"{label} faces \"{Path(w.collider.transform)}\" {w.distance:F1} m ahead");
                }
                // the first 8 m ahead: ground all the way, no sudden drop
                float last = g.point.y;
                for (float d = 1f; d <= 8f; d += 1f)
                {
                    Vector3 q = g.point + fwd * d;
                    if (!Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out RaycastHit h, 8f)) { Warn($"{label}: no ground {d:F0} m ahead"); break; }
                    if (last - h.point.y > 1.6f) { Warn($"{label}: a {last - h.point.y:F1} m drop {d:F0} m ahead"); break; }
                    last = h.point.y;
                }
            }
        }

        // ------------------------------------------------------------------ goals

        static void CheckGoals(City city, List<GrindRail> rails)
        {
            var spots = new HashSet<string>();
            foreach (City.Spot s in city.Spots) spots.Add(s.Name);
            var ids = new HashSet<string>();
            foreach (Goal g in city.Goals)
            {
                string label = "goal \"" + g.Text + "\" (" + g.Spot + ")";
                if (!ids.Add(g.Id)) Fail(label + " is there twice");
                if (!spots.Contains(g.Spot)) Fail(label + ": no spot of that name");
                if (!Loc.Has(Language.Hebrew, g.Text) || !Loc.Has(Language.Russian, g.Text)) Warn(label + ": not translated");
                bool needsGround = g.Kind != GoalKind.Grind;
                Ground(g.A, out float aLo, out float aHi, out int aN);
                if (needsGround && aN == 0) Fail($"{label}: no ground inside its box A {Show(g.A)}");
                if (g.HasB)
                {
                    Ground(g.B, out float bLo, out float bHi, out int bN);
                    if (bN == 0) Fail($"{label}: no ground inside its box B {Show(g.B)}");
                    else if (g.Kind == GoalKind.Trick && aN > 0 && aHi - bLo < g.Min - 0.05f)
                        Fail($"{label}: the most it can drop from A to B is {aHi - bLo:F2} m, it asks for {g.Min:F2}");
                }
                if (g.Kind == GoalKind.Grind)
                {
                    float metres = 0f;
                    foreach (GrindRail r in rails) metres += LengthInside(r, g.A);
                    if (metres <= 0f) Fail($"{label}: no grind line in its box {Show(g.A)}");
                    else if (metres < g.Min) Fail($"{label}: only {metres:F1} m of grind line in its box, it asks for {g.Min:F1}");
                    if (g.Grind != null && !TrickNameHas(g.Grind)) Fail($"{label}: no grind's name has \"{g.Grind}\" in it");
                }
                if (g.Kind == GoalKind.Speed && g.Min > 9f && aHi - aLo < 2f) Fail($"{label}: {g.Min * 3.6f:F0} km/h is faster than pushing can go, and its box is flat");
                Vector3 size = g.A.size;
                if (size.x < 0.5f || size.z < 0.5f) Warn($"{label}: box A is very small {Show(g.A)}");
            }
        }

        static bool TrickNameHas(string part)
        {
            // a grind is named "FS 50-50", "Switch BS Boardslide" ...
            foreach (string w in new[] { "FS", "BS", "Fakie", "Switch" })
                if (w.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            foreach (GrindId id in System.Enum.GetValues(typeof(GrindId)))
                if (GrindBook.Get(id).Name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>Solid ground whose top is inside the box: its lowest and highest, and how many of 64 probes found it.</summary>
        static void Ground(Bounds b, out float lo, out float hi, out int n)
        {
            lo = float.MaxValue; hi = float.MinValue; n = 0;
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                {
                    float x = Mathf.Lerp(b.min.x, b.max.x, (i + 0.5f) / 8f), z = Mathf.Lerp(b.min.z, b.max.z, (j + 0.5f) / 8f);
                    var from = new Vector3(x, b.max.y + 0.01f, z);
                    foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, b.size.y + 0.02f))
                    {
                        if (h.collider.isTrigger || h.normal.y < 0.5f) continue;
                        n++;
                        lo = Mathf.Min(lo, h.point.y);
                        hi = Mathf.Max(hi, h.point.y);
                    }
                }
        }

        static float LengthInside(GrindRail r, Bounds b)
        {
            const int steps = 40;
            float inside = 0f, len = (r.B - r.A).magnitude;
            for (int i = 0; i < steps; i++)
                if (b.Contains(Vector3.Lerp(r.A, r.B, (i + 0.5f) / steps))) inside += len / steps;
            return inside;
        }

        // ------------------------------------------------------------------ grind lines

        static void CheckRails(List<GrindRail> rails)
        {
            int floating = 0, buried = 0, tiny = 0;
            var floatEx = new List<string>();
            var buryEx = new List<string>();
            foreach (GrindRail r in rails)
            {
                float len = (r.B - r.A).magnitude;
                if (float.IsNaN(len)) { Fail("grind line with NaN ends: " + Path(r.transform)); continue; }
                if (len < 0.25f) { tiny++; continue; }
                Vector3 mid = (r.A + r.B) * 0.5f;
                // something holds it up: a ledge's top, a bar, posts, within 15 cm
                bool held = false;
                foreach (Vector3 q in new[] { mid, Vector3.Lerp(r.A, r.B, 0.2f), Vector3.Lerp(r.A, r.B, 0.8f) })
                    if (Physics.CheckSphere(q, 0.15f, ~0, QueryTriggerInteraction.Ignore)) { held = true; break; }
                if (!held) { floating++; if (floatEx.Count < 6) floatEx.Add($"{Path(r.transform)} at {mid:F1}"); }
                // room to grind it: nothing solid 0.35 m above its middle
                if (Physics.CheckSphere(mid + Vector3.up * 0.4f, 0.12f, ~0, QueryTriggerInteraction.Ignore))
                {
                    buried++;
                    if (buryEx.Count < 6)
                    {
                        Collider[] cs = Physics.OverlapSphere(mid + Vector3.up * 0.4f, 0.12f, ~0, QueryTriggerInteraction.Ignore);
                        buryEx.Add($"{Path(r.transform)} at {mid:F1} under \"{(cs.Length > 0 ? Path(cs[0].transform) : "?")}\"");
                    }
                }
            }
            if (floating > 0) Warn($"{floating} grind lines with nothing under them, e.g. " + string.Join("; ", floatEx));
            if (buried > 0) Warn($"{buried} grind lines with something solid just above them, e.g. " + string.Join("; ", buryEx));
            if (tiny > 0) Warn($"{tiny} grind lines shorter than 25 cm");
        }

        // ------------------------------------------------------------------ meshes

        static void CheckMeshes(City city)
        {
            int empty = 0, nan = 0;
            var ex = new List<string>();
            foreach (MeshCollider mc in city.Root.GetComponentsInChildren<MeshCollider>(true))
            {
                Mesh m = mc.sharedMesh;
                if (m == null || m.triangles.Length == 0) { empty++; if (ex.Count < 5) ex.Add(Path(mc.transform)); continue; }
                Bounds b = m.bounds;
                if (float.IsNaN(b.center.x + b.center.y + b.center.z + b.size.x + b.size.y + b.size.z)) { nan++; if (ex.Count < 5) ex.Add(Path(mc.transform)); }
            }
            foreach (MeshFilter mf in city.Root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Bounds b = m.bounds;
                if (float.IsNaN(b.center.x + b.center.y + b.center.z + b.size.x + b.size.y + b.size.z)) { nan++; if (ex.Count < 5) ex.Add(Path(mf.transform)); }
            }
            if (empty > 0) Fail($"{empty} colliders with an empty mesh, e.g. " + string.Join("; ", ex));
            // surfaces facing the wrong way: a ray from above passes through them unless back faces count
            int flipped = 0, hollow = 0;
            var flipEx = new List<string>();
            var hollowEx = new List<string>();
            bool keep = Physics.queriesHitBackfaces;
            foreach (MeshCollider mc in city.Root.GetComponentsInChildren<MeshCollider>(true))
            {
                if (mc.sharedMesh == null || mc.isTrigger) continue;
                Bounds b = mc.bounds;
                int front = 0, back = 0;
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 5; j++)
                    {
                        var from = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i + 0.5f) / 5f), b.max.y + 1f, Mathf.Lerp(b.min.z, b.max.z, (j + 0.5f) / 5f));
                        var ray = new Ray(from, Vector3.down);
                        Physics.queriesHitBackfaces = false;
                        if (mc.Raycast(ray, out RaycastHit h, b.size.y + 2f)) front++;
                        Physics.queriesHitBackfaces = true;
                        if (mc.Raycast(ray, out h, b.size.y + 2f) && h.normal.y < -0.5f) back++;
                    }
                if (back > 0 && front == 0) { flipped++; if (flipEx.Count < 8) flipEx.Add($"{Path(mc.transform)} at {b.center:F1}"); }
                else if (front == 0 && back == 0 && b.size.x * b.size.z > 4f && b.size.y > 0.1f)
                {
                    hollow++;
                    if (hollowEx.Count < 8) hollowEx.Add($"{Path(mc.transform)} at {b.center:F1} ({b.size.x:F0} x {b.size.z:F0} m)");
                }
            }
            Physics.queriesHitBackfaces = keep;
            if (hollow > 0) Warn($"{hollow} solid things with nothing on top in the middle (fine for a ring or glass walls; a fall-in if it should be solid), e.g. " + string.Join("; ", hollowEx));
            if (flipped > 0) Fail($"{flipped} solid things whose top faces down (you'd fall through), e.g. " + string.Join("; ", flipEx));
            if (nan > 0) Fail($"{nan} meshes with NaN in them, e.g. " + string.Join("; ", ex));
        }

        static string Show(Bounds b) => $"{b.min:F1}..{b.max:F1}";

        static string Path(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
