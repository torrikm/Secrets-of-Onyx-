using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CaveGateController : MonoBehaviour
{
    [Header("Gate")]
    [SerializeField] private int requiredForm = PlayerFormState.FormSecond;
    [SerializeField] private Collider blockingCollider;

    [Header("Dialogue")]
    [SerializeField] private TextAsset guardsInkAsset;

    [Header("Transition")]
    [SerializeField] private bool loadNextScene;
    [SerializeField] private string nextSceneName = "Level2";
    [SerializeField] private bool useLoadingScene = true;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnEnable()
    {
        PlayerFormState.OnFormChanged += OnFormChanged;
        ApplyGate();
    }

    private void OnDisable()
    {
        PlayerFormState.OnFormChanged -= OnFormChanged;
    }

    private void OnFormChanged(int form)
    {
        ApplyGate();
    }

    private void ApplyGate()
    {
        if (blockingCollider == null) return;
        blockingCollider.enabled = PlayerFormState.CurrentForm != requiredForm;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;

        if (PlayerFormState.CurrentForm != requiredForm)
        {
            if (guardsInkAsset != null && InkDialogueManager.Instance != null)
                InkDialogueManager.Instance.StartDialogue(guardsInkAsset);
            if (blockingCollider != null)
                blockingCollider.enabled = true;
            return;
        }

        if (loadNextScene)
        {
            if (useLoadingScene)
                SceneFlow.LoadGameViaLoading(nextSceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }
}
