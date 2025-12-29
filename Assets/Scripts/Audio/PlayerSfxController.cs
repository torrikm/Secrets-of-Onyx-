using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerSfxController : MonoBehaviour
{
    [Header("Footsteps")]
    [SerializeField] private AudioClip[] walkFootsteps;
    [SerializeField] private AudioClip[] runFootsteps;
    [SerializeField, Min(0.01f)] private float walkStepInterval = 0.5f;
    [SerializeField, Min(0.01f)] private float runStepInterval = 0.35f;
    [SerializeField, Range(0f, 1f)] private float footstepsVolume = 0.85f;

    [Header("Jump")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.9f;

    [Header("3D")]
    [SerializeField, Range(0f, 1f)] private float spatialBlend = 1f;
    [SerializeField, Min(0.01f)] private float minDistance = 1f;
    [SerializeField, Min(0.01f)] private float maxDistance = 18f;

    private PlayerMovement movement;
    private AudioSource oneShotSource;
    private AudioSource footstepsSource;
    private float stepTimer;
    private bool wasMoving;
    private bool wasSprinting;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();

        oneShotSource = GetComponent<AudioSource>();
        if (oneShotSource == null) oneShotSource = gameObject.AddComponent<AudioSource>();

        oneShotSource.playOnAwake = false;
        oneShotSource.loop = false;
        oneShotSource.spatialBlend = spatialBlend;
        oneShotSource.rolloffMode = AudioRolloffMode.Logarithmic;
        oneShotSource.minDistance = minDistance;
        oneShotSource.maxDistance = maxDistance;

        footstepsSource = gameObject.AddComponent<AudioSource>();
        footstepsSource.playOnAwake = false;
        footstepsSource.loop = false;
        footstepsSource.spatialBlend = spatialBlend;
        footstepsSource.rolloffMode = AudioRolloffMode.Logarithmic;
        footstepsSource.minDistance = minDistance;
        footstepsSource.maxDistance = maxDistance;

        stepTimer = 0f;
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.OnJumped += HandleJumped;
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.OnJumped -= HandleJumped;
        }

        if (footstepsSource != null && footstepsSource.isPlaying)
            footstepsSource.Stop();
    }

    private void Update()
    {
        if (movement == null) return;

        bool moving = movement.IsGrounded && movement.IsMoving;
        bool sprinting = movement.IsSprinting;

        if (!moving)
        {
            if (footstepsSource != null && footstepsSource.isPlaying)
                footstepsSource.Stop();

            stepTimer = 0f;
            wasMoving = false;
            wasSprinting = sprinting;
            return;
        }

        if (!wasMoving)
        {
            stepTimer = 0f;
        }
        else if (wasSprinting != sprinting)
        {
            if (footstepsSource != null && footstepsSource.isPlaying)
                footstepsSource.Stop();
            stepTimer = 0f;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        var clips = sprinting ? ResolveRunClips() : ResolveWalkClips();
        float interval = sprinting ? runStepInterval : walkStepInterval;

        PlayRandom(clips, footstepsVolume);
        stepTimer = interval;

        wasMoving = true;
        wasSprinting = sprinting;
    }

    private void HandleJumped()
    {
        var clip = jumpClip != null ? jumpClip : (SoundManager.Instance != null ? SoundManager.Instance.Jump : null);
        PlayOneShot(clip, jumpVolume);
    }

    private void PlayRandom(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0) return;
        int idx = Random.Range(0, clips.Length);
        PlayFootstep(clips[idx], volume);
    }

    private AudioClip[] ResolveWalkClips()
    {
        if (walkFootsteps != null && walkFootsteps.Length > 0) return walkFootsteps;
        return SoundManager.Instance != null ? SoundManager.Instance.WalkFootsteps : null;
    }

    private AudioClip[] ResolveRunClips()
    {
        if (runFootsteps != null && runFootsteps.Length > 0) return runFootsteps;
        return SoundManager.Instance != null ? SoundManager.Instance.RunFootsteps : null;
    }

    private void PlayFootstep(AudioClip clip, float volume)
    {
        if (clip == null || footstepsSource == null) return;

        float bus = SoundManager.Instance != null ? SoundManager.Instance.SfxBusVolume01 : 1f;
        float finalVolume = Mathf.Clamp01(bus * Mathf.Clamp01(volume));
        footstepsSource.PlayOneShot(clip, finalVolume);
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null || oneShotSource == null) return;

        float bus = SoundManager.Instance != null ? SoundManager.Instance.SfxBusVolume01 : 1f;
        float finalVolume = Mathf.Clamp01(bus * Mathf.Clamp01(volume));
        oneShotSource.PlayOneShot(clip, finalVolume);
    }
}
