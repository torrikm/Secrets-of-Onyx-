using UnityEngine;

public class QuestGiver : MonoBehaviour, IInteractable
{
    [SerializeField] private QuestDataSO questToGive;

    private bool isGiven;

    public void Interact()
    {
        if (questToGive == null || isGiven) return;

        if (QuestManager.Instance != null && !QuestManager.Instance.HasQuest(questToGive))
        {
            QuestManager.Instance.AcceptQuest(questToGive);
            isGiven = true;
        }
    }

    public string GetInteractText()
    {
        if (questToGive == null || isGiven) return string.Empty;
        if (QuestManager.Instance != null && QuestManager.Instance.HasQuest(questToGive)) return string.Empty;

        return $"Взять задание: {questToGive.title}";
    }
}
