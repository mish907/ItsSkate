using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Adds what the video recorder (Assets/Game/Plugins/Android) needs to the Android manifest of every build: the
    /// invisible activity that asks to capture the screen, the foreground service that records it, and the
    /// foreground-service permissions Android 9 and 14 ask for. Also what the music player (MusicPlayer) needs: reading
    /// the phone's songs (READ_MEDIA_AUDIO from Android 13, READ_EXTERNAL_STORAGE before), and seeing whether Spotify
    /// and YouTube Music are installed to open them (Android 11's package visibility: a &lt;queries&gt; entry each).
    /// Done after Unity writes the Gradle project, so the project keeps Unity's own generated manifest (no custom
    /// manifest to keep up to date).
    /// </summary>
    public class RecorderManifest : IPostGenerateGradleAndroidProject
    {
        const string Android = "http://schemas.android.com/apk/res/android";
        const string Package = "flickcity.recorder.";

        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            XmlElement manifest = doc.DocumentElement;
            XmlNode app = manifest?.SelectSingleNode("application");
            if (manifest == null || app == null) return;

            Permission(doc, manifest, "android.permission.FOREGROUND_SERVICE");
            Permission(doc, manifest, "android.permission.FOREGROUND_SERVICE_MEDIA_PROJECTION");
            Permission(doc, manifest, "android.permission.READ_MEDIA_AUDIO");
            Permission(doc, manifest, "android.permission.READ_EXTERNAL_STORAGE", "32");
            Query(doc, manifest, "com.spotify.music");
            Query(doc, manifest, "com.google.android.apps.youtube.music");

            if (!Has(app, "activity", Package + "ProjectionActivity"))
            {
                XmlElement a = doc.CreateElement("activity");
                Set(doc, a, "name", Package + "ProjectionActivity");
                Set(doc, a, "exported", "false");
                Set(doc, a, "excludeFromRecents", "true");
                Set(doc, a, "theme", "@android:style/Theme.Translucent.NoTitleBar.Fullscreen");
                Set(doc, a, "configChanges",
                    "mcc|mnc|locale|touchscreen|keyboard|keyboardHidden|navigation|orientation|screenLayout|uiMode|screenSize|smallestScreenSize|fontScale|layoutDirection|density");
                app.AppendChild(a);
            }
            if (!Has(app, "service", Package + "RecorderService"))
            {
                XmlElement s = doc.CreateElement("service");
                Set(doc, s, "name", Package + "RecorderService");
                Set(doc, s, "exported", "false");
                Set(doc, s, "foregroundServiceType", "mediaProjection");
                app.AppendChild(s);
            }
            doc.Save(file);
        }

        // an android:name="..." attribute, written with the manifest's own android: prefix
        static void Set(XmlDocument doc, XmlElement e, string name, string value)
        {
            XmlAttribute a = doc.CreateAttribute("android", name, Android);
            a.Value = value;
            e.Attributes.Append(a);
        }

        static bool Has(XmlNode parent, string tag, string name)
        {
            foreach (XmlNode n in parent.ChildNodes)
                if (n is XmlElement e && e.Name == tag && e.GetAttribute("name", Android) == name) return true;
            return false;
        }

        static void Permission(XmlDocument doc, XmlElement manifest, string name, string maxSdk = null)
        {
            if (Has(manifest, "uses-permission", name)) return;
            XmlElement p = doc.CreateElement("uses-permission");
            Set(doc, p, "name", name);
            if (maxSdk != null) Set(doc, p, "maxSdkVersion", maxSdk);
            manifest.InsertBefore(p, manifest.FirstChild);
        }

        // <queries><package android:name="..."/></queries>, so the app can see that one is installed
        static void Query(XmlDocument doc, XmlElement manifest, string package)
        {
            XmlNode queries = manifest.SelectSingleNode("queries");
            if (queries == null)
            {
                queries = doc.CreateElement("queries");
                manifest.AppendChild(queries);
            }
            if (Has(queries, "package", package)) return;
            XmlElement p = doc.CreateElement("package");
            Set(doc, p, "name", package);
            queries.AppendChild(p);
        }
    }
}
