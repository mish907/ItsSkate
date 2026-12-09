using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlickCity
{
    /// <summary>
    /// The mini map, top right under the buttons: a round window onto the map seen from straight above, turned so the
    /// way the camera looks is up, with the skater as a gold arrow in the middle, the map's spots as gold dots and an
    /// N on the rim for north. The picture from above is taken once, when a map is built (and again when the park
    /// editor closes), by an orthographic camera over the whole map into a texture, so the mini map costs one small
    /// draw a frame. Settings → Mini map turns it off.
    /// </summary>
    public class MiniMap : MonoBehaviour
    {
        /// <summary>How far the mini map sees from the skater to its rim, m.</summary>
        public float radius = 60f;

        RenderTexture picture;
        Material material;
        Vector2 mapMin;
        float mapSize = 1f;
        City city;
        Skater follow;
        GUIStyle north;
        int styledFor = -1;
        Coroutine pending;

        static int shown = -1;

        public static bool Shown
        {
            get
            {
                if (shown < 0) shown = PlayerPrefs.GetInt("minimap", 1) == 1 ? 1 : 0;
                return shown == 1;
            }
            set
            {
                shown = value ? 1 : 0;
                PlayerPrefs.SetInt("minimap", shown);
                PlayerPrefs.Save();
            }
        }

        public void Init(Skater skater) => follow = skater;

        /// <summary>Takes the picture of the map from above, at the end of this frame (so a map just replaced is gone).</summary>
        public void Capture(City c)
        {
            city = c;
            if (pending != null) StopCoroutine(pending);
            pending = StartCoroutine(CaptureLater());
        }

        IEnumerator CaptureLater()
        {
            yield return new WaitForEndOfFrame();
            pending = null;
            if (city != null && city.Root != null) Shoot(city);
        }

        /// <summary>Takes the picture from above now (MiniMapShots uses it in the editor).</summary>
        public void Shoot(City c)
        {
            city = c;
            // How big the map is: everything built for it, leaving out the very big things (the ground that runs off
            // to the horizon), and its spots.
            bool any = false;
            Bounds b = new Bounds();
            foreach (Renderer r in c.Root.GetComponentsInChildren<Renderer>())
            {
                Bounds rb = r.bounds;
                if (rb.size.x > 700f || rb.size.z > 700f) continue;
                if (!any) { b = rb; any = true; }
                else b.Encapsulate(rb);
            }
            foreach (City.Spot s in c.Spots)
            {
                if (!any) { b = new Bounds(s.Position, Vector3.one); any = true; }
                else b.Encapsulate(s.Position);
            }
            if (!any) return;
            b.Expand(new Vector3(30f, 0f, 30f));
            mapSize = Mathf.Max(80f, b.size.x, b.size.z);
            mapMin = new Vector2(b.center.x - mapSize * 0.5f, b.center.z - mapSize * 0.5f);

            // 2 to 4 pixels a metre for most maps
            int res = mapSize > 450f ? 2048 : 1024;
            if (picture == null || picture.width != res)
            {
                if (picture != null) picture.Release();
                picture = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Mini map", antiAliasing = 1, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                };
            }

            var go = new GameObject("Mini map camera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = mapSize * 0.5f;
            cam.aspect = 1f;
            float top = b.max.y + 50f;
            go.transform.SetPositionAndRotation(new Vector3(b.center.x, top, b.center.z), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = top - b.min.y + 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.19f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.cullingMask = ~(1 << 2);   // not the ignore-raycast helpers
            cam.targetTexture = picture;

            // no haze from up there (it's a picture, not a view)
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var req = new RenderPipeline.StandardRequest { destination = picture };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else cam.Render();
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        Material Mat
        {
            get
            {
                if (material != null) return material;
                var template = Resources.Load<Material>("FlickCity_MiniMap");
                if (template != null) material = new Material(template);
                else
                {
                    Shader s = Shader.Find("FlickCity/MiniMap");
                    if (s != null) material = new Material(s);
                }
                return material;
            }
        }

        /// <summary>The picture from above, and the material that draws the mini map from it (for MiniMapShots).</summary>
        public RenderTexture Picture => picture;
        public Material Material => Mat;
        public float MapSize => mapSize;

        /// <summary>Points the mini map's material at world position p, the view turned to heading (radians).</summary>
        public void Aim(Material m, Vector3 p, float heading, float facing)
        {
            m.SetVector("_Center", new Vector4((p.x - mapMin.x) / mapSize, (p.z - mapMin.y) / mapSize, 0f, 0f));
            m.SetVector("_View", new Vector4(radius / mapSize, Mathf.Sin(heading), Mathf.Cos(heading), 0.9f));
            m.SetVector("_Arrow", new Vector4(Mathf.Sin(facing), Mathf.Cos(facing), 0.13f, 0f));
        }

        /// <summary>Draws the mini map in <paramref name="r"/> (GUI space). Call from OnGUI.</summary>
        public void Draw(Rect r)
        {
            if (!Shown || picture == null || follow == null || Event.current.type != EventType.Repaint) return;
            Material m = Mat;
            if (m == null) return;

            // up is where the camera looks (else the skater's way)
            Camera cam = Camera.main;
            Vector3 fwd = follow.TravelDirection;
            Vector3 look = cam != null ? cam.transform.forward : fwd;
            look.y = 0f;
            if (look.sqrMagnitude < 1e-4f) look = fwd;
            float heading = Mathf.Atan2(look.x, look.z);
            // the arrow points the way the skater's going
            float facing = Mathf.Atan2(fwd.x, fwd.z) - heading;

            Vector3 p = follow.transform.position;
            Aim(m, p, heading, facing);
            Graphics.DrawTexture(r, picture, m);

            // the spots in view, and N on the rim
            float half = r.width * 0.5f;
            Vector2 centre = r.center;
            float sin = Mathf.Sin(heading), cos = Mathf.Cos(heading);
            if (city != null)
            {
                float dot = Mathf.Max(3f, r.width * 0.05f);
                foreach (City.Spot s in city.Spots)
                {
                    Vector2 at = OnMap(s.Position.x - p.x, s.Position.z - p.z, sin, cos);
                    if (at.magnitude > 0.8f) continue;
                    Vector2 gui = centre + new Vector2(at.x, -at.y) * half;
                    Ui.Fill(new Rect(gui.x - dot * 0.5f - 1f, gui.y - dot * 0.5f - 1f, dot + 2f, dot + 2f), new Color(0f, 0f, 0f, 0.6f));
                    Ui.Fill(new Rect(gui.x - dot * 0.5f, gui.y - dot * 0.5f, dot, dot), Ui.Accent);
                }
            }
            EnsureStyle(r.width);
            Vector2 n = OnMap(0f, radius, sin, cos).normalized * 0.955f;
            Vector2 ng = centre + new Vector2(n.x, -n.y) * half;
            float ns = r.width * 0.16f;
            Ui.Text(new Rect(ng.x - ns, ng.y - ns, ns * 2f, ns * 2f), "N", north, Color.white);
        }

        // A world offset (east, north, in metres) as a point on the mini map: -1 .. 1 across its circle, y up.
        Vector2 OnMap(float east, float northward, float sin, float cos)
        {
            // screen right is (cos, -sin) on the map, screen up is (sin, cos)
            float x = east * cos - northward * sin, y = east * sin + northward * cos;
            return new Vector2(x, y) / radius;
        }

        void EnsureStyle(float width)
        {
            int size = Mathf.RoundToInt(width * 0.085f);
            if (north != null && styledFor == size) return;
            styledFor = size;
            north = Ui.Style(Mathf.Max(8, size), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void OnDestroy()
        {
            if (picture != null) picture.Release();
            if (material != null) Destroy(material);
        }
    }
}
