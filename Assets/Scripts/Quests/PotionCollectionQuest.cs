using UnityEngine;

public class PotionCollectionQuest : MonoBehaviour
{
    [Header("Quest Settings")]
    [SerializeField] private ItemData potionItem;
    [SerializeField] private int requiredCount = 5;
    [SerializeField] private QuestDataSO questData;
    [SerializeField] private bool acceptQuestIfMissing = true;

    [Header("Rewards")]
    [SerializeField] private bool unlockSecondForm = true;

    public int RequiredCount => requiredCount;
    public int CurrentCount => GetPotionCount();
    public bool IsCompleted => CurrentCount >= requiredCount;

    private int GetPotionCount()
    {
        if (InventoryManager.Instance == null || potionItem == null) return 0;
        
        int count = 0;
        foreach (var slot in InventoryManager.Instance.Slots)
        {
            if (slot == null) continue;
            if (slot.item == potionItem)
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
            Debug.LogWarning("[PotionCollectionQuest] InventoryManager или QuestManager не найден");
            return false;
        }
        if (potionItem == null)
        {
            Debug.LogWarning("[PotionCollectionQuest] potionItem не назначен");
            return false;
        }
        if (requiredCount <= 0)
        {
            Debug.LogWarning("[PotionCollectionQuest] requiredCount <= 0");
            return false;
        }

        int count = GetPotionCount();
        if (count < requiredCount)
        {
            Debug.LogWarning($"[PotionCollectionQuest] Недостаточно зелий: {count}/{requiredCount}");
            return false;
        }

        for (int i = 0; i < requiredCount; i++)
        {
            InventoryManager.Instance.RemoveItem(potionItem);
        }

        if (questData != null)
        {
            if (acceptQuestIfMissing && !QuestManager.Instance.HasQuest(questData))
                QuestManager.Instance.AcceptQuest(questData);

            QuestManager.Instance.CompleteQuest(questData);
        }
        else
        {
            Debug.LogWarning("[PotionCollectionQuest] questData не назначен (квест не будет отмечен выполненным)");
        }

        if (unlockSecondForm)
        {
            PlayerFormState.UnlockSecondForm();
        }
        return true;
    }

    private void OnEnable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += OnInventoryChanged;
        }
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= OnInventoryChanged;
        }
    }

    private void OnInventoryChanged()
    {
    }
}
