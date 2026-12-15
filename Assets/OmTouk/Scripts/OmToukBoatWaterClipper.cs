using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace OmTouk.World
{
    /// <summary>
    /// Tracks active racing boats in Edit Mode and Play Mode without adding any mesh/lid
    /// or modifying the boat prefab hierarchy, feeding their world-to-local transforms to
    /// OmTouk/StylizedWater so water inside each hull space is clipped out cleanly.
    /// </summary>
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public static class OmToukBoatWaterClipper
    {
        const int MaxBoats = 8;
        static readonly int BoatCountId = Shader.PropertyToID("_OmToukBoatCount");
        static readonly int BoatInvMatsId = Shader.PropertyToID("_OmToukBoatInvMats");

        static readonly List<Transform> CachedHulls = new List<Transform>(MaxBoats);
        static readonly Matrix4x4[] InvMatrices = new Matrix4x4[MaxBoats];
        static float s_LastScanTime = -10f;
        static bool s_NeedsScan = true;

#if UNITY_EDITOR
        static OmToukBoatWaterClipper()
        {
            InitializeHooks();
            EditorApplication.hierarchyChanged -= MarkDirty;
            EditorApplication.hierarchyChanged += MarkDirty;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnRuntimeLoad()
        {
            InitializeHooks();
            s_NeedsScan = true;
            s_LastScanTime = -10f;
        }

        static void InitializeHooks()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            s_NeedsScan = true;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => MarkDirty();

        public static void MarkDirty() => s_NeedsScan = true;

        static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            UpdateWaterClipUniforms();
        }

        public static void UpdateWaterClipUniforms()
        {
            float now = Time.realtimeSinceStartup;
            if (s_NeedsScan || (Application.isPlaying && now - s_LastScanTime > 0.5f))
            {
                RefreshHullCache();
                s_NeedsScan = false;
                s_LastScanTime = now;
            }

            int count = 0;
            for (int i = 0; i < CachedHulls.Count && count < MaxBoats; i++)
            {
                Transform t = CachedHulls[i];
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                InvMatrices[count++] = t.worldToLocalMatrix;
            }

            Shader.SetGlobalInt(BoatCountId, count);
            if (count > 0)
                Shader.SetGlobalMatrixArray(BoatInvMatsId, InvMatrices);
        }

        static void RefreshHullCache()
        {
            CachedHulls.Clear();
            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var mf in filters)
            {
                if (mf == null) continue;
                if (mf.gameObject.name == "Boat_Hull" || (mf.sharedMesh != null && mf.sharedMesh.name == "Boat_Hull"))
                {
                    CachedHulls.Add(mf.transform);
                    if (CachedHulls.Count >= MaxBoats) break;
                }
            }
        }
    }
}
