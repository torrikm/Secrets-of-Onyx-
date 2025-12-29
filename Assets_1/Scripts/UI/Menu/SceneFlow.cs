using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneFlow
{
    private static string nextSceneName;

    public static void LoadGameViaLoading(string gameplaySceneName)
    {
        nextSceneName = gameplaySceneName;
        SceneManager.LoadScene("LoadingScene");
    }

    public static string GetNextSceneOrFallback(string fallbackSceneName)
    {
        if (string.IsNullOrEmpty(nextSceneName)) return fallbackSceneName;
        var next = nextSceneName;
        nextSceneName = string.Empty; // Clear after retrieval to avoid stale state
        return next;
    }
}
