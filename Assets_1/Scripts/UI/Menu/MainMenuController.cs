using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class MainMenuController : MonoBehaviour
{
    private VisualElement mainPanel;
    private VisualElement controlsPanel;
    private VisualElement settingsPanel;

    private Button newGameButton;
    private Button continueButton;
    private Button settingsButton;
    private Button controlsButton;
    private Button controlsBackButton;
    private Button quitButton;

    private SettingsController settingsController;

    private void OnEnable()
    {
        Time.timeScale = 1f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        var doc = GetComponent<UIDocument>();
        if (doc == null) return;

        var root = doc.rootVisualElement;
        if (root == null) return;

        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);

        mainPanel = root.Q<VisualElement>("main-panel");
        controlsPanel = root.Q<VisualElement>("controls-panel");
        settingsPanel = root.Q<VisualElement>("settings-panel");

        newGameButton = root.Q<Button>("btn-new-game");
        continueButton = root.Q<Button>("btn-continue");
        settingsButton = root.Q<Button>("btn-settings");
        controlsButton = root.Q<Button>("btn-controls");
        controlsBackButton = root.Q<Button>("btn-controls-back");
        quitButton = root.Q<Button>("btn-quit");

        if (mainPanel != null) mainPanel.style.display = DisplayStyle.Flex;
        if (controlsPanel != null) controlsPanel.style.display = DisplayStyle.None;
        if (settingsPanel != null) settingsPanel.style.display = DisplayStyle.None;

        settingsController = GetComponent<SettingsController>();
        if (settingsController == null)
            settingsController = gameObject.AddComponent<SettingsController>();
        settingsController.Initialize(root);

        if (continueButton != null)
        {
            bool hasSave = SaveManager.Instance != null && SaveManager.Instance.HasSaveFile();
            continueButton.SetEnabled(hasSave);

            continueButton.clicked -= OnContinueClicked;
            continueButton.clicked += OnContinueClicked;
        }

        if (newGameButton != null)
        {
            newGameButton.clicked -= OnNewGameClicked;
            newGameButton.clicked += OnNewGameClicked;
        }

        if (settingsButton != null)
        {
            settingsButton.clicked -= OnSettingsClicked;
            settingsButton.clicked += OnSettingsClicked;
        }

        if (controlsButton != null)
        {
            controlsButton.clicked -= OnControlsClicked;
            controlsButton.clicked += OnControlsClicked;
        }

        if (controlsBackButton != null)
        {
            controlsBackButton.clicked -= OnControlsBackClicked;
            controlsBackButton.clicked += OnControlsBackClicked;
        }

        if (quitButton != null)
        {
            quitButton.clicked -= OnQuitClicked;
            quitButton.clicked += OnQuitClicked;
        }

        var settingsBackBtn = settingsController.GetBackButton();
        if (settingsBackBtn != null)
        {
            settingsBackBtn.clicked -= OnSettingsBackClicked;
            settingsBackBtn.clicked += OnSettingsBackClicked;
        }
    }

    private void OnDisable()
    {
        if (newGameButton != null) newGameButton.clicked -= OnNewGameClicked;
        if (continueButton != null) continueButton.clicked -= OnContinueClicked;
        if (settingsButton != null) settingsButton.clicked -= OnSettingsClicked;
        if (controlsButton != null) controlsButton.clicked -= OnControlsClicked;
        if (controlsBackButton != null) controlsBackButton.clicked -= OnControlsBackClicked;
        if (quitButton != null) quitButton.clicked -= OnQuitClicked;

        if (settingsController != null)
        {
            var settingsBackBtn = settingsController.GetBackButton();
            if (settingsBackBtn != null) settingsBackBtn.clicked -= OnSettingsBackClicked;
        }
    }

    private void OnNewGameClicked()
    {
        Time.timeScale = 1f;

        // Use SaveManager to reset all game data (quests, dialogues, player state)
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.NewGame();
        }
        else
        {
            // Fallback if SaveManager is missing (should not happen if setup correctly)
            Debug.LogWarning("SaveManager missing in Main Menu!");
            PlayerPrefs.DeleteAll();
        }
        
        SceneFlow.LoadGameViaLoading("Level1");
    }

    private void OnContinueClicked()
    {
        Time.timeScale = 1f;

        if (SaveManager.Instance == null)
        {
            SceneFlow.LoadGameViaLoading("Level1");
            return;
        }

        SaveManager.Instance.LoadGame();
        var sceneName = SaveManager.Instance.Data != null && !string.IsNullOrEmpty(SaveManager.Instance.Data.lastSceneName)
            ? SaveManager.Instance.Data.lastSceneName
            : "Level1";

        SceneFlow.LoadGameViaLoading(sceneName);
    }

    private void OnSettingsClicked()
    {
        if (mainPanel != null) mainPanel.style.display = DisplayStyle.None;
        if (settingsPanel != null) settingsPanel.style.display = DisplayStyle.Flex;
        if (settingsController != null) settingsController.ClearSelection();
    }

    private void OnSettingsBackClicked()
    {
        if (settingsController != null) settingsController.ApplySettings();
        if (settingsPanel != null) settingsPanel.style.display = DisplayStyle.None;
        if (mainPanel != null) mainPanel.style.display = DisplayStyle.Flex;
    }

    private void OnControlsClicked()
    {
        if (mainPanel != null) mainPanel.style.display = DisplayStyle.None;
        if (controlsPanel != null) controlsPanel.style.display = DisplayStyle.Flex;
    }

    private void OnControlsBackClicked()
    {
        if (controlsPanel != null) controlsPanel.style.display = DisplayStyle.None;
        if (mainPanel != null) mainPanel.style.display = DisplayStyle.Flex;
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
