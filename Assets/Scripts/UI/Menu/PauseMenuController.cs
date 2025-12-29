using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    private VisualElement pauseRoot;
    private VisualElement pauseMainPanel;
    private VisualElement pauseControlsPanel;

    private Button resumeButton;
    private Button controlsButton;
    private Button controlsBackButton;
    private Button mainMenuButton;
    private Button quitButton;

    private bool isPaused;
    private bool initialized;
    private bool sceneHooked;

    private void Awake()
    {
        // Страхуемся при входе в сцену: снимаем паузу и возвращаем курсор/таймер.
        ResetPauseState();
        initialized = false;
    }

    private void OnEnable()
    {
        if (!sceneHooked)
        {
            SceneManager.sceneLoaded += OnSceneLoadedReset;
            sceneHooked = true;
        }

        var doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            ResetPauseState();
            return;
        }

        var root = doc.rootVisualElement;
        if (root == null)
        {
            ResetPauseState();
            return;
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);

        pauseRoot = root.Q<VisualElement>("pause-root");
        pauseMainPanel = root.Q<VisualElement>("pause-main-panel");
        pauseControlsPanel = root.Q<VisualElement>("pause-controls-panel");

        resumeButton = root.Q<Button>("btn-resume");
        controlsButton = root.Q<Button>("btn-pause-controls");
        controlsBackButton = root.Q<Button>("btn-pause-controls-back");
        mainMenuButton = root.Q<Button>("btn-main-menu");
        quitButton = root.Q<Button>("btn-quit-game");

        if (resumeButton != null)
        {
            resumeButton.clicked -= Resume;
            resumeButton.clicked += Resume;
        }

        if (controlsButton != null)
        {
            controlsButton.clicked -= ShowControls;
            controlsButton.clicked += ShowControls;
        }

        if (controlsBackButton != null)
        {
            controlsBackButton.clicked -= ShowMain;
            controlsBackButton.clicked += ShowMain;
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.clicked -= GoToMainMenu;
            mainMenuButton.clicked += GoToMainMenu;
        }

        if (quitButton != null)
        {
            quitButton.clicked -= Quit;
            quitButton.clicked += Quit;
        }

        ResetPauseState();
        initialized = true;
    }

    private void OnDisable()
    {
        // Страховка от залипания паузы при выгрузке/смене сцен
        ResetPauseState();
        if (sceneHooked)
        {
            SceneManager.sceneLoaded -= OnSceneLoadedReset;
            sceneHooked = false;
        }
        if (resumeButton != null) resumeButton.clicked -= Resume;
        if (controlsButton != null) controlsButton.clicked -= ShowControls;
        if (controlsBackButton != null) controlsBackButton.clicked -= ShowMain;
        if (mainMenuButton != null) mainMenuButton.clicked -= GoToMainMenu;
        if (quitButton != null) quitButton.clicked -= Quit;
    }

    private void Update()
    {
        if (!initialized) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    private void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        InteractionDetector.SetHintsSuspended(true, clear: true);
        TryClosePuzzle();
        ShowMain();
        if (pauseRoot != null) pauseRoot.style.display = DisplayStyle.Flex;

        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    private void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
        InteractionDetector.SetHintsSuspended(false, clear: true);
        HidePauseUI();

        bool dialogueActive = InkDialogueManager.Instance != null && InkDialogueManager.Instance.IsActive;
        UnityEngine.Cursor.lockState = dialogueActive ? CursorLockMode.None : CursorLockMode.Locked;
        UnityEngine.Cursor.visible = dialogueActive ? true : false;
    }

    private void ResetPauseState()
    {
        isPaused = false;
        Time.timeScale = 1f;
        HidePauseUI();
        var scene = SceneManager.GetActiveScene().name;
        bool inMainMenu = scene == "MainMenuScene";
        UnityEngine.Cursor.lockState = inMainMenu ? CursorLockMode.None : CursorLockMode.Locked;
        UnityEngine.Cursor.visible = true;
        InteractionDetector.SetHintsSuspended(isPaused, clear: true);
    }

    private void TryClosePuzzle()
    {
        var puzzle = FindAnyObjectByType<FifteenPuzzle>();
        if (puzzle != null)
        {
            puzzle.ForceClose();
        }
    }

    private void OnSceneLoadedReset(Scene scene, LoadSceneMode mode)
    {
        ResetPauseState();
    }

    private void HidePauseUI()
    {
        if (pauseRoot != null) pauseRoot.style.display = DisplayStyle.None;
        if (pauseMainPanel != null) pauseMainPanel.style.display = DisplayStyle.Flex;
        if (pauseControlsPanel != null) pauseControlsPanel.style.display = DisplayStyle.None;
    }

    private void ShowMain()
    {
        if (pauseMainPanel != null) pauseMainPanel.style.display = DisplayStyle.Flex;
        if (pauseControlsPanel != null) pauseControlsPanel.style.display = DisplayStyle.None;
    }

    private void ShowControls()
    {
        if (pauseMainPanel != null) pauseMainPanel.style.display = DisplayStyle.None;
        if (pauseControlsPanel != null) pauseControlsPanel.style.display = DisplayStyle.Flex;
    }

    private void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (SaveManager.Instance != null)
            SaveManager.Instance.SaveGame();
        SceneManager.LoadScene("MainMenuScene");
    }

    private void Quit()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
