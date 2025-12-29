using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    private Animator animator;
    private PlayerMovement movement;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int IsCastingHash = Animator.StringToHash("IsCasting");
    public bool IsCasting { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.OnJumped += TriggerJump;
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.OnJumped -= TriggerJump;
        }
    }

    private void Update()
    {
        if (movement == null) return;

        float targetSpeed = 0f;
        if (movement.IsMoving)
        {
            targetSpeed = movement.IsSprinting ? 1f : 0.5f;
        }

        animator.SetFloat(SpeedHash, targetSpeed, 0.1f, Time.deltaTime);
        animator.SetBool(IsGroundedHash, movement.IsGrounded);
        animator.SetBool(IsCastingHash, IsCasting);
    }

    private void TriggerJump()
    {
        animator.SetTrigger(JumpHash);
    }
    
    public void ResetToIdle()
    {
        animator.SetFloat(SpeedHash, 0f);
        animator.SetBool(IsGroundedHash, true);
        animator.ResetTrigger(JumpHash);
        SetCasting(false);
    }

    public void SetCasting(bool value)
    {
        IsCasting = value;
        animator.SetBool(IsCastingHash, value);
    }
}
