using System;
using UnityEngine;

public class CharacterStats : MonoBehaviour
{
    public static event Action<float, float> OnStaminaChanged;

    [Header("Primary Stats")]
    [SerializeField] private int agility = 10;

    [Header("Derived Stats")]
    [SerializeField] private float maxStamina;

    [SerializeField] private float currentStamina;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    private void Awake()
    {
        maxStamina = agility * 10;
        currentStamina = maxStamina;
    }

    private void Start()
    {
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void UseStamina(float amount)
    {
        currentStamina = Mathf.Clamp(currentStamina - amount, 0f, maxStamina);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }

    public void RegenerateStamina(float amount)
    {
        currentStamina = Mathf.Clamp(currentStamina + amount, 0f, maxStamina);
        OnStaminaChanged?.Invoke(currentStamina, maxStamina);
    }
}
