using UnityEngine;
using System.Collections;

public class PlayerFormSwitcher : MonoBehaviour
{
    [Header("Модели / Аниматор")]
    [SerializeField] private GameObject humanModel;
    [SerializeField] private GameObject secondFormModel;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController humanController;
    [SerializeField] private RuntimeAnimatorController secondFormController;
    [SerializeField] private Avatar humanAvatar;
    [SerializeField] private Avatar secondFormAvatar;

    [Header("Фейд")]
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private float blackHoldDuration = 0.1f;

    private bool isSwitching;
    private static PlayerFormSwitcher instance;

    public static bool IsSwitching => instance?.isSwitching ?? false;

    private void Awake()
    {
        instance = this;
        if (playerAnimator == null)
            playerAnimator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        PlayerFormState.OnFormChanged += HandleFormChanged;
        // Не вызываем ApplyForm на старте, чтобы не было затемнения
    }

    private void OnDisable()
    {
        PlayerFormState.OnFormChanged -= HandleFormChanged;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void HandleFormChanged(int form)
    {
        if (isSwitching) return;
        StartCoroutine(SwitchWithFade(form));
    }

    private IEnumerator SwitchWithFade(int form)
    {
        isSwitching = true;

        var ui = UIController.Instance;
        if (ui != null)
        {
            ui.RunCustomFade(fadeDuration, blackHoldDuration, () => ApplyForm(form));
            yield return new WaitForSecondsRealtime(fadeDuration * 2f + blackHoldDuration);
        }
        else
        {
            ApplyForm(form);
        }

        isSwitching = false;
    }

    private void ApplyForm(int form)
    {
        bool toSecond = form == PlayerFormState.FormSecond;

        if (playerAnimator == null)
            playerAnimator = GetComponent<Animator>();

        if (humanModel != null)
            humanModel.SetActive(!toSecond);
        if (secondFormModel != null)
            secondFormModel.SetActive(toSecond);

        if (playerAnimator != null)
        {
            playerAnimator.enabled = true;

            DisableChildAnimators(humanModel);
            DisableChildAnimators(secondFormModel);

            if (!toSecond)
            {
                if (humanController != null)
                    playerAnimator.runtimeAnimatorController = humanController;
                if (humanAvatar != null)
                    playerAnimator.avatar = humanAvatar;
            }
            else
            {
                if (secondFormController != null)
                    playerAnimator.runtimeAnimatorController = secondFormController;
                if (secondFormAvatar != null)
                    playerAnimator.avatar = secondFormAvatar;
            }

            playerAnimator.Rebind();
            playerAnimator.Update(0f);
        }
    }

    private void DisableChildAnimators(GameObject modelRoot)
    {
        if (modelRoot == null || playerAnimator == null) return;

        var animators = modelRoot.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            var a = animators[i];
            if (a == null) continue;
            if (a == playerAnimator) continue;
            a.enabled = false;
        }
    }
}
