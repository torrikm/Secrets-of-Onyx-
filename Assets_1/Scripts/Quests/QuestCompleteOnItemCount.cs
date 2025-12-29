using UnityEngine;

public class QuestCompleteOnItemCount : MonoBehaviour
{
    [SerializeField] private QuestDataSO quest;
    [SerializeField] private ItemData item;
    [SerializeField] private int requiredCount = 3;
    [SerializeField] private bool acceptIfMissing;
    [SerializeField] private bool unlockSecondFormOnComplete;
    [SerializeField] private bool disableAfterComplete = true;

    private void OnEnable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged += Evaluate;

        Evaluate();
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= Evaluate;
    }

    private void Evaluate()
    {
        if (quest == null || item == null) return;
        if (QuestManager.Instance == null) return;
        if (InventoryManager.Instance == null) return;

        if (acceptIfMissing && !QuestManager.Instance.HasQuest(quest))
            QuestManager.Instance.AcceptQuest(quest);

        if (!QuestManager.Instance.IsQuestActive(quest)) return;

        int count = 0;
        var slots = InventoryManager.Instance.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s == null) continue;
            if (s.item == item)
                count += s.quantity;
        }

        if (count >= requiredCount)
        {
            QuestManager.Instance.CompleteQuest(quest);
            if (unlockSecondFormOnComplete)
                PlayerFormState.UnlockSecondForm();
            if (disableAfterComplete)
                gameObject.SetActive(false);
        }
    }
}
