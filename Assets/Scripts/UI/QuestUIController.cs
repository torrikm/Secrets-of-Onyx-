using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

public class QuestUIController : MonoBehaviour
{
    [Header("Templates")]
    [SerializeField] private VisualTreeAsset questItemTemplate;

    private VisualElement journalPanel;
    private ScrollView questListContainer;
    private Label titleLabel;
    private Label descLabel;

    private PlayerControls controls;
    private bool isQuestManagerSubscribed;

    private void Awake()
    {
        controls = new PlayerControls();
        controls.Gameplay.Journal.performed += ToggleJournal;
    }

    private void OnEnable()
    {
        controls.Enable();

        var uiDocument = GetComponent<UIDocument>();
        if (uiDocument == null) return;

        var root = uiDocument.rootVisualElement;
        if (root == null) return;

        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);

        journalPanel = root.Q<VisualElement>("journal-panel");
        questListContainer = root.Q<ScrollView>("quest-list");
        titleLabel = root.Q<Label>("quest-title");
        descLabel = root.Q<Label>("quest-description");

        if (questListContainer != null)
        {
            questListContainer.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            questListContainer.verticalScrollerVisibility = ScrollerVisibility.Auto;
        }


        if (journalPanel != null)
            journalPanel.style.display = DisplayStyle.None;

        TrySubscribeQuestManager();
    }

    private void OnDisable()
    {
        controls.Disable();

        TryUnsubscribeQuestManager();

    }

    private void Update()
    {
        if (!isQuestManagerSubscribed)
            TrySubscribeQuestManager();
    }

    private void TrySubscribeQuestManager()
    {
        if (isQuestManagerSubscribed) return;
        if (QuestManager.Instance == null) return;

        QuestManager.Instance.OnQuestListChanged += UpdateQuestList;
        isQuestManagerSubscribed = true;
        UpdateQuestList();
    }

    private void TryUnsubscribeQuestManager()
    {
        if (!isQuestManagerSubscribed) return;
        if (QuestManager.Instance == null) return;

        QuestManager.Instance.OnQuestListChanged -= UpdateQuestList;
        isQuestManagerSubscribed = false;
    }

    private void OnDestroy()
    {
        if (controls != null)
        {
            controls.Gameplay.Journal.performed -= ToggleJournal;
            controls.Dispose();
        }
    }

    private void ToggleJournal(InputAction.CallbackContext context)
    {
        if (journalPanel == null) return;

        bool isVisible = journalPanel.style.display == DisplayStyle.Flex;
        journalPanel.style.display = isVisible ? DisplayStyle.None : DisplayStyle.Flex;

        if (!isVisible)
        {
            UpdateQuestList();
        }
    }


    private void UpdateQuestList()
    {
        if (questListContainer == null || QuestManager.Instance == null) return;

        questListContainer.Clear();

        // Показываем все квесты: сначала активные, затем выполненные
        var allQuests = new List<QuestDataSO>();
        allQuests.AddRange(QuestManager.Instance.ActiveQuests);
        allQuests.AddRange(QuestManager.Instance.CompletedQuests);

        foreach (var quest in allQuests)
        {
            if (questItemTemplate == null) continue;

            var instance = questItemTemplate.Instantiate();
            var button = instance.Q<Button>("quest-item-button");

            if (button != null)
            {
                // Добавляем префикс для выполненных квестов
                var isCompleted = QuestManager.Instance.CompletedQuests.Any(q => q == quest);
                var displayText = isCompleted ? "[✓] " + quest.title : quest.title;
                button.text = displayText;
                
                // Добавляем класс для стилизации выполненных квестов
                if (isCompleted)
                {
                    button.AddToClassList("completed");
                }
                
                button.RegisterCallback<ClickEvent>(evt => ShowDetails(quest));
            }

            questListContainer.Add(instance);
        }
    }

    private void ShowDetails(QuestDataSO quest)
    {
        if (titleLabel != null) titleLabel.text = quest.title;
        if (descLabel != null) descLabel.text = quest.description;
    }

    private void ClearDetails()
    {
        if (titleLabel != null) titleLabel.text = "Выберите задание";
        if (descLabel != null) descLabel.text = "";
    }
}
