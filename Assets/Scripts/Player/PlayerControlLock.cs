using UnityEngine;
using Unity.Cinemachine;

public class PlayerControlLock : MonoBehaviour
{
    private PlayerMovement playerMovement;
    private bool movementLocked;
    private bool movementWasEnabled;

    private CinemachineInputAxisController cameraInput;
    private bool cameraLocked;
    private bool cameraWasEnabled;

    private PlayerAnimator playerAnimator;
    private bool animatorWasEnabled;
    private bool animatorEnabledChanged;
    private bool prevCasting;

    public void LockForPuzzle()
    {
        if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null && !movementLocked)
        {
            movementWasEnabled = playerMovement.enabled;
            if (movementWasEnabled)
            {
                playerMovement.enabled = false;
                movementLocked = true;
            }
        }

        if (cameraInput == null) cameraInput = FindAnyObjectByType<CinemachineInputAxisController>();
        if (cameraInput != null && !cameraLocked)
        {
            cameraWasEnabled = cameraInput.enabled;
            if (cameraWasEnabled)
            {
                cameraInput.enabled = false;
                cameraLocked = true;
            }
        }

        if (playerAnimator == null) playerAnimator = FindAnyObjectByType<PlayerAnimator>();
        if (playerAnimator != null)
        {
            animatorWasEnabled = playerAnimator.enabled;
            prevCasting = playerAnimator.IsCasting;

            if (!animatorWasEnabled)
            {
                playerAnimator.enabled = true;
                animatorEnabledChanged = true;
            }

            playerAnimator.ResetToIdle();
            playerAnimator.SetCasting(true);
        }
    }

    public void UnlockAfterPuzzle()
    {
        if (movementLocked && playerMovement != null)
        {
            playerMovement.enabled = movementWasEnabled;
            movementLocked = false;
        }

        if (cameraLocked && cameraInput != null)
        {
            cameraInput.enabled = cameraWasEnabled;
            cameraLocked = false;
        }

        if (playerAnimator != null)
        {
            playerAnimator.SetCasting(prevCasting);
            if (animatorEnabledChanged)
            {
                playerAnimator.enabled = animatorWasEnabled;
                animatorEnabledChanged = false;
            }
        }
    }
}
