using System;
using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerFormState : MonoBehaviour
{
    private static PlayerFormState instance;

    public const int FormHuman = 1;
    public const int FormSecond = 2;

    public static event Action<int> OnFormChanged;
    public static event Action<bool> OnSecondFormUnlockedChanged;

    public static bool IsSecondFormUnlocked
    {
        get
        {
            if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return false;
            return SaveManager.Instance.Data.isSecondFormUnlocked;
        }
    }

    public static int CurrentForm
    {
        get
        {
            if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return FormHuman;
            return Mathf.Clamp(SaveManager.Instance.Data.currentForm, FormHuman, FormSecond);
        }
    }

    [Header("Input")]
    [SerializeField] private Key toggleKey = Key.F;
    [SerializeField] private float warningHideDelay = 3f;

    private Coroutine warningHideRoutine;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        if (SaveManager.Instance != null)
        {
            // Sync initial state without triggering form switch animation
            OnSecondFormUnlockedChanged?.Invoke(IsSecondFormUnlocked);

            SaveManager.Instance.OnGameLoaded += OnGameLoaded;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameLoaded -= OnGameLoaded;
        }
    }

    private void OnGameLoaded()
    {
        // Sync loaded state without triggering form switch animation
        OnSecondFormUnlockedChanged?.Invoke(IsSecondFormUnlocked);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb[toggleKey].wasPressedThisFrame)
        {
            ToggleForm();
        }
    }

    public static void UnlockSecondForm()
    {
        if (IsSecondFormUnlocked) return;
        
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.Data.isSecondFormUnlocked = true;
            SaveManager.Instance.SaveGame();
        }

        OnSecondFormUnlockedChanged?.Invoke(true);
    }

    public static void SetForm(int form)
    {
        int target = Mathf.Clamp(form, FormHuman, FormSecond);
        if (target == FormSecond && !IsSecondFormUnlocked)
            target = FormHuman;

        int current = CurrentForm;
        if (current == target) return;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.Data.currentForm = target;
            SaveManager.Instance.SaveGame();
        }

        OnFormChanged?.Invoke(target);
    }

    public static void ToggleForm()
    {
        if (!IsSecondFormUnlocked) return;

        // Проверяем, не идёт ли сейчас переключение формы
        if (PlayerFormSwitcher.IsSwitching)
        {
            InteractionDetector.ShowHint("Подождите, завершается превращение");
            RestartWarningHide();
            return;
        }

        // Проверяем, не на втором ли уровне игрок
        if (SceneManager.GetActiveScene().name == "Level2")
        {
            InteractionDetector.ShowHint("Эта форма неудобная, да и в ней нет нужды");
            RestartWarningHide();
            return;
        }

        if (ShapeshiftRestrictionZone.IsPlayerRestricted(out var warning))
        {
            if (!string.IsNullOrWhiteSpace(warning))
            {
                InteractionDetector.ShowHint(warning);
                RestartWarningHide();
            }
            return;
        }

        StopWarningHide();
        InteractionDetector.ClearHint();
        SetForm(CurrentForm == FormHuman ? FormSecond : FormHuman);
    }

    public static void RestartWarningHide()
    {
        if (instance == null) return;
        StopWarningHide();
        if (instance.warningHideDelay > 0f)
            instance.warningHideRoutine = instance.StartCoroutine(instance.HideWarningAfterDelay());
    }

    private static void StopWarningHide()
    {
        if (instance == null) return;
        if (instance.warningHideRoutine == null) return;

        instance.StopCoroutine(instance.warningHideRoutine);
        instance.warningHideRoutine = null;
    }

    private IEnumerator HideWarningAfterDelay()
    {
        yield return new WaitForSeconds(warningHideDelay);
        InteractionDetector.RestoreLastHint();
        warningHideRoutine = null;
    }
}
