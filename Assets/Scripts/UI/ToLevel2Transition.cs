using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ToLevel2Transition : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "Level2";
    [SerializeField] private bool useLoadingScene = true;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;

        if (useLoadingScene)
            SceneFlow.LoadGameViaLoading(nextSceneName);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
    }
}
