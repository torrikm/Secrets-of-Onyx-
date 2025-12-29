using UnityEngine;

public class PlayerFormVisuals : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color humanColor = Color.white;
    [SerializeField] private Color secondFormColor = new Color(0.6f, 0.2f, 0.8f); // Фиолетовый

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
    }

    private void OnEnable()
    {
        PlayerFormState.OnFormChanged += UpdateVisuals;
        // Инициализация при старте
        UpdateVisuals(PlayerFormState.CurrentForm);
    }

    private void OnDisable()
    {
        PlayerFormState.OnFormChanged -= UpdateVisuals;
    }

    private void UpdateVisuals(int form)
    {
        if (targetRenderer == null) return;

        // Меняем цвет материала для обозначения формы
        targetRenderer.material.color = form == PlayerFormState.FormSecond ? secondFormColor : humanColor;
    }
}
