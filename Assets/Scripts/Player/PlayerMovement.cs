using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 4.0f;
    [SerializeField] private float runSpeed = 7.0f;
    [SerializeField] private float rotationSpeed = 10.0f;

    [Header("Gravity & Jump")]
    [SerializeField] private float gravity = -15.0f;
    [SerializeField] private float jumpHeight = 1.8f;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float maxSlopeAngle = 45f;
    [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.25f;
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.3f;
    [SerializeField, Min(0f)] private float groundedGraceTime = 0.1f;

    private CharacterController controller;
    private Transform cameraTransform;
    private Vector2 moveInput;
    private Vector3 velocity;
    private bool isGrounded;
    private bool sprintRequested;
    private float lastGroundedTime;

    public bool IsGrounded => isGrounded;
    public bool IsMoving => moveInput.magnitude >= 0.1f;
    public bool IsSprinting { get; private set; }
    public float CurrentSpeed => IsSprinting ? runSpeed : walkSpeed;

    public event System.Action OnJumped;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cameraTransform = Camera.main?.transform;
    }

    private void Update()
    {
        UpdateGroundCheck();
        HandleMovement();
        HandleGravity();
    }

    public void SetMoveInput(Vector2 input) => moveInput = input;
    public void SetSprintInput(bool sprint) => sprintRequested = sprint;

    public void TryJump()
    {
        if (isGrounded && PlayerFormState.CurrentForm != PlayerFormState.FormSecond)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            OnJumped?.Invoke();
        }
        else if (isGrounded && PlayerFormState.CurrentForm == PlayerFormState.FormSecond)
        {
            InteractionDetector.ShowHint("Эта форма очень тяжелая");
            PlayerFormState.RestartWarningHide();
        }
    }

    public bool TryUseSprint(float staminaCost, System.Func<float, bool> canUseStamina)
    {
        if (!sprintRequested || !IsMoving) return false;
        return canUseStamina?.Invoke(staminaCost) ?? false;
    }

    private void UpdateGroundCheck()
    {
        float radius = Mathf.Min(groundCheckRadius, controller.radius);

        Vector3 centerWorld = transform.position + controller.center;
        float bottomOffset = (controller.height * 0.5f) - controller.radius;
        Vector3 bottom = centerWorld + Vector3.down * bottomOffset;

        Vector3 origin = bottom + Vector3.up * (radius + controller.skinWidth + 0.02f);
        float castDistance = Mathf.Max(groundCheckDistance, controller.skinWidth + 0.05f);

        bool groundedNow = false;
        if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, castDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            groundedNow = slopeAngle <= maxSlopeAngle;
        }

        if (controller.isGrounded) groundedNow = true;

        if (groundedNow)
        {
            isGrounded = true;
            lastGroundedTime = Time.time;
        }
        else
        {
            isGrounded = Time.time - lastGroundedTime <= groundedGraceTime;
        }
    }

    private void HandleMovement()
    {
        if (!IsMoving)
        {
            IsSprinting = false;
            return;
        }

        Vector3 moveDirection = new Vector3(moveInput.x, 0f, moveInput.y);
        
        if (cameraTransform != null)
        {
            moveDirection = Quaternion.Euler(0, cameraTransform.eulerAngles.y, 0) * moveDirection;
        }

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        float speed = IsSprinting ? runSpeed : walkSpeed;
        controller.Move(moveDirection.normalized * speed * Time.deltaTime);
    }

    private void HandleGravity()
    {
        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    public void SetSprinting(bool value) => IsSprinting = value;

    // Сброс вертикальной скорости и флагов — полезно после телепорта/загрузки
    public void ResetVelocity()
    {
        velocity = Vector3.zero;
        isGrounded = true;
    }
}
