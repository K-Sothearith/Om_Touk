using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    /// <summary>Inspector buttons for the RiverEnvironment component.</summary>
    [CustomEditor(typeof(RiverEnvironment))]
    public sealed class RiverEnvironmentInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var env = (RiverEnvironment)target;

            EditorGUILayout.HelpBox(
                "Edit the river by selecting 'River_Spline' and moving its knots/tangents in the Scene View, " +
                "or change the values below, then press 'Regenerate'. With Auto Regenerate on, meshes rebuild automatically " +
                "about half a second after you stop editing. Meshes are saved as assets, so no Play Mode is needed.",
                MessageType.Info);

            DrawDefaultInspector();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Regenerate Environment", GUILayout.Height(28)))
                    RiverEnvironmentGenerator.Generate(env);
                if (GUILayout.Button("Select Spline", GUILayout.Height(28)) && env.riverSpline != null)
                    Selection.activeGameObject = env.riverSpline.gameObject;
            }
            if (GUILayout.Button("Reset Spline To Default Layout"))
            {
                if (env.riverSpline != null && EditorUtility.DisplayDialog("Reset river spline",
                        "Replace the current river spline with the default winding layout?", "Reset", "Cancel"))
                {
                    Undo.RecordObject(env.riverSpline, "Reset river spline");
                    RiverEnvironmentGenerator.CreateDefaultSpline(env.riverSpline);
                    if (env.originalProfileLength > 0f)
                        RiverEnvironmentGenerator.AppendCourseExtension(env.riverSpline);
                    RiverEnvironmentGenerator.Generate(env);
                }
            }
        }
    }

    /// <summary>
    /// Regenerates the environment shortly after the river spline is edited (debounced, Edit Mode only).
    /// </summary>
    [InitializeOnLoad]
    public static class RiverAutoRegenerate
    {
        const double Delay = 0.6;
        static double due = -1;
        static RiverEnvironment pending;

        static RiverAutoRegenerate()
        {
            Spline.Changed += OnSplineChanged;
            EditorApplication.update += Tick;
        }

        static void OnSplineChanged(Spline spline, int knotIndex, SplineModification modification)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            foreach (var env in Object.FindObjectsByType<RiverEnvironment>(FindObjectsSortMode.None))
            {
                if (!env.autoRegenerate || env.riverSpline == null || env.waterMaterial == null) continue;
                if (!env.riverSpline.Splines.Contains(spline)) continue;
                pending = env;
                due = EditorApplication.timeSinceStartup + Delay;
            }
        }

        static void Tick()
        {
            if (due < 0 || EditorApplication.timeSinceStartup < due) return;
            due = -1;
            if (pending != null && !EditorApplication.isPlayingOrWillChangePlaymode)
                RiverEnvironmentGenerator.Generate(pending);
            pending = null;
        }
    }

    public static class RiverEnvironmentMenu
    {
        [MenuItem("Om Touk/Regenerate River Environment")]
        public static void Regenerate()
        {
            var env = Object.FindFirstObjectByType<RiverEnvironment>();
            if (env == null) { Debug.LogWarning("[OmTouk] No RiverEnvironment in the open scene. Open Assets/Scenes/OmTouk.unity."); return; }
            RiverEnvironmentGenerator.Generate(env);
        }

        [MenuItem("Om Touk/Frame River In Scene View")]
        public static void FrameRiver()
        {
            var env = Object.FindFirstObjectByType<RiverEnvironment>();
            var view = SceneView.lastActiveSceneView;
            if (env == null || view == null) return;
            var b = new Bounds(new Vector3(0f, 0f, env.lastCenterlineLength * 0.5f), new Vector3(450f, 20f, env.lastCenterlineLength + 300f));
            view.Frame(b, false);
        }
    }
}
