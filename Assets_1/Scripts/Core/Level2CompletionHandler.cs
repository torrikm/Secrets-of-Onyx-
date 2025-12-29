using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using System.Collections;

public class Level2CompletionHandler : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";
    [SerializeField] private float endScreenSeconds = 6f;
    [SerializeField] private float endFadeSeconds = 0.6f;
    
    private VisualElement root;
    private VisualElement endPanel;
    private Label messageLabel;
    private bool endSequenceStarted;
    private Coroutine fadeRoutine;

    private void Start()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        if (uiDocument != null)
        {
            root = uiDocument.rootVisualElement;
            CreateVictoryUI();
        }
    }

    private void OnEnable()
    {
        InkDialogueManager.OnInkTag += HandleInkTag;
    }

    private void OnDisable()
    {
        InkDialogueManager.OnInkTag -= HandleInkTag;
    }

    private void HandleInkTag(string tag)
    {
        if (endSequenceStarted) return;
        if (tag != "book_final_end") return;

        endSequenceStarted = true;
        ShowVictoryMessage();
        StartCoroutine(ReturnToMenuRoutine());
    }

    public void OnPuzzleSolved()
    {
        Debug.Log("[Level2CompletionHandler] Victory!");
    }

    private void CreateVictoryUI()
    {
        if (root == null) return;

        // Создаем простое сообщение, если его нет в UXML
        var container = new VisualElement();
        container.style.position = Position.Absolute;
        container.style.width = Length.Percent(100);
        container.style.height = Length.Percent(100);
        container.style.justifyContent = Justify.Center;
        container.style.alignItems = Align.Center;
        container.style.backgroundColor = new Color(0, 0, 0, 1f);
        container.style.display = DisplayStyle.None;
        container.style.opacity = 0f;
        container.name = "victory-panel";

        messageLabel = new Label("Тишина возвращается в руины.\n\nПорча рассыпалась пеплом — но эхо её ещё живёт в лесу.\n\nГде-то вдали поднимается новая тень...\n\nПродолжение следует");
        messageLabel.style.color = Color.white;
        messageLabel.style.fontSize = 34;
        messageLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        messageLabel.style.whiteSpace = WhiteSpace.Normal;

        container.Add(messageLabel);
        root.Add(container);

        endPanel = container;
    }

    private void ShowVictoryMessage()
    {
        if (root == null) return;
        if (endPanel == null)
        {
            endPanel = root.Q<VisualElement>("victory-panel");
        }

        if (endPanel == null) return;

        endPanel.style.display = DisplayStyle.Flex;
        endPanel.style.opacity = 0f;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
        fadeRoutine = StartCoroutine(FadeInEndPanel());
    }

    private IEnumerator FadeInEndPanel()
    {
        if (endPanel == null)
        {
            fadeRoutine = null;
            yield break;
        }

        float duration = Mathf.Max(0.01f, endFadeSeconds);
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / duration);
            endPanel.style.opacity = a;
            yield return null;
        }
        endPanel.style.opacity = 1f;
        fadeRoutine = null;
    }

    private IEnumerator ReturnToMenuRoutine()
    {
        yield return new WaitForSeconds(endScreenSeconds);

        if (SaveManager.Instance != null)
            SaveManager.Instance.DeleteSaveFileOnly();
        
        // Сброс прогресса для новой игры (опционально)
        // PlayerPrefs.DeleteAll(); 
        
        // Грузим меню
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
