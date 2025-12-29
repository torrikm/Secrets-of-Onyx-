using UnityEngine;
using UnityEngine.UIElements;

public class Level2AutoSetup : MonoBehaviour
{
    [Header("Prefabs & Data")]
    [SerializeField] private GameObject keyPrefab;
    [SerializeField] private ItemData keyItemData;
    [SerializeField] private QuestDataSO keyQuestData;
    [SerializeField] private GameObject bookPrefab; // Префаб книги (визуал)
    [SerializeField] private GameObject fairyPrefab; // Префаб феи
    [SerializeField] private VisualTreeAsset puzzleUXML; // UI для пазла
    [SerializeField] private Sprite puzzleImage; // Картинка для пазла

    [Header("Settings")]
    [SerializeField] private Transform spawnCenter;
    [SerializeField] private float radius = 10f;

    private void Start()
    {
        EnsureManagersExist();
        SetupKeyQuest();
        SetupInkTagRouter(); // Настройка роутера тегов
        SetupPuzzleSystem();
        SetupCompletionHandler();
        SpawnKeys();
        SpawnFairy(); // Спавн феи
    }

    private void ShowIntroSubtitle()
    {
        StartCoroutine(IntroSubtitleRoutine());
    }

    private System.Collections.IEnumerator IntroSubtitleRoutine()
    {
        yield return new WaitForSeconds(1f);
        InteractionDetector.ShowHint("Стражи больше меня не видят, можно вернуть свою форму.");
        
        // Используем метод из PlayerFormState для скрытия через задержку, если он доступен
        // Или просто оставляем, так как InteractionDetector обычно сам управляет состоянием
        // В PlayerFormState есть RestartWarningHide, который вызывает HideWarningAfterDelay
        var formState = FindAnyObjectByType<PlayerFormState>();
        if (formState != null)
        {
            PlayerFormState.RestartWarningHide();
        }
    }

    private void EnsureManagersExist()
    {
        if (SaveManager.Instance == null)
        {
            var go = new GameObject("SaveManager");
            go.AddComponent<SaveManager>();
        }
        
        if (InventoryManager.Instance == null)
        {
            var go = new GameObject("InventoryManager");
            go.AddComponent<InventoryManager>();
        }

        if (InkDialogueManager.Instance == null)
        {
            var go = new GameObject("InkDialogueManager");
            go.AddComponent<InkDialogueManager>();
        }
    }

    private void SetupKeyQuest()
    {
        var quest = FindAnyObjectByType<KeyCollectionQuest>();
        if (quest == null)
        {
            var go = new GameObject("KeyQuest_System");
            quest = go.AddComponent<KeyCollectionQuest>();
        }
        
        Debug.Log("[Level2Setup] Система квестов проверена.");
    }

    private void SetupInkTagRouter()
    {
        var router = FindAnyObjectByType<InkTagRouter>();
        if (router == null)
        {
            var go = new GameObject("InkTagRouter");
            router = go.AddComponent<InkTagRouter>();
        }

        // Настраиваем зависимости роутера через Reflection или предполагаем публичные поля,
        // но так как они [SerializeField] private, мы не можем их задать напрямую из другого скрипта без правки InkTagRouter.
        // Однако для теста это критично. 
        // Я добавлю компонент и попробую найти ссылки, если они есть. 
        // В идеале InkTagRouter сам должен находить их, но он использует SerializedField.
        
        // ВАЖНО: InkTagRouter в Awake/Start или OnEnable должен иметь ссылки.
        // Сейчас мы просто гарантируем что он есть. Но без ссылок теги не сработают.
        // Я использую "грязный" хак с Reflection для настройки приватных полей для авто-теста.
        
        var keyQuest = FindAnyObjectByType<KeyCollectionQuest>();
        if (keyQuest != null)
        {
            SetPrivateField(router, "keyCollectionQuest", keyQuest);
        }
        
        if (keyQuestData != null)
        {
            SetPrivateField(router, "collectKeyQuest", keyQuestData);
        }
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(target, value);
        }
    }

    private void SetupPuzzleSystem()
    {
        // 1. Создаем UI для пазла
        var puzzle = FindAnyObjectByType<FifteenPuzzle>();
        if (puzzle == null)
        {
            var go = new GameObject("Puzzle_UI_System");
            var uiDoc = go.AddComponent<UIDocument>();
            if (puzzleUXML != null) uiDoc.visualTreeAsset = puzzleUXML;
            
            var panels = Resources.FindObjectsOfTypeAll<PanelSettings>();
            if (panels.Length > 0) uiDoc.panelSettings = panels[0];

            puzzle = go.AddComponent<FifteenPuzzle>();
            if (puzzleImage != null) puzzle.PuzzleImage = puzzleImage;
        }

        // 2. Создаем Книгу-Триггер
        var bookTrigger = FindAnyObjectByType<BookPuzzleTrigger>();
        if (bookTrigger == null)
        {
            GameObject bookObj;
            if (bookPrefab != null)
            {
                bookObj = Instantiate(bookPrefab, spawnCenter.position + Vector3.forward * 2, Quaternion.identity);
            }
            else
            {
                bookObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bookObj.name = "Ancient Book (Placeholder)";
                bookObj.transform.position = spawnCenter.position + Vector3.forward * 2;
                bookObj.transform.localScale = new Vector3(0.5f, 0.2f, 0.7f);
                bookObj.GetComponent<Renderer>().material.color = Color.red;
            }

            var col = bookObj.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            bookTrigger = bookObj.AddComponent<BookPuzzleTrigger>();
        }

        // 3. Связываем Квест и Книгу
        var quest = FindAnyObjectByType<KeyCollectionQuest>();
        if (quest != null && bookTrigger != null)
        {
            quest.OnQuestCompleted.RemoveListener(bookTrigger.Unlock);
            quest.OnQuestCompleted.AddListener(bookTrigger.Unlock);
            Debug.Log("[Level2Setup] Квест связан с Книгой (Unlock).");
        }
    }

    private void SetupCompletionHandler()
    {
        var handler = FindAnyObjectByType<Level2CompletionHandler>();
        if (handler == null)
        {
            var go = new GameObject("LevelCompletionHandler");
            var uiDoc = go.AddComponent<UIDocument>();
            // Assign panel settings if needed
            var panels = Resources.FindObjectsOfTypeAll<PanelSettings>();
            if (panels.Length > 0) uiDoc.panelSettings = panels[0];
            
            handler = go.AddComponent<Level2CompletionHandler>();
        }

        var bookTrigger = FindAnyObjectByType<BookPuzzleTrigger>();
        if (bookTrigger != null && handler != null)
        {
            bookTrigger.OnPuzzleSolved.RemoveListener(handler.OnPuzzleSolved);
            bookTrigger.OnPuzzleSolved.AddListener(handler.OnPuzzleSolved);
            Debug.Log("[Level2Setup] Книга связана с Финалом уровня.");
        }
    }

    private void SpawnKeys()
    {
        if (keyPrefab == null) return;

        for (int i = 0; i < 3; i++)
        {
            Vector3 pos = spawnCenter.position + Random.insideUnitSphere * radius;
            pos.y = spawnCenter.position.y;
            
            // Raycast to ground
            if (Physics.Raycast(pos + Vector3.up * 5, Vector3.down, out RaycastHit hit, 10f))
                pos = hit.point + Vector3.up * 0.5f;

            var key = Instantiate(keyPrefab, pos, Quaternion.identity);
            
            // Настраиваем ItemPickup, если нужно переопределить ItemData
            var pickup = key.GetComponent<ItemPickup>();
            if (pickup != null && keyItemData != null)
            {
                // Reflection to set private field 'itemData' if needed, or assume prefab is correct.
                // For test, we assume prefab has correct ItemData or we accept what it has.
            }
        }
        Debug.Log("[Level2Setup] Ключи заспавнены.");
    }

    private void SpawnFairy()
    {
        if (FindAnyObjectByType<InkDialogueTrigger>() != null) return;
        if (fairyPrefab == null) return;

        var center = spawnCenter != null ? spawnCenter.position : transform.position;
        var pos = center + new Vector3(1.5f, 0f, 1.5f);

        Instantiate(fairyPrefab, pos, Quaternion.identity);
        Debug.Log("[Level2Setup] Фея добавлена на сцену.");
    }
}
