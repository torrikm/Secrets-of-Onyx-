using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerAnimator))]
[RequireComponent(typeof(InteractionDetector))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private PlayerStamina stamina;

    [Header("Input References")]
    [SerializeField] private InputActionReference sprintActionRef;

    private PlayerMovement movement;
    private InteractionDetector interactionDetector;
    private InputAction sprintAction;
    private bool sprintHeld;

    public static event Action<string> OnFocusChanged
    {
        add => InteractionDetector.OnFocusChanged += value;
        remove => InteractionDetector.OnFocusChanged -= value;
    }

    public static void ClearInteractionHint() => InteractionDetector.ClearHint();

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        interactionDetector = GetComponent<InteractionDetector>();
        
        if (stamina == null)
            stamina = GetComponent<PlayerStamina>();

        if (GetComponent<PlayerSfxController>() == null)
            gameObject.AddComponent<PlayerSfxController>();
    }

    private void OnEnable()
    {
        sprintAction = sprintActionRef?.action;
        if (sprintAction != null)
        {
            sprintAction.performed += OnSprintPerformed;
            sprintAction.canceled += OnSprintCanceled;
            if (!sprintAction.enabled) sprintAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (sprintAction != null)
        {
            sprintAction.performed -= OnSprintPerformed;
            sprintAction.canceled -= OnSprintCanceled;
        }
    }

    private void Update()
    {
        HandleSprintFallback();
        HandleSprint();
        HandleStaminaRegen();
    }

    private void HandleSprintFallback()
    {
        if (sprintAction == null)
        {
            var kb = Keyboard.current;
            sprintHeld = kb != null && kb.leftShiftKey.isPressed;
        }
    }

    private void HandleSprint()
    {
        if (stamina == null)
        {
            movement.SetSprinting(sprintHeld && movement.IsMoving);
            return;
        }

        bool canSprint = sprintHeld && movement.IsMoving && stamina.CurrentStamina > 0f;
        
        if (canSprint)
        {
            stamina.TryUseStamina(stamina.GetDrainPerSecond() * Time.deltaTime);
            movement.SetSprinting(true);
        }
        else
        {
            movement.SetSprinting(false);
        }
    }

    private void HandleStaminaRegen()
    {
        if (stamina != null && !movement.IsSprinting)
        {
            stamina.Regenerate(Time.deltaTime);
        }
    }

    public void OnMove(InputValue value)
    {
        movement.SetMoveInput(value.Get<Vector2>());
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            movement.TryJump();
        }
    }

    public void OnInteract(InputValue value)
    {
        if (value.isPressed)
        {
            interactionDetector.TryInteract();
        }
    }

    private void OnSprintPerformed(InputAction.CallbackContext ctx) => sprintHeld = true;
    private void OnSprintCanceled(InputAction.CallbackContext ctx) => sprintHeld = false;
}
