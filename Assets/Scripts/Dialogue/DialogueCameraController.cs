using System;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class DialogueCameraController : MonoBehaviour
{
    private Behaviour inputProvider;
    [SerializeField] private CinemachineCamera gameplayCamera;
    [SerializeField] private CinemachineCamera dialogueCamera;
    [Header("Teleport")]
    [SerializeField] private bool teleportPlayerToFairy = true;
    [SerializeField] private string[] teleportOnlyForAssets = { "FairyDialogue", "IntroDialogue" };
    [SerializeField] private Transform fairyTransform;
    [SerializeField] private float teleportDistance = 1.5f;
    [SerializeField] private float teleportHeightOffset = 0f;
    [Header("Input")]
    [SerializeField] private PlayerInput playerInput;
    [Header("Camera Skip")]
    [SerializeField] private string[] skipCameraForAssets = { "GuardsDialogue" };
    private PlayerMovement playerMovement;
    private PlayerAnimator playerAnimator;
    private PlayerController playerController;
    private bool wasEnabledBeforeDialogue = true;
    private bool playerInputWasEnabled = true;
    private bool playerControllerWasEnabled = true;
    private bool gameplayCameraWasEnabled;
    private bool dialogueCameraWasEnabled;
    private int gameplayPriority;
    private int dialoguePriority;
    private bool hasEnteredDialogue;

    private void Start()
    {
        ResolveReferences();
        ApplyInitialCameraState();
    }

    private void OnEnable()
    {
        InkDialogueManager.OnDialogueActiveChanged += HandleDialogueActiveChanged;
    }

    private void OnDisable()
    {
        InkDialogueManager.OnDialogueActiveChanged -= HandleDialogueActiveChanged;
    }

    private void HandleDialogueActiveChanged(bool isActive)
    {
        if (!ResolveReferences())
            return;

        if (isActive)
        {
            if (!hasEnteredDialogue)
                hasEnteredDialogue = true;

            bool shouldTeleport = ShouldTeleportToFairy();

            if (shouldTeleport)
            {
                TryTeleportPlayerInFrontOfFairy();
            }

            if (inputProvider != null)
            {
                wasEnabledBeforeDialogue = inputProvider.enabled;
                inputProvider.enabled = false;
            }
            if (playerInput != null)
            {
                playerInputWasEnabled = playerInput.enabled;
                playerInput.enabled = false;
            }
            if (playerController != null)
            {
                playerControllerWasEnabled = playerController.enabled;
                playerController.enabled = false;
            }

            bool skipCamera = ShouldSkipCameraSwitch();

            if (!skipCamera)
            {
                if (gameplayCamera != null)
                {
                    gameplayCameraWasEnabled = gameplayCamera.enabled;
                    gameplayPriority = gameplayCamera.Priority;
                    gameplayCamera.enabled = false;
                    gameplayCamera.Priority = -100;
                }

                if (dialogueCamera != null)
                {
                    dialogueCameraWasEnabled = dialogueCamera.enabled;
                    dialoguePriority = dialogueCamera.Priority;
                    dialogueCamera.enabled = true;
                    dialogueCamera.Priority = 100;
                }
            }
            
            if (playerMovement != null)
            {
                // Сохраняем гравитацию/CharacterController: не отключаем компонент, просто обнуляем ввод и бег.
                playerMovement.SetMoveInput(Vector2.zero);
                playerMovement.SetSprintInput(false);
            }
            if (playerAnimator != null)
            {
                playerAnimator.ResetToIdle();
                // Не отключаем аниматор, чтобы не ломать физические позы.
            }
        }
        else
        {
            if (!hasEnteredDialogue)
                return;

            if (inputProvider != null)
            {
                inputProvider.enabled = wasEnabledBeforeDialogue;
            }

            bool skipCamera = ShouldSkipCameraSwitch();

            if (!skipCamera)
            {
                if (dialogueCamera != null)
                {
                    dialogueCamera.enabled = dialogueCameraWasEnabled;
                    dialogueCamera.Priority = dialoguePriority;
                }

                if (gameplayCamera != null)
                {
                    gameplayCamera.enabled = gameplayCameraWasEnabled;
                    gameplayCamera.Priority = gameplayPriority;
                }
            }

            if (playerInput != null)
            {
                playerInput.enabled = playerInputWasEnabled;
            }
            if (playerController != null)
            {
                playerController.enabled = playerControllerWasEnabled;
            }
            
            // PlayerMovement/Animator больше не отключаются, ничего не возвращаем.
        }
    }

    private void TryTeleportPlayerInFrontOfFairy()
    {
        if (!teleportPlayerToFairy) return;
        if (fairyTransform == null || playerController == null) return;

        var player = playerController.transform;
        var cc = player.GetComponent<CharacterController>();

        // Отключаем CharacterController перед телепортацией, чтобы он не блокировал изменение позиции
        bool ccWasEnabled = false;
        if (cc != null)
        {
            ccWasEnabled = cc.enabled;
            cc.enabled = false;
        }

        Vector3 forward = fairyTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 targetPos = fairyTransform.position + forward * teleportDistance;
        targetPos.y = player.position.y + teleportHeightOffset;

        player.position = targetPos;

        Vector3 lookDir = fairyTransform.position - player.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            player.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
        }

        // Возвращаем состояние CharacterController и сбрасываем скорость
        if (cc != null)
        {
            cc.enabled = ccWasEnabled;
        }

        if (playerMovement != null)
        {
            playerMovement.ResetVelocity();
        }
    }

    private bool ShouldTeleportToFairy()
    {
        if (!teleportPlayerToFairy) return false;
        
        var mgr = InkDialogueManager.Instance;
        if (mgr == null) return false;
        
        var current = mgr.CurrentAssetName;
        if (string.IsNullOrWhiteSpace(current)) return false;

        // Если в списке разрешенных ассетов пусто, телепортируем всегда (старое поведение)
        if (teleportOnlyForAssets == null || teleportOnlyForAssets.Length == 0) return true;

        for (int i = 0; i < teleportOnlyForAssets.Length; i++)
        {
            if (string.Equals(current, teleportOnlyForAssets[i], StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Также телепортируем, если в названии ассета есть слово Fairy
        if (current.IndexOf("Fairy", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        return false;
    }

    private bool ShouldSkipCameraSwitch()
    {
        if (skipCameraForAssets == null || skipCameraForAssets.Length == 0) return false;
        var mgr = InkDialogueManager.Instance;
        if (mgr == null) return false;
        var current = mgr.CurrentAssetName;
        if (string.IsNullOrWhiteSpace(current)) return false;

        for (int i = 0; i < skipCameraForAssets.Length; i++)
        {
            var name = skipCameraForAssets[i];
            if (string.IsNullOrWhiteSpace(name)) continue;
            if (string.Equals(current, name, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private bool ResolveReferences()
    {
        if (inputProvider != null && playerMovement != null && playerAnimator != null && playerController != null && gameplayCamera != null && dialogueCamera != null)
            return true;

        if (inputProvider == null)
            inputProvider = FindAnyObjectByType<CinemachineInputAxisController>();
        if (playerInput == null)
            playerInput = FindAnyObjectByType<PlayerInput>();
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerAnimator == null)
            playerAnimator = FindAnyObjectByType<PlayerAnimator>();
        if (playerController == null)
            playerController = FindAnyObjectByType<PlayerController>();

        if (gameplayCamera == null)
            gameplayCamera = FindAnyObjectByType<CinemachineCamera>();

        if (fairyTransform == null)
        {
            var fairy = FindAnyObjectByType<FairyDepartureController>(FindObjectsInactive.Include);
            if (fairy != null) fairyTransform = fairy.transform;
        }

        if (dialogueCamera == null)
        {
            var cams = FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                var c = cams[i];
                if (c == null) continue;
                if (c == gameplayCamera) continue;
                if (c.gameObject.name == "DialogueCamera")
                {
                    dialogueCamera = c;
                    break;
                }
            }
        }

        return inputProvider != null || playerMovement != null || playerAnimator != null || playerController != null || gameplayCamera != null || dialogueCamera != null;
    }

    private void ApplyInitialCameraState()
    {
        bool skipCamera = ShouldSkipCameraSwitch();
        if (skipCamera) return;

        if (dialogueCamera != null)
        {
            dialogueCamera.enabled = false;
            dialogueCamera.Priority = -100;
        }

        if (gameplayCamera != null)
        {
            gameplayCamera.enabled = true;
            if (gameplayCamera.Priority < 0) gameplayCamera.Priority = 10;
        }
    }
}
