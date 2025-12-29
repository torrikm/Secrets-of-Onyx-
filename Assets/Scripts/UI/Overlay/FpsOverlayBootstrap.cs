using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class FpsOverlayBootstrap : MonoBehaviour
{
    public const string PrefKeyShowFps = "settings_show_fps";

    private static FpsOverlayBootstrap instance;

    private UIDocument document;
    private FpsOverlayController controller;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsure()
    {
        Ensure();
        ApplyFromPrefs();
    }

    public static void Ensure()
    {
        if (instance != null) return;

        var existing = Resources.FindObjectsOfTypeAll<FpsOverlayBootstrap>();
        if (existing != null)
        {
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                instance = existing[i];
                return;
            }
        }

        var go = new GameObject("FpsOverlay");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FpsOverlayBootstrap>();
    }

    public static void ApplyFromPrefs()
    {
        if (instance == null) return;
        instance.ApplyVisibility(PlayerPrefs.GetInt(PrefKeyShowFps, 0) == 1);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        document = GetComponent<UIDocument>();
        if (document == null)
            document = gameObject.AddComponent<UIDocument>();

        document.sortingOrder = 1000;

        if (document.visualTreeAsset == null)
        {
            var vta = Resources.Load<VisualTreeAsset>("UI/FpsOverlay");
            if (vta != null)
                document.visualTreeAsset = vta;
        }

        controller = GetComponent<FpsOverlayController>();
        if (controller == null)
            controller = gameObject.AddComponent<FpsOverlayController>();

        TryAdoptPanelSettings();
        ApplyStyleSheet();

        SceneManager.sceneLoaded += OnSceneLoaded;

        ApplyFromPrefs();
    }

    private void OnDestroy()
    {
        if (instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryAdoptPanelSettings();
        ApplyStyleSheet();
        ApplyFromPrefs();
    }

    private void TryAdoptPanelSettings()
    {
        if (document == null) return;

        var docs = FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        for (int i = 0; i < docs.Length; i++)
        {
            var d = docs[i];
            if (d == null || d == document) continue;
            if (d.panelSettings == null) continue;

            document.panelSettings = d.panelSettings;
            return;
        }

        var allPanels = Resources.FindObjectsOfTypeAll<PanelSettings>();
        for (int i = 0; i < allPanels.Length; i++)
        {
            var ps = allPanels[i];
            if (ps == null) continue;

            if (ps.name == "GamePanelSettings")
            {
                document.panelSettings = ps;
                return;
            }
        }

        if (allPanels.Length > 0 && allPanels[0] != null)
            document.panelSettings = allPanels[0];
    }

    private void ApplyStyleSheet()
    {
        if (document == null) return;

        var root = document.rootVisualElement;
        if (root == null) return;

        var sheet = Resources.Load<StyleSheet>("UI/FpsOverlay");
        if (sheet == null) return;

        if (!root.styleSheets.Contains(sheet))
            root.styleSheets.Add(sheet);
    }

    private void ApplyVisibility(bool visible)
    {
        if (controller != null)
            controller.SetVisible(visible);
    }
}
