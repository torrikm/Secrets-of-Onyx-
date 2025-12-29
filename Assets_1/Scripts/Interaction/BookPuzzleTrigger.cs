using UnityEngine;
using UnityEngine.Events;

public class BookPuzzleTrigger : MonoBehaviour, IInteractable
{
    [Header("Components")]
    [SerializeField] private FifteenPuzzle puzzle;
    [SerializeField] private Animator bookAnimator;
    [SerializeField] private SceneAtmosphereController atmosphere;
    [SerializeField] private TextAsset fairyDialogueJson;
    [SerializeField, Tooltip("Куда трясти книгу (по умолчанию сам объект)")] private Transform shakeTarget;
    [SerializeField] private float shakeDuration = 3f;
    [SerializeField] private float shakeMagnitude = 0.4f;
    [SerializeField, Tooltip("Отключать Animator книги перед шейком, чтобы он не перетирал позиции")] private bool disableAnimatorOnShake = true;
    [SerializeField] private AudioClip bookDestroySfx;
    [SerializeField, Range(0f, 1f)] private float bookDestroySfxVolume = 1f;
    
    [Header("State")]
    [SerializeField] private bool isLocked = true;
    [SerializeField] private string lockedMessage = "Книга запечатана тремя замками.";
    [SerializeField] private string interactText = "Открыть Древнюю Книгу";
    [SerializeField] private string interactTextOpened = "Уничтожить книгу";

    [Header("Events")]
    public UnityEvent OnPuzzleSolved;

    [SerializeField, Tooltip("С какой скоростью книга поворачивается к игроку (угол по Y).")] private float lookAtLerpSpeed = 5f;
    [SerializeField, Tooltip("Дополнительный поворот по Y относительно направления на игрока.")] private float lookAtYawOffset = 180f;
    private Transform player;
    private bool facePlayer;
    private bool bookOpened;
    private bool destructionStarted;
    private bool puzzleSolved;
    private bool finalDialogueStarted;

    

    private void Start()
    {
        if (bookAnimator == null)
        {
            bookAnimator = GetComponentInChildren<Animator>(true);
        }

        if (shakeTarget == null) shakeTarget = transform;

        if (atmosphere == null)
        {
            atmosphere = FindAnyObjectByType<SceneAtmosphereController>();
        }

        if (player == null)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            player = go != null ? go.transform : null;
        }

        if (puzzle == null)
        {
            puzzle = FindAnyObjectByType<FifteenPuzzle>();
        }

        RefreshLockStateFromSave();

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameLoaded += RefreshLockStateFromSave;
        }

        if (puzzle != null)
        {
            puzzle.OnPuzzleSolved += HandlePuzzleSolved;
            puzzle.OnPuzzleClosed += HandlePuzzleClosed;
        }
    }

    private void OnDestroy()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameLoaded -= RefreshLockStateFromSave;
        }

        if (puzzle != null)
        {
            puzzle.OnPuzzleSolved -= HandlePuzzleSolved;
            puzzle.OnPuzzleClosed -= HandlePuzzleClosed;
        }
    }

    private void Update()
    {
        if (facePlayer && player != null)
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, lookAtYawOffset, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, lookAtLerpSpeed * Time.deltaTime);
            }
        }
    }

    // Вызывается из UnityEvent в KeyCollectionQuest или из InkTagRouter
    public void Unlock()
    {
        isLocked = false;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SetBookUnlocked(true, saveImmediately: true);
        }
    }

    private void RefreshLockStateFromSave()
    {
        if (SaveManager.Instance == null) return;
        if (SaveManager.Instance.Data == null) return;

        if (SaveManager.Instance.Data.isBookUnlocked)
        {
            isLocked = false;
        }
    }

    public void Interact()
    {
        if (isLocked)
        {
            // Можно добавить звук закрытого замка
            InteractionDetector.ShowHint(lockedMessage);
            return;
        }

        if (puzzle != null)
        {
            if (puzzle.IsGameActive)
            {
                // Во время открытого пазла не показываем подсказки и не даём повторно взаимодействовать
                InteractionDetector.ClearHint();
                return;
            }

            InteractionDetector.ClearHint();

            if (!bookOpened)
            {
                if (bookAnimator != null)
                {
                    bookAnimator.SetTrigger("Open");
                }
                facePlayer = true;
                bookOpened = true;
                if (atmosphere != null) atmosphere.Apply();
                // Обновляем подсказку сразу, так как фокус не меняется, и InteractionDetector не обновит её сам
                InteractionDetector.ShowHint("[E] " + GetInteractText());
            }
            else
            {
                puzzle.StartGame();
            }
        }
        else
        {
            Debug.LogError("[BookPuzzleTrigger] FifteenPuzzle не назначен!");
        }
    }

    public string GetInteractText()
    {
        if (puzzle != null && puzzle.IsGameActive) return null; // не показываем подсказки, пока открыт пазл
        if (isLocked) return "Осмотреть книгу";
        return bookOpened ? interactTextOpened : interactText;
    }

    private void HandlePuzzleSolved()
    {
        Debug.Log("[BookPuzzleTrigger] Пазл решен! Магия очищена.");
        facePlayer = false;
        puzzleSolved = true;

        var qm = QuestManager.Instance;
        if (qm != null)
        {
            var quest = qm.GetQuestByKey("destroy_book");
            if (quest != null && !qm.IsQuestCompleted(quest))
            {
                if (!qm.IsQuestActive(quest))
                {
                    qm.AcceptQuest(quest);
                }
                qm.CompleteQuest(quest);
            }
        }

        OnPuzzleSolved?.Invoke();
        if (atmosphere != null) atmosphere.Restore();
        // Здесь можно запустить катсцену или финальный диалог
    }

    private void HandlePuzzleClosed()
    {
        if (player == null) return;
        if (GetInteractText() == null) return; // если всё ещё открыт/недоступен — не показываем
        InteractionDetector.ShowHint("[E] " + GetInteractText());
        // Атмосферу не возвращаем при простом закрытии — только при победе
        if (puzzleSolved)
        {
            StartCoroutine(HandleBookDestruction());
        }
    }

    private System.Collections.IEnumerator HandleBookDestruction()
    {
        if (destructionStarted) yield break;
        destructionStarted = true;

        if (disableAnimatorOnShake && bookAnimator != null)
        {
            bookAnimator.enabled = false;
        }

        // Шейк книги
        yield return Shake(shakeDuration, shakeMagnitude);

        if (SoundManager.Instance != null)
        {
            var clip = bookDestroySfx != null ? bookDestroySfx : SoundManager.Instance.BookDestroy;
            if (clip != null)
                SoundManager.Instance.PlaySfxAt(transform.position, clip, bookDestroySfxVolume, 1f);
        }

        // Запускаем VFX только через пул
        if (VFXPool.Instance != null)
        {
            VFXPool.Instance.Spawn(transform.position, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning("[BookPuzzleTrigger] VFXPool.Instance не найден — эффект разрушения не сыграет");
        }

        // Скрываем книгу, чтобы её нельзя было трогать/видеть во время диалога
        HideBookVisuals();

        // Готовим финальный диалог: игрок подойдёт к фее и начнёт разговор как обычно
        PrepareFinalDialogue();

        // Уничтожаем книгу
        Destroy(gameObject);
    }

    private void PrepareFinalDialogue()
    {
        if (finalDialogueStarted) return;
        finalDialogueStarted = true;

        Debug.Log("[BookPuzzleTrigger] Финальный диалог подготовлен: FairyDialogue -> book_destroyed_final (подойди к фее и поговори)");
        DialogueProgressStore.SetStartKnot("FairyDialogue", "book_destroyed_final");
    }

    private void HideBookVisuals()
    {
        var cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = false;

        var renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;
    }

    private System.Collections.IEnumerator Shake(float duration, float magnitude)
    {
        var target = shakeTarget;
        if (target == null && bookAnimator != null) target = bookAnimator.transform;
        if (target == null) target = transform;
        if (target == null) yield break;

        Vector3 originalPos = target.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float offsetX = Random.Range(-1f, 1f) * magnitude;
            float offsetY = Random.Range(-1f, 1f) * magnitude;
            target.localPosition = originalPos + new Vector3(offsetX, offsetY, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }
        target.localPosition = originalPos;
    }

}
