using UnityEngine;

[RequireComponent(typeof(Collider))]
public class QuestCompleteOnTrigger : MonoBehaviour
{
    [SerializeField] private QuestDataSO quest;
    [SerializeField] private bool acceptIfMissing;
    [SerializeField] private bool disableAfterComplete = true;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (quest == null) return;
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;
        if (QuestManager.Instance == null) return;

        if (acceptIfMissing && !QuestManager.Instance.HasQuest(quest))
            QuestManager.Instance.AcceptQuest(quest);

        if (QuestManager.Instance.IsQuestActive(quest))
        {
            QuestManager.Instance.CompleteQuest(quest);
            if (disableAfterComplete) gameObject.SetActive(false);
        }
    }
}
