using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class LoadingScreenController : MonoBehaviour
{
    private Label loadingLabel;
    private VisualElement progressFill;

    [SerializeField] private float delayBeforeLoadSeconds = 0.25f;
    [SerializeField] private float minDisplaySeconds = 0.75f;
    [SerializeField] private float delayBeforeActivationSeconds = 0.35f;
    [SerializeField] private float progressSmoothSpeed = 1.25f;

    private void OnEnable()
    {
        Time.timeScale = 1f;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;

        var doc = GetComponent<UIDocument>();
        if (doc == null) return;

        var root = doc.rootVisualElement;
        if (root == null) return;

        loadingLabel = root.Q<Label>("loading-label");
        progressFill = root.Q<VisualElement>("progress-fill");

        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        Time.timeScale = 1f;

        var sceneToLoad = SceneFlow.GetNextSceneOrFallback("Level1");
        if (loadingLabel != null) loadingLabel.text = "Загрузка сцены: " + sceneToLoad;

        float shownAt = Time.realtimeSinceStartup;

        if (delayBeforeLoadSeconds > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeLoadSeconds);

        var op = SceneManager.LoadSceneAsync(sceneToLoad);
        if (op == null) yield break;

        op.allowSceneActivation = false;

        float visualProgress = 0f;

        while (op.progress < 0.9f)
        {
            float targetProgress = Mathf.Clamp01(op.progress / 0.9f);
            visualProgress = Mathf.MoveTowards(visualProgress, targetProgress, progressSmoothSpeed * Time.unscaledDeltaTime);

            if (progressFill != null)
                progressFill.style.width = Length.Percent(visualProgress * 100f);

            yield return null;
        }

        while (visualProgress < 0.999f)
        {
            visualProgress = Mathf.MoveTowards(visualProgress, 1f, progressSmoothSpeed * Time.unscaledDeltaTime);
            if (progressFill != null)
                progressFill.style.width = Length.Percent(visualProgress * 100f);
            yield return null;
        }

        if (loadingLabel != null) loadingLabel.text = "Почти готово...";

        float shownFor = Time.realtimeSinceStartup - shownAt;
        if (shownFor < minDisplaySeconds)
            yield return new WaitForSecondsRealtime(minDisplaySeconds - shownFor);

        if (delayBeforeActivationSeconds > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeActivationSeconds);

        op.allowSceneActivation = true;

        while (!op.isDone)
            yield return null;
    }
}
