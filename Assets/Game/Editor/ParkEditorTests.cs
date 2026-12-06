using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlickCity.EditorTools
{
    /// <summary>
    /// Plays the game and works the park editor the way the buttons do: opens it, adds pieces, copies, turns, raises,
    /// undoes, deletes, skates from it, then changes map and back and checks the park came back as it was saved.
    /// Fails on any error or exception logged while it plays. The player prefs it touches are put back afterwards.
    /// Menu: Flick City → Test Park Editor. Command line (editor closed):
    ///   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.ParkEditorTests.RunBatch -logFile park.log
    /// </summary>
    [InitializeOnLoad]
    public static class ParkEditorTests
    {
        const string Running = "FlickParkTest", Batch = "FlickParkTestBatch", Saved = "FlickParkTestPrefs";
        static readonly string[] IntKeys = { "map", "spot", "seenHelp" };
        static readonly string[] StringKeys = { "park0", "park1" };

        static int frame;
        static readonly StringBuilder log = new StringBuilder();
        static bool failed;
        static int errors;

        static ParkEditorTests()
        {
            if (!SessionState.GetBool(Running, false)) return;
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
        }

        [MenuItem("Flick City/Test Park Editor", priority = 33)]
        public static void RunFromMenu() => Start(false);

        public static void RunBatch() => Start(true);

        static void Start(bool batch)
        {
            // keep what the prefs held, start on Flick City with an empty park and no help screen
            var keep = new List<string>();
            foreach (string k in IntKeys) keep.Add(PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "");
            foreach (string k in StringKeys) keep.Add(PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : "\u0001");
            SessionState.SetString(Saved, string.Join("\u0002", keep));
            PlayerPrefs.SetInt("map", 0);
            PlayerPrefs.SetInt("spot", 0);
            PlayerPrefs.SetInt("seenHelp", 1);
            PlayerPrefs.DeleteKey("park0");
            PlayerPrefs.DeleteKey("park1");
            PlayerPrefs.Save();

            SessionState.SetBool(Running, true);
            SessionState.SetBool(Batch, batch);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.update += Tick;
            Application.logMessageReceived += OnLog;
            EditorApplication.EnterPlaymode();
        }

        static void OnLog(string message, string stack, LogType type)
        {
            // (the editor itself asserts 'SUCCEEDED(hr)' when batch mode enters play mode, with no script stack: not ours)
            if (type == LogType.Error || type == LogType.Exception || (type == LogType.Assert && !string.IsNullOrEmpty(stack)))
            {
                errors++;
                log.AppendLine("LOGGED " + type + ": " + message);
            }
        }

        static void Check(bool ok, string what)
        {
            log.AppendLine((ok ? "ok   " : "FAIL ") + what);
            if (!ok) failed = true;
        }

        static ParkEditor Editor => Game.Instance != null ? Game.Instance.GetComponent<ParkEditor>() : null;

        static object Call(string method, params object[] args)
        {
            MethodInfo m = typeof(ParkEditor).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m == null) throw new MissingMethodException("ParkEditor." + method);
            return m.Invoke(Editor, args);
        }

        static T Field<T>(string name) =>
            (T)typeof(ParkEditor).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Editor);

        static ParkPiece Selected => Field<ParkPiece>("selected");

        static int savedCount;
        static string savedJson;

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            frame++;
            try
            {
                Step();
            }
            catch (Exception e)
            {
                Check(false, "threw " + e);
                Finish();
            }
        }

        static void Step()
        {
            switch (frame)
            {
                case 60:
                {
                    Check(Game.Instance != null && Editor != null, "the game started with a park editor");
                    Check(Editor.Count == 0, "the park starts empty (" + Editor.Count + ")");
                    Game.Instance.OpenParkEditor();
                    Check(Editor.Visible, "the editor opens");
                    Check(Time.timeScale == 0f, "the game is paused while it's open");
                    break;
                }
                case 70:
                {
                    Call("Add", PieceKind.Kicker);
                    ParkPiece kicker = Selected;
                    Check(Editor.Count == 1 && kicker != null && kicker.Kind == PieceKind.Kicker, "ADD puts down a kicker and picks it");
                    Call("Add", PieceKind.LongRail);
                    ParkPiece rail = Selected;
                    Check(Editor.Count == 2, "a second piece");
                    Bounds a = kicker.WorldBounds(), b = rail.WorldBounds();
                    a.Expand(-0.1f);
                    Check(!a.Intersects(b), "the second piece went beside the first, not on it (" + F(kicker.transform.position) + ", " + F(rail.transform.position) + ")");
                    Check(Mathf.Abs(rail.transform.position.y - kicker.transform.position.y) < 0.3f, "both on the ground");

                    Call("Copy");
                    ParkPiece copy = Selected;
                    Check(Editor.Count == 3 && copy != rail && copy.Kind == PieceKind.LongRail, "COPY makes another long rail");
                    float yaw = copy.transform.eulerAngles.y;
                    Call("Turn", 1);
                    Check(Mathf.Abs(Mathf.DeltaAngle(yaw + 15f, copy.transform.eulerAngles.y)) < 0.5f, "TURN › turns it 15°");
                    // its grind line turned with it
                    GrindRail line = copy.GetComponentInChildren<GrindRail>();
                    Vector3 along = (line.B - line.A).normalized, fwd = copy.transform.forward;
                    Check(Mathf.Abs(Vector3.Dot(along, fwd)) > 0.99f, "the rail's grind line turned with it");
                    float y = copy.transform.position.y;
                    Call("Lift", 0.1f);
                    Call("Lift", 0.1f);
                    Check(Mathf.Abs(copy.transform.position.y - (y + 0.2f)) < 0.01f, "UP twice raises it 0.2 m");
                    Check(Mathf.Abs(line.A.y - (copy.transform.position.y + 0.38f + 0.03f)) < 0.02f, "and its grind line went up with it");
                    Call("Undo");
                    Call("Undo");
                    ParkPiece again = FindKind(PieceKind.LongRail, 1);
                    Check(again != null && Mathf.Abs(again.transform.position.y - y) < 0.01f, "UNDO twice takes it back down");
                    Call("Undo");
                    Check(Editor.Count == 3, "UNDO the turn: still three pieces");
                    Call("Undo");
                    Check(Editor.Count == 2, "UNDO the copy: two pieces");
                    // pick the rail and delete it, then bring it back
                    typeof(ParkEditor).GetField("selected", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Editor, FindKind(PieceKind.LongRail, 0));
                    Call("Delete");
                    Check(Editor.Count == 1, "DELETE takes the rail away");
                    Call("Undo");
                    Check(Editor.Count == 2, "UNDO brings it back");
                    // stacking still works when you ask for it: raise the rail onto... just check UP and DOWN limits
                    typeof(ParkEditor).GetField("selected", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Editor, FindKind(PieceKind.Kicker, 0));
                    for (int i = 0; i < 50; i++) Call("Lift", -0.1f);
                    Check(Mathf.Abs(Selected.Lift + 1.5f) < 0.01f, "DOWN stops at 1.5 m under");
                    for (int i = 0; i < 15; i++) Call("Lift", 0.1f);
                    Check(Mathf.Abs(Selected.Lift) < 0.01f, "and comes back to the ground");
                    break;
                }
                case 75:
                {
                    // the pieces are solid: a ray down onto the kicker hits it
                    ParkPiece k = FindKind(PieceKind.Kicker, 0);
                    Vector3 c = k.transform.position;
                    bool hit = Physics.Raycast(c + Vector3.up * 5f, Vector3.down, out RaycastHit h, 10f, ~(1 << 2));
                    Check(hit && h.collider.GetComponentInParent<ParkPiece>() == k, "the kicker is solid");
                    int lines = 0;
                    foreach (GrindRail r in GrindRail.All) if (r.GetComponentInParent<ParkPiece>() != null) lines++;
                    Check(lines == 1, "the long rail's grind line is live (" + lines + ")");
                    savedCount = Editor.Count;
                    savedJson = PlayerPrefs.GetString("park0", "");
                    Check(savedJson.Contains("\"k\":0") && savedJson.Contains("\"k\":12"), "the park is saved: " + savedJson);
                    // skate from the cursor
                    Vector3 focus = Field<Vector3>("focus");
                    Call("Close", true);
                    Check(!Editor.Visible, "SKATE closes the editor");
                    Check(Time.timeScale == 1f, "and the game runs again");
                    Vector3 at = GameObject.Find("Skater").transform.position;
                    Check(new Vector2(at.x - focus.x, at.z - focus.z).magnitude < 0.5f, "the skater starts at the cursor (" + F(at) + " vs " + F(focus) + ")");
                    break;
                }
                case 140:
                    Game.Instance.LoadMap(1);
                    Check(Editor.Count == 0, "World Spots has its own (empty) park");
                    break;
                case 160:
                    Game.Instance.LoadMap(0);
                    break;
                case 170:
                {
                    Check(Editor.Count == savedCount, "back on Flick City the park is back (" + Editor.Count + " of " + savedCount + ")");
                    ParkPiece rail = FindKind(PieceKind.LongRail, 0);
                    int lines = 0;
                    foreach (GrindRail r in GrindRail.All) if (r.GetComponentInParent<ParkPiece>() != null) lines++;
                    Check(rail != null && lines == 1, "with its grind line (" + lines + ")");
                    // the menu and the editor again, then out through MENU
                    Game.Instance.OpenParkEditor();
                    Call("Close", false);
                    Check(!Editor.Visible, "MENU closes the editor to the menu");
                    Finish();
                    break;
                }
            }
        }

        static ParkPiece FindKind(PieceKind kind, int nth)
        {
            // in the editor's own order (the order they were put down, kept through undo)
            foreach (ParkPiece p in Field<List<ParkPiece>>("pieces"))
                if (p != null && p.Kind == kind && nth-- == 0) return p;
            return null;
        }

        static string F(Vector3 v) => "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            Check(errors == 0, errors + " errors logged while playing");
            string[] keep = SessionState.GetString(Saved, "").Split('\u0002');
            for (int i = 0; i < IntKeys.Length && i < keep.Length; i++)
                if (keep[i].Length == 0) PlayerPrefs.DeleteKey(IntKeys[i]);
                else PlayerPrefs.SetInt(IntKeys[i], int.Parse(keep[i]));
            for (int i = 0; i < StringKeys.Length && IntKeys.Length + i < keep.Length; i++)
            {
                string v = keep[IntKeys.Length + i];
                if (v == "\u0001") PlayerPrefs.DeleteKey(StringKeys[i]);
                else PlayerPrefs.SetString(StringKeys[i], v);
            }
            PlayerPrefs.Save();
            bool batch = SessionState.GetBool(Batch, false);
            SessionState.EraseBool(Running);
            Debug.Log("[Flick City] Park editor test\n" + log + (failed ? "SOMETHING FAILED" : "ALL OK"));
            EditorApplication.ExitPlaymode();
            if (batch) EditorApplication.Exit(failed ? 1 : 0);
        }
    }
}
