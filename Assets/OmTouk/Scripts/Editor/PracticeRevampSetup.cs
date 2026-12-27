using System;
using System.Collections.Generic;
using System.Linq;
using OmTouk.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PracticeRevampSetup
{
    const string PracticeScenePath = "Assets/Scenes/PracticeTutorial.unity";
    const string RacingScenePath = "Assets/Scenes/Racing.unity";

    static readonly string[] RemovedPrefabPaths =
    {
        "Assets/OmTouk/Environment/Scenery/Prefabs/Khmer Stilt House.prefab",
        "Assets/OmTouk/Environment/Scenery/Prefabs/Farm Shelter.prefab",
        "Assets/OmTouk/Environment/Scenery/Prefabs/Festival Pavilion.prefab",
        "Assets/OmTouk/Environment/Scenery/Prefabs/Market Shade.prefab",
        "Assets/OmTouk/Prefabs/OmTouk_Coin.prefab"
    };

    [MenuItem("Om Touk/Phase 6F/Clean Practice Scene (Deserted River)")]
    public static void CleanPracticeScene()
    {
        var scene = EditorSceneManager.OpenScene(PracticeScenePath, OpenSceneMode.Single);
        var removedCounts = new Dictionary<string, int>();
        var toDestroy = new List<GameObject>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            CollectRemovablePrefabs(root.transform, toDestroy, removedCounts);
        }

        // Also remove any non-prefab CoinCollectible objects inside PracticeTutorial.unity.
        foreach (CoinCollectible coin in UnityEngine.Object.FindObjectsByType<CoinCollectible>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (coin != null && !toDestroy.Contains(coin.gameObject))
            {
                toDestroy.Add(coin.gameObject);
                Increment(removedCounts, "CoinCollectible (extra)");
            }
        }

        int destroyed = 0;
        foreach (GameObject go in toDestroy)
        {
            if (go == null) continue;
            Undo.DestroyObjectImmediate(go);
            destroyed++;
        }

        // Remove empty "Course Coins" or "Buildings" container objects only if completely empty.
        foreach (string containerName in new[] { "Course Coins", "Buildings" })
        {
            GameObject container = GameObject.Find(containerName);
            if (container != null && container.transform.childCount == 0 &&
                container.GetComponents<Component>().Length == 1)
            {
                Undo.DestroyObjectImmediate(container);
                Increment(removedCounts, $"Empty container: {containerName}");
            }
        }

        // Re-verify remaining counts of removed prefab types.
        var remainingPrefabs = CountPrefabPaths(scene);
        int remainingCoins = UnityEngine.Object.FindObjectsByType<CoinCollectible>(
            FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        foreach (string path in RemovedPrefabPaths)
        {
            int left = remainingPrefabs.TryGetValue(path, out int c) ? c : 0;
            if (left > 0)
            {
                throw new InvalidOperationException($"PracticeTutorial still contains {left} instances of {path}");
            }
        }

        if (remainingCoins > 0)
        {
            throw new InvalidOperationException($"PracticeTutorial still contains {remainingCoins} CoinCollectible components");
        }

        // Ensure RaceManager in PracticeTutorial has a PracticeTutorialController link if desired at edit time
        // (RaceManager also auto-attaches one safely at runtime).
        RaceManager rm = UnityEngine.Object.FindFirstObjectByType<RaceManager>();
        if (rm != null && rm.GetComponent<PracticeTutorialController>() == null)
        {
            rm.gameObject.AddComponent<PracticeTutorialController>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[Phase6F] Cleaned PracticeTutorial.unity: destroyed {destroyed} objects.");
        foreach (var kv in removedCounts.OrderBy(k => k.Key))
        {
            Debug.Log($"[Phase6F]   Removed {kv.Value}x {kv.Key}");
        }

        // Report preserved vegetation and obstacle counts.
        foreach (string keepPath in new[]
        {
            "Assets/OmTouk/Environment/Scenery/Prefabs/Broadleaf A.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Broadleaf B.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Tall Palm.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Coconut.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Banana Row.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Forest Bush.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Bank Reeds.prefab",
            "Assets/OmTouk/Environment/Scenery/Prefabs/Rice Paddy.prefab",
            "Assets/OmTouk/Environment/Obstacles/River Rock.prefab",
            "Assets/OmTouk/Environment/Obstacles/Mangrove.prefab",
            "Assets/OmTouk/Environment/Obstacles/Floating Log.prefab"
        })
        {
            int count = remainingPrefabs.TryGetValue(keepPath, out int c) ? c : 0;
            Debug.Log($"[Phase6F]   Preserved {count}x {keepPath}");
        }

        // Read-only sanity check that Racing.unity still has its houses and coins.
        var racing = EditorSceneManager.OpenScene(RacingScenePath, OpenSceneMode.Single);
        var racingPrefabs = CountPrefabPaths(racing);
        int racingHouses = racingPrefabs.TryGetValue(RemovedPrefabPaths[0], out int h) ? h : 0;
        int racingCoins = racingPrefabs.TryGetValue("Assets/OmTouk/Prefabs/OmTouk_Coin.prefab", out int rc) ? rc : 0;
        Debug.Log($"[Phase6F] Racing.unity intact check: Khmer Stilt Houses={racingHouses}, Coins={racingCoins}");
        if (racingHouses == 0 || racingCoins == 0)
        {
            throw new InvalidOperationException("Racing.unity is missing expected houses or coins!");
        }
    }

    static void CollectRemovablePrefabs(Transform current, List<GameObject> toDestroy, Dictionary<string, int> counts)
    {
        if (PrefabUtility.IsAnyPrefabInstanceRoot(current.gameObject))
        {
            string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(current.gameObject);
            if (RemovedPrefabPaths.Contains(sourcePath))
            {
                toDestroy.Add(current.gameObject);
                Increment(counts, sourcePath);
                return;
            }
        }

        for (int i = 0; i < current.childCount; i++)
        {
            CollectRemovablePrefabs(current.GetChild(i), toDestroy, counts);
        }
    }

    static Dictionary<string, int> CountPrefabPaths(UnityEngine.SceneManagement.Scene scene)
    {
        var counts = new Dictionary<string, int>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            CountPrefabPathsRecursive(root.transform, counts);
        }
        return counts;
    }

    static void CountPrefabPathsRecursive(Transform current, Dictionary<string, int> counts)
    {
        if (PrefabUtility.IsAnyPrefabInstanceRoot(current.gameObject))
        {
            string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(current.gameObject);
            if (!string.IsNullOrEmpty(sourcePath))
            {
                Increment(counts, sourcePath);
            }
        }

        for (int i = 0; i < current.childCount; i++)
        {
            CountPrefabPathsRecursive(current.GetChild(i), counts);
        }
    }

    static void Increment(Dictionary<string, int> dict, string key)
    {
        dict.TryGetValue(key, out int current);
        dict[key] = current + 1;
    }
}
