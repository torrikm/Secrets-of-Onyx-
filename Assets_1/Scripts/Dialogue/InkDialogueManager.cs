using UnityEngine;
using Ink.Runtime;
using System;
using UnityEngine.UIElements;

public class InkDialogueManager : MonoBehaviour
{
    public static InkDialogueManager Instance { get; private set; }

    [Header("Default Ink Asset")]
    [SerializeField] private TextAsset defaultInkAsset;

    private Story story;
    private TextAsset currentInkAsset;
    private VisualElement dialogueBox;
    private Label characterName;
    private Label sentenceText;
    private VisualElement choicesContainer;
    private Button continueButton;
    private VisualElement interactHint;
    private bool isActive;
    private bool isProcessingStory;
    private bool wasInterrupted;

    public static event Action<string> OnDialogueStart;
    public static event Action<string> OnDialogueEnd;
    public static event Action<string> OnInkTag;
    public static event Action<bool> OnDialogueActiveChanged;

    public bool IsActive => isActive;
    public string CurrentAssetName => currentInkAsset != null ? currentInkAsset.name : string.Empty;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void BindExternalFunctions()
    {
        if (story == null) return;

        story.BindExternalFunction("HasEnoughPotions", () =>
        {
            var q = FindAnyObjectByType<PotionCollectionQuest>();
            return q != null && q.IsCompleted;
        });

        story.BindExternalFunction("HasEnoughKeys", () =>
        {
            var q = FindAnyObjectByType<KeyCollectionQuest>();
            return q != null && q.IsCompleted;
        });
    }

    public void Initialize(VisualElement root)
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);

        dialogueBox = root.Q<VisualElement>("dialogue-box");
        characterName = root.Q<Label>("character-name");
        sentenceText = root.Q<Label>("sentence-text");
        continueButton = root.Q<Button>("continue-button");
        choicesContainer = root.Q<VisualElement>("choices-container");
        interactHint = root.Q<VisualElement>("interact-hint");

        HideDialogue();

        if (continueButton != null)
        {
            continueButton.clicked -= ContinueStory;
            continueButton.clicked += ContinueStory;
        }
    }

    public void StartDialogue(TextAsset inkAsset = null)
    {
        StartDialogue(inkAsset, string.Empty);
    }

    public void StartDialogue(TextAsset inkAsset, string startKnot)
    {
        var asset = inkAsset ?? defaultInkAsset;
        if (asset == null)
        {
            Debug.LogError("[InkDialogueManager] Ink JSON asset не назначен!");
            return;
        }

        Debug.Log($"[InkDialogueManager] StartDialogue asset='{asset.name}', knot='{(string.IsNullOrWhiteSpace(startKnot) ? "start" : startKnot)}'");

        currentInkAsset = asset;
        story = new Story(asset.text);
        BindExternalFunctions();

        if (story.canContinue || story.currentChoices.Count > 0)
        {
            var knot = string.IsNullOrWhiteSpace(startKnot) ? "start" : startKnot;
            try
            {
                story.ChoosePathString(knot);
            }
            catch
            {
                try
                {
                    story.ChoosePathString("start");
                }
                catch
                {
                }
            }
        }

        isActive = true;
        ShowDialogue();
        ContinueStory();

        if (interactHint != null)
            interactHint.RemoveFromClassList("visible");

        string tag = story != null && story.currentTags != null && story.currentTags.Count > 0 ? story.currentTags[0] : "";
        OnDialogueStart?.Invoke(tag);
    }

    public void JumpToKnot(string knot)
    {
        if (story == null) return;
        if (string.IsNullOrWhiteSpace(knot)) return;

        try
        {
            story.ChoosePathString(knot);
        }
        catch
        {
            return;
        }

        if (isProcessingStory)
        {
            wasInterrupted = true;
        }
        else
        {
            ContinueStory();
        }
    }

    public void ForceEndDialogue()
    {
        if (isActive)
        {
            EndDialogue();
        }
    }

    private void ContinueStory()
    {
        if (story == null) return;

        // Если реплик больше нет, но есть выборы — показываем их
        if (!story.canContinue && story.currentChoices != null && story.currentChoices.Count > 0)
        {
            isProcessingStory = false;
            DisplayChoices();
            return;
        }

        isProcessingStory = true;
        bool displayedText = false;

        // Читаем до тех пор, пока не получим первый отображаемый текст или не закончится контент
        while (story.canContinue)
        {
            wasInterrupted = false;
            string text = story.Continue();

            EmitCurrentTags();

            if (wasInterrupted)
            {
                // Если тег вызвал прыжок, начинаем заново
                isProcessingStory = false;
                ContinueStory();
                return;
            }

            // Показываем текст (если он есть)
            if (!string.IsNullOrWhiteSpace(text))
            {
                ParseText(text);
                displayedText = true;
                break;
            }
        }

        isProcessingStory = false;

        if (displayedText)
        {
            // Если эта реплика последняя и дальше сразу выбор — показываем выборы сразу, без лишнего клика
            if (!story.canContinue && story.currentChoices != null && story.currentChoices.Count > 0)
            {
                DisplayChoices();
                return;
            }

            if (continueButton != null)
                continueButton.style.display = DisplayStyle.Flex;
            if (choicesContainer != null)
                choicesContainer.style.display = DisplayStyle.None;
            return;
        }

        if (story.currentChoices != null && story.currentChoices.Count > 0)
        {
            DisplayChoices();
            return;
        }

        if (!story.canContinue)
        {
            EndDialogue();
        }
        else
        {
            // Если есть продолжение, показываем кнопку "Продолжить"
            if (continueButton != null)
                continueButton.style.display = DisplayStyle.Flex;
            if (choicesContainer != null)
                choicesContainer.style.display = DisplayStyle.None;
        }
    }

    private void ParseText(string text)
    {
        if (text.Contains(":"))
        {
            var parts = text.Split(new[] { ':' }, 2);
            if (characterName != null)
                characterName.text = parts[0].Trim();
            if (sentenceText != null)
                sentenceText.text = parts[1].Trim();
        }
        else
        {
            if (characterName != null)
                characterName.text = "";
            if (sentenceText != null)
                sentenceText.text = text.Trim();
        }
    }

    private void DisplayChoices()
    {
        if (continueButton != null)
            continueButton.style.display = DisplayStyle.None;
        
        if (choicesContainer == null) return;

        choicesContainer.style.display = DisplayStyle.Flex;
        choicesContainer.Clear();

        foreach (Choice choice in story.currentChoices)
        {
            var btn = new Button { text = choice.text };
            int index = choice.index;
            btn.clicked += () => SelectChoice(index);
            choicesContainer.Add(btn);
        }

        // Поднимаем контейнер вариантов над окном, учитывая количество кнопок.
        // Высота кнопки 55 + промежуток 8 (см. Dialogue.uss), добавляем запас.
        var count = story.currentChoices.Count;
        var totalHeight = Mathf.Max(1, count) * 63f - 8f;
        choicesContainer.style.top = -totalHeight - 20f;
    }

    private void SelectChoice(int choiceIndex)
    {
        if (story != null)
        {
            story.ChooseChoiceIndex(choiceIndex);
            ContinueStory();
        }
    }

    private void EndDialogue()
    {
        isActive = false;

        if (continueButton != null)
            continueButton.style.display = DisplayStyle.None;
        
        if (choicesContainer != null)
        {
            choicesContainer.style.display = DisplayStyle.None;
            choicesContainer.Clear();
        }
        
        if (characterName != null)
            characterName.text = string.Empty;
        
        if (sentenceText != null)
            sentenceText.text = string.Empty;

        HideDialogue();

        string tag = story != null && story.currentTags.Count > 0 ? story.currentTags[0] : "";
        OnDialogueEnd?.Invoke(tag);
        story = null;
        currentInkAsset = null;
    }

    private void EmitCurrentTags()
    {
        if (story == null) return;
        if (story.currentTags == null) return;

        for (int i = 0; i < story.currentTags.Count; i++)
        {
            var t = story.currentTags[i];
            if (string.IsNullOrWhiteSpace(t)) continue;
            Debug.Log($"[InkDialogueManager] Emit tag: {t.Trim()}");
            OnInkTag?.Invoke(t.Trim());
        }
    }

    private void ShowDialogue()
    {
        if (dialogueBox != null)
        {
            dialogueBox.AddToClassList("dialogue-visible");
            dialogueBox.style.display = DisplayStyle.Flex;
        }
        
        // Блокируем курсор и отключаем вращение камеры
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        OnDialogueActiveChanged?.Invoke(true);
    }

    private void HideDialogue()
    {
        if (dialogueBox != null)
        {
            dialogueBox.RemoveFromClassList("dialogue-visible");
            dialogueBox.style.display = DisplayStyle.None;
        }
        
        // Возвращаем курсор в нормальное состояние
        UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        UnityEngine.Cursor.visible = false;
        OnDialogueActiveChanged?.Invoke(false);
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.clicked -= ContinueStory;
    }
}
