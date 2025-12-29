using System;
using UnityEngine;

public class PlayerStamina : MonoBehaviour
{
    [Header("Stamina Settings")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float drainPerSecond = 20f;
    [SerializeField] private float regenPerSecond = 15f;
    [SerializeField] private float regenDelay = 1f;

    [SerializeField] private float currentStamina;
    private float regenTimer;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public float NormalizedStamina => currentStamina / maxStamina;

    public static event Action<float, float> OnStaminaChanged;

    private void Awake()
    {
        currentStamina = maxStamina;
    }

    private void Start()
    {
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public bool TryUseStamina(float amount)
    {
        if (currentStamina <= 0f) return false;
        
        currentStamina = Mathf.Max(0f, currentStamina - amount);
        regenTimer = regenDelay;
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        return true;
    }

    public void Regenerate(float deltaTime)
    {
        if (regenTimer > 0f)
        {
            regenTimer -= deltaTime;
            return;
        }

        if (currentStamina < maxStamina)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + regenPerSecond * deltaTime);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }
    }

    public float GetDrainPerSecond() => drainPerSecond;
}
