using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UObject = UnityEngine.Object;


public class UIController : MonoBehaviour // Переименуйте, если нужно
{
    public static UIController Instance { get; private set; }

    // ... (переменные для инвентаря) ...
    private VisualElement staminaBar;
    private VisualElement staminaFill;
    private Label staminaText;

    // Подсказка взаимодействия
    private VisualElement interactHint;
    private Label interactText;

    private bool isInkDialogueActive;
    private string lastHint;

    private VisualElement questToast;
    private Label questToastLabel;
    [SerializeField] private float questToastSeconds = 2f;
    private Coroutine questToastRoutine;
    private bool questEventsSubscribed;
    private Coroutine questSubscribeRoutine;

    private VisualElement saveIndicator;
    private VisualElement saveSpinner;
    [SerializeField] private float saveIndicatorMinSeconds = 0.4f;
    private float lastSaveStartedAt;
    private Coroutine saveIndicatorHideRoutine;
    private IVisualElementScheduledItem saveSpinnerSchedule;
    private float saveSpinnerAngle;
    private bool saveEventsSubscribed;
    private Coroutine saveSubscribeRoutine;

    // Затемнение экрана
    private VisualElement rootElement;
    private VisualElement screenFade;
    [SerializeField] private float dialogueFadeDuration = 0.35f;
    [SerializeField] private float dialogueBlackHoldDuration = 1f;
    private bool isDialogueFading;
    private Coroutine hintFadeRoutine;
    [SerializeField] private float hintFadeDuration = 0.4f;
    private Coroutine customFadeRoutine;

    [Header("Субтитры")]
    [SerializeField] private float level2IntroSubtitleDelay = 1f;
    private Coroutine level2IntroSubtitleRoutine;

    private void OnEnable()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) return;

        var root = GetComponent<UIDocument>().rootVisualElement;
        rootElement = root;

        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);
        
        // --- Логика для HUD ---
        staminaBar = root.Q<VisualElement>("stamina-bar");
        staminaFill = root.Q<VisualElement>("stamina-fill");
        staminaText = root.Q<Label>("stamina-text");

        // --- Подсказка взаимодействия ---
        interactHint = root.Q<VisualElement>("interact-hint");
        interactText = root.Q<Label>("interact-text");
        if (interactHint != null)
        {
            // убеждаемся, что по умолчанию скрыта
            interactHint.RemoveFromClassList("visible");

            interactHint.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, 0f));
            interactHint.style.borderLeftWidth = 0;
            interactHint.style.borderRightWidth = 0;
            interactHint.style.borderTopWidth = 0;
            interactHint.style.borderBottomWidth = 0;
        }

        // Подписываем наш метод на события
        PlayerStamina.OnStaminaChanged += UpdateStaminaUI;
        PlayerController.OnFocusChanged += HandleFocusChanged;

        InkDialogueManager.OnDialogueStart += HandleInkDialogueStart;
        InkDialogueManager.OnDialogueEnd += HandleInkDialogueEnd;

        EnsureQuestToastUI(root);
        questSubscribeRoutine = StartCoroutine(SubscribeQuestEventsWhenReady());

        EnsureSaveIndicatorUI(root);
        saveSubscribeRoutine = StartCoroutine(SubscribeSaveEventsWhenReady());

        EnsureScreenFade(root);

        var stamina = UObject.FindAnyObjectByType<PlayerStamina>();
        if (stamina != null)
        {
            UpdateStaminaUI(stamina.CurrentStamina, stamina.MaxStamina);
        }

        // Запускаем ожидание InkDialogueManager для инициализации
        StartCoroutine(InitializeInkDialogueManagerWhenReady(root));

        SceneManager.sceneLoaded += HandleSceneLoaded;
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }


    private void EnsureScreenFade(VisualElement root)
    {
        if (root == null) return;
        if (screenFade != null) return;

        screenFade = new VisualElement();
        screenFade.name = "screen-fade";
        screenFade.style.position = Position.Absolute;
        screenFade.style.left = 0;
        screenFade.style.right = 0;
        screenFade.style.top = 0;
        screenFade.style.bottom = 0;
        screenFade.style.backgroundColor = new Color(0f, 0f, 0f, 1f);
        screenFade.style.opacity = 0f;
        screenFade.pickingMode = PickingMode.Ignore;

        root.Add(screenFade);
        screenFade.BringToFront();
    }

    public void StartDialogueWithFade(TextAsset inkAsset, string startKnot)
    {
        if (isDialogueFading || screenFade == null || InkDialogueManager.Instance == null)
        {
            InkDialogueManager.Instance?.StartDialogue(inkAsset, startKnot);
            return;
        }

        StartCoroutine(RunDialogueFadeAndStart(inkAsset, startKnot));
    }

    private IEnumerator RunDialogueFadeAndStart(TextAsset inkAsset, string startKnot)
    {
        isDialogueFading = true;

        yield return Fade(0f, 1f, dialogueFadeDuration);

        InkDialogueManager.Instance.StartDialogue(inkAsset, startKnot);

        if (dialogueBlackHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(dialogueBlackHoldDuration);

        yield return Fade(1f, 0f, dialogueFadeDuration);

        isDialogueFading = false;
    }

    /// <summary>
    /// Универсальный фейд: затемнение -> callback -> (опционально hold) -> осветление.
    /// </summary>
    public void RunCustomFade(float fadeDuration, float holdDuration, Action onBlack)
    {
        if (customFadeRoutine != null)
        {
            StopCoroutine(customFadeRoutine);
            customFadeRoutine = null;
        }

        if (screenFade == null)
        {
            onBlack?.Invoke();
            return;
        }

        customFadeRoutine = StartCoroutine(CustomFadeRoutine(fadeDuration, holdDuration, onBlack));
    }

    private IEnumerator CustomFadeRoutine(float fadeDuration, float holdDuration, Action onBlack)
    {
        yield return Fade(0f, 1f, Mathf.Max(0.01f, fadeDuration));
        onBlack?.Invoke();

        if (holdDuration > 0f)
            yield return new WaitForSecondsRealtime(holdDuration);

        yield return Fade(1f, 0f, Mathf.Max(0.01f, fadeDuration));
        customFadeRoutine = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (screenFade == null || duration <= 0f)
        {
            if (screenFade != null) screenFade.style.opacity = to;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float lerp = Mathf.Clamp01(t / duration);
            float value = Mathf.Lerp(from, to, lerp);
            screenFade.style.opacity = value;
            yield return null;
        }
        screenFade.style.opacity = to;
    }


    private IEnumerator InitializeInkDialogueManagerWhenReady(VisualElement root)
    {
        while (InkDialogueManager.Instance == null)
        {
            yield return null;
        }
        
        InkDialogueManager.Instance.Initialize(root);
        Debug.Log("[UIController] InkDialogueManager initialized after wait.");
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level2")
        {
            return;
        }

        if (SaveManager.Instance != null && SaveManager.Instance.Data != null)
        {
            if (SaveManager.Instance.Data.level2IntroSubtitleShown)
                return;

            SaveManager.Instance.Data.level2IntroSubtitleShown = true;
            SaveManager.Instance.SaveGame();
        }

        if (level2IntroSubtitleRoutine != null)
        {
            StopCoroutine(level2IntroSubtitleRoutine);
            level2IntroSubtitleRoutine = null;
        }

        level2IntroSubtitleRoutine = StartCoroutine(Level2IntroSubtitleRoutine());
    }

    private IEnumerator Level2IntroSubtitleRoutine()
    {
        yield return null;

        float delay = Mathf.Max(0f, level2IntroSubtitleDelay);
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        InteractionDetector.ShowHint("Стражи больше меня не видят, можно вернуть свою форму.");
        PlayerFormState.RestartWarningHide();

        level2IntroSubtitleRoutine = null;
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;

        // ... (отписка от событий инвентаря) ...


        // Обязательно отписываемся, чтобы избежать утечек памяти
        PlayerStamina.OnStaminaChanged -= UpdateStaminaUI;
        PlayerController.OnFocusChanged -= HandleFocusChanged;

        InkDialogueManager.OnDialogueStart -= HandleInkDialogueStart;
        InkDialogueManager.OnDialogueEnd -= HandleInkDialogueEnd;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (level2IntroSubtitleRoutine != null)
        {
            StopCoroutine(level2IntroSubtitleRoutine);
            level2IntroSubtitleRoutine = null;
        }

        if (questSubscribeRoutine != null)
        {
            StopCoroutine(questSubscribeRoutine);
            questSubscribeRoutine = null;
        }

        if (saveSubscribeRoutine != null)
        {
            StopCoroutine(saveSubscribeRoutine);
            saveSubscribeRoutine = null;
        }

        UnsubscribeQuestEvents();
        UnsubscribeSaveEvents();
    }

    private IEnumerator SubscribeQuestEventsWhenReady()
    {
        while (QuestManager.Instance == null)
            yield return null;

        SubscribeQuestEvents();
    }

    private void SubscribeQuestEvents()
    {
        if (questEventsSubscribed) return;
        if (QuestManager.Instance == null) return;

        QuestManager.Instance.OnQuestCompleted += HandleQuestCompleted;
        questEventsSubscribed = true;
    }

    private void UnsubscribeQuestEvents()
    {
        if (!questEventsSubscribed) return;
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestCompleted -= HandleQuestCompleted;
        }
        questEventsSubscribed = false;
    }

    private IEnumerator SubscribeSaveEventsWhenReady()
    {
        while (SaveManager.Instance == null)
            yield return null;

        SubscribeSaveEvents();
    }

    private void SubscribeSaveEvents()
    {
        if (saveEventsSubscribed) return;
        if (SaveManager.Instance == null) return;

        SaveManager.Instance.OnGameSaveStarted += HandleSaveStarted;
        SaveManager.Instance.OnGameSaved += HandleSaveSaved;
        saveEventsSubscribed = true;
    }

    private void UnsubscribeSaveEvents()
    {
        if (!saveEventsSubscribed) return;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameSaveStarted -= HandleSaveStarted;
            SaveManager.Instance.OnGameSaved -= HandleSaveSaved;
        }
        saveEventsSubscribed = false;
    }

    private void EnsureSaveIndicatorUI(VisualElement root)
    {
        if (root == null) return;
        if (saveIndicator != null) return;

        saveIndicator = new VisualElement();
        saveIndicator.name = "save-indicator";
        saveIndicator.style.position = Position.Absolute;
        saveIndicator.style.right = 18;
        saveIndicator.style.top = 18;
        saveIndicator.style.paddingLeft = 12;
        saveIndicator.style.paddingRight = 12;
        saveIndicator.style.paddingTop = 8;
        saveIndicator.style.paddingBottom = 8;
        saveIndicator.style.borderBottomLeftRadius = 10;
        saveIndicator.style.borderBottomRightRadius = 10;
        saveIndicator.style.borderTopLeftRadius = 10;
        saveIndicator.style.borderTopRightRadius = 10;
        saveIndicator.style.backgroundColor = new Color(0f, 0f, 0f, 0.65f);
        saveIndicator.style.display = DisplayStyle.None;

        saveSpinner = new VisualElement();
        saveSpinner.name = "save-spinner";
        saveSpinner.style.width = 22;
        saveSpinner.style.height = 22;
        saveSpinner.style.borderTopLeftRadius = 11;
        saveSpinner.style.borderTopRightRadius = 11;
        saveSpinner.style.borderBottomLeftRadius = 11;
        saveSpinner.style.borderBottomRightRadius = 11;
        saveSpinner.style.borderTopWidth = 3;
        saveSpinner.style.borderRightWidth = 3;
        saveSpinner.style.borderBottomWidth = 3;
        saveSpinner.style.borderLeftWidth = 3;
        saveSpinner.style.borderTopColor = Color.white;
        saveSpinner.style.borderRightColor = new Color(1f, 1f, 1f, 0.25f);
        saveSpinner.style.borderBottomColor = new Color(1f, 1f, 1f, 0.25f);
        saveSpinner.style.borderLeftColor = new Color(1f, 1f, 1f, 0.25f);

        saveIndicator.Add(saveSpinner);
        root.Add(saveIndicator);

        saveSpinnerAngle = 0f;
        saveSpinnerSchedule = saveSpinner.schedule.Execute(() =>
        {
            saveSpinnerAngle += 12f;
            if (saveSpinnerAngle >= 360f) saveSpinnerAngle -= 360f;
            saveSpinner.style.rotate = new Rotate(new Angle(saveSpinnerAngle, AngleUnit.Degree));
        }).Every(16);
        saveSpinnerSchedule.Pause();
    }

    private void HandleSaveStarted()
    {
        if (saveIndicator == null) return;

        lastSaveStartedAt = Time.realtimeSinceStartup;
        saveIndicator.style.display = DisplayStyle.Flex;

        if (saveSpinnerSchedule != null)
            saveSpinnerSchedule.Resume();

        if (saveIndicatorHideRoutine != null)
        {
            StopCoroutine(saveIndicatorHideRoutine);
            saveIndicatorHideRoutine = null;
        }
    }

    private void HandleSaveSaved()
    {
        if (saveIndicator == null) return;

        if (saveIndicatorHideRoutine != null)
        {
            StopCoroutine(saveIndicatorHideRoutine);
            saveIndicatorHideRoutine = null;
        }

        float elapsed = Time.realtimeSinceStartup - lastSaveStartedAt;
        float wait = Mathf.Max(0f, saveIndicatorMinSeconds - elapsed);
        saveIndicatorHideRoutine = StartCoroutine(HideSaveIndicatorAfter(wait));
    }

    private IEnumerator HideSaveIndicatorAfter(float seconds)
    {
        if (seconds > 0f)
            yield return new WaitForSecondsRealtime(seconds);
        saveIndicator.style.display = DisplayStyle.None;

        if (saveSpinnerSchedule != null)
            saveSpinnerSchedule.Pause();
        saveIndicatorHideRoutine = null;
    }

    private void EnsureQuestToastUI(VisualElement root)
    {
        if (root == null) return;
        if (questToast != null) return;

        questToast = new VisualElement();
        questToast.name = "quest-complete-toast";
        questToast.style.position = Position.Absolute;
        questToast.style.left = 0;
        questToast.style.right = 0;
        questToast.style.top = 80;
        questToast.style.height = 60;
        questToast.style.justifyContent = Justify.Center;
        questToast.style.alignItems = Align.Center;
        questToast.style.display = DisplayStyle.None;
        questToast.style.opacity = 0f; // появление делаем через fade, фон убран

        questToastLabel = new Label("КВЕСТ ЗАВЕРШЁН!");
        questToastLabel.style.color = Color.white;
        questToastLabel.style.fontSize = 28;
        questToastLabel.style.unityTextAlign = TextAnchor.MiddleCenter;

        questToast.Add(questToastLabel);
        root.Add(questToast);
    }

    private void HandleQuestCompleted(QuestDataSO quest)
    {
        if (questToast == null) return;

        if (questToastRoutine != null)
        {
            StopCoroutine(questToastRoutine);
            questToastRoutine = null;
        }

        questToastRoutine = StartCoroutine(ShowQuestToastRoutine());
    }

    private IEnumerator ShowQuestToastRoutine()
    {
        questToast.style.display = DisplayStyle.Flex;
        questToast.style.opacity = 0f;

        float fadeIn = 0.25f;
        float hold = Mathf.Max(0.2f, questToastSeconds);
        float fadeOut = 0.25f;

        // Fade in
        yield return FadeElement(questToast, 0f, 1f, fadeIn);
        // Hold
        yield return new WaitForSecondsRealtime(hold);
        // Fade out
        yield return FadeElement(questToast, 1f, 0f, fadeOut);

        questToast.style.display = DisplayStyle.None;
        questToastRoutine = null;
    }

    private IEnumerator FadeElement(VisualElement element, float from, float to, float duration)
    {
        if (element == null || duration <= 0f)
        {
            element.style.opacity = to;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float lerp = Mathf.Clamp01(t / duration);
            element.style.opacity = Mathf.Lerp(from, to, lerp);
            yield return null;
        }
        element.style.opacity = to;
    }

    private void HandleInkDialogueStart(string tag)
    {
        isInkDialogueActive = true;
        PlayerController.ClearInteractionHint();

        if (interactHint != null)
            interactHint.RemoveFromClassList("visible");
        if (interactText != null)
            interactText.text = string.Empty;
    }

    private void HandleInkDialogueEnd(string tag)
    {
        isInkDialogueActive = false;
        HandleFocusChanged(lastHint);
    }

    // Показ/скрытие подсказки по событию от PlayerController
    private void HandleFocusChanged(string hint)
    {
        if (interactHint == null || interactText == null) return;

        lastHint = hint;

        if (isInkDialogueActive)
        {
            StopHintFade();
            interactHint.RemoveFromClassList("visible");
            interactHint.style.opacity = 0f;
            interactText.text = string.Empty;
            return;
        }

        if (string.IsNullOrEmpty(hint))
        {
            StopHintFade();
            if (hintFadeDuration > 0f)
                hintFadeRoutine = StartCoroutine(FadeHint(1f, 0f, hintFadeDuration, true));
            else
            {
                interactHint.RemoveFromClassList("visible");
                interactHint.style.opacity = 0f;
                interactText.text = string.Empty;
            }
        }
        else
        {
            StopHintFade();
            interactText.text = hint;
            interactHint.AddToClassList("visible");
            interactHint.style.opacity = 1f;
        }
    }

    private void StopHintFade()
    {
        if (hintFadeRoutine != null)
        {
            StopCoroutine(hintFadeRoutine);
            hintFadeRoutine = null;
        }
    }

    private IEnumerator FadeHint(float from, float to, float duration, bool clearOnFinish)
    {
        if (interactHint == null || interactText == null)
        {
            hintFadeRoutine = null;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float lerp = Mathf.Clamp01(t / duration);
            float value = Mathf.Lerp(from, to, lerp);
            interactHint.style.opacity = value;
            yield return null;
        }

        interactHint.style.opacity = to;
        if (clearOnFinish)
        {
            interactHint.RemoveFromClassList("visible");
            interactText.text = string.Empty;
        }

        hintFadeRoutine = null;
    }

    // Этот метод будет вызываться автоматически при изменении выносливости
    private void UpdateStaminaUI(float currentStamina, float maxStamina)
    {
        if (staminaFill == null) return;
        if (maxStamina <= 0f) return;

        float t = Mathf.Clamp01(currentStamina / maxStamina);
        staminaFill.style.width = Length.Percent(t * 100f);
    }
}
