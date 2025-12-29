using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CaveAccessGate : MonoBehaviour
{
    [SerializeField] private int requiredForm = PlayerFormState.FormSecond;
    [SerializeField] private Collider triggerCollider;
    [SerializeField] private TextAsset guardsInkAsset;

    private bool hasShownGuardsDialogue;
    private bool waitingForGuardsDialogueEnd;

    private void Awake()
    {
        TryAutoBindTriggerCollider();
    }

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnEnable()
    {
        Debug.Log($"[CaveAccessGate] OnEnable - {gameObject.name}");
        PlayerFormState.OnFormChanged += OnFormChanged;
        InkDialogueManager.OnDialogueEnd += OnDialogueEnd;
        ApplyGate();
    }

    private void OnDisable()
    {
        Debug.LogWarning($"[CaveAccessGate] OnDisable - {gameObject.name} was disabled!");
        PlayerFormState.OnFormChanged -= OnFormChanged;
        InkDialogueManager.OnDialogueEnd -= OnDialogueEnd;
    }

    private void OnFormChanged(int form)
    {
        ApplyGate();
    }

    private void ApplyGate()
    {
        TryAutoBindTriggerCollider();
        if (triggerCollider == null) return;

        if (PlayerFormState.CurrentForm == requiredForm)
        {
            triggerCollider.enabled = false;
            triggerCollider.isTrigger = true;
            return;
        }

        triggerCollider.enabled = true;
        triggerCollider.isTrigger = !hasShownGuardsDialogue;
    }

    private void TryAutoBindTriggerCollider()
    {
        if (triggerCollider != null) return;

        var p = transform.parent;
        if (p != null)
        {
            var t = p.Find("TriggerDialogue");
            if (t != null)
            {
                triggerCollider = t.GetComponent<Collider>();
                if (triggerCollider != null) return;
            }
        }

        var go = GameObject.Find("TriggerDialogue");
        if (go != null)
            triggerCollider = go.GetComponent<Collider>();
    }

    private void OnDialogueEnd(string tag)
    {
        Debug.Log($"[CaveAccessGate] OnDialogueEnd called with tag: {tag}");
        if (!waitingForGuardsDialogueEnd) return;
        waitingForGuardsDialogueEnd = false;

        hasShownGuardsDialogue = true;

        TryAutoBindTriggerCollider();

        ApplyGate();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[CaveAccessGate] OnTriggerEnter: {other.gameObject.name} entered {gameObject.name}");
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;

        TryAutoBindTriggerCollider();

        if (PlayerFormState.CurrentForm == requiredForm) return;

        if (PlayerFormState.CurrentForm != requiredForm)
        {
            Debug.Log("[CaveAccessGate] Player in wrong form - starting guards dialogue");
            if (guardsInkAsset != null && InkDialogueManager.Instance != null)
                InkDialogueManager.Instance.StartDialogue(guardsInkAsset);

            waitingForGuardsDialogueEnd = true;
        }
    }
}
