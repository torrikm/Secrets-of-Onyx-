using UnityEngine;

public class InkDialogueTrigger : MonoBehaviour, IInteractable
{
    [Header("Ink Dialogue")]
    [SerializeField] private TextAsset inkAsset;
    [SerializeField] private string npcName = "NPC";

    private void Start()
    {
        if (inkAsset == null)
        {
            Debug.LogWarning($"[InkDialogueTrigger] {gameObject.name}: Ink Asset не назначен!");
        }
    }

    public void Interact()
    {
        if (InkDialogueManager.Instance != null && inkAsset != null)
        {
            string knot = string.Empty;

            var saved = DialogueProgressStore.GetStartKnot(inkAsset.name);
            Debug.Log($"[InkDialogueTrigger] inkAsset.name: '{inkAsset.name}', saved knot: '{saved}'");
            
            if (!string.IsNullOrWhiteSpace(saved))
            {
                knot = saved;
                Debug.Log($"[InkDialogueTrigger] Using saved knot: '{knot}'");
            }

            var ui = UIController.Instance;
            if (ui != null)
                ui.StartDialogueWithFade(inkAsset, knot);
            else
                InkDialogueManager.Instance.StartDialogue(inkAsset, knot);
        }
        else
        {
            if (InkDialogueManager.Instance == null)
                Debug.LogError("[InkDialogueTrigger] InkDialogueManager.Instance == null");
            if (inkAsset == null)
                Debug.LogError($"[InkDialogueTrigger] inkAsset == null на {gameObject.name}");
        }
    }

    public string GetInteractText()
    {
        return $"Поговорить с {npcName}";
    }
}
