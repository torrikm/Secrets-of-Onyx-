using UnityEngine;
using UnityEngine.Events;

public class KeyCollectionQuest : MonoBehaviour
{
    [Header("Quest Settings")]
    [SerializeField] private ItemData keyItem;
    [SerializeField] private int requiredCount = 3;
    [SerializeField] private QuestDataSO questData;
    [SerializeField] private bool acceptQuestIfMissing = true;

    [Header("Events")]
    public UnityEvent OnQuestCompleted;

    public int RequiredCount => requiredCount;
    public int CurrentCount => GetKeyCount();
    public bool IsCompleted => CurrentCount >= requiredCount;

    private void Start()
    {
        // Проверяем, не выполнен ли уже этот квест (загрузка сохранения)
        if (questData != null && QuestManager.Instance != null)
        {
            if (QuestManager.Instance.IsQuestCompleted(questData))
            {
                OnQuestCompleted?.Invoke();
                Debug.Log($"[KeyCollectionQuest] Квест '{questData.title}' уже выполнен ранее. События запущены.");
            }
        }
    }

    private int GetKeyCount()
    {
        if (InventoryManager.Instance == null || keyItem == null) return 0;
        
        int count = 0;
        foreach (var slot in InventoryManager.Instance.Slots)
        {
            if (slot == null) continue;
            if (slot.item == keyItem)
            {
                count += slot.quantity;
            }
        }
        return count;
    }

    public bool TryCompleteQuest()
    {
        if (InventoryManager.Instance == null || QuestManager.Instance == null)
        {
            Debug.LogWarning("[KeyCollectionQuest] InventoryManager или QuestManager не найден");
            return false;
        }
        if (keyItem == null)
        {
            Debug.LogWarning("[KeyCollectionQuest] keyItem не назначен");
            return false;
        }

        int count = GetKeyCount();
        if (count < requiredCount)
        {
            Debug.Log($"[KeyCollectionQuest] Недостаточно ключей: {count}/{requiredCount}");
            return false;
        }

        // Удаляем ключи
        for (int i = 0; i < requiredCount; i++)
        {
            InventoryManager.Instance.RemoveItem(keyItem);
        }

        // Обновляем квест
        if (questData != null)
        {
            if (acceptQuestIfMissing && !QuestManager.Instance.HasQuest(questData))
                QuestManager.Instance.AcceptQuest(questData);

            QuestManager.Instance.CompleteQuest(questData);
        }

        OnQuestCompleted?.Invoke();
        return true;
    }
}
