using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RemoveMissingScriptsTool
{
    [MenuItem("Tools/Cleanup/Remove Missing Scripts In Active Scene")]
    public static void RemoveMissingScriptsInActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        int removedTotal = 0;

        foreach (var root in scene.GetRootGameObjects())
        {
            removedTotal += RemoveMissingRecursive(root);
        }

        if (removedTotal > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Cleanup] Removed Missing (Mono Script): {removedTotal}");
        }
        else
        {
            Debug.Log("[Cleanup] No Missing (Mono Script) found in active scene.");
        }
    }

    private static int RemoveMissingRecursive(GameObject go)
    {
        if (go == null) return 0;

        int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

        var t = go.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            removed += RemoveMissingRecursive(t.GetChild(i).gameObject);
        }

        return removed;
    }
}
