using UnityEngine;

/// <summary>
/// Простое свечение для подбираемых предметов через эмиссию материала без изменения sharedMaterial.
/// Работает с любым Renderer, который поддерживает свойство _EmissionColor (Standard, URP/Lit).
/// </summary>
public class PickupGlow : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color glowColor = new Color(0.6f, 0.9f, 1f);
    [SerializeField] [Min(0f)] private float emissionIntensity = 2.5f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly MaterialPropertyBlock Mpb = new MaterialPropertyBlock();

    private void Reset()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>(true);
    }

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>(true);

        ApplyGlow();
    }

    private void ApplyGlow()
    {
        if (targetRenderer == null || targetRenderer.sharedMaterial == null) return;

        // Готовим MPB, чтобы не дублировать материал
        targetRenderer.GetPropertyBlock(Mpb);
        Mpb.SetColor(EmissionColorId, glowColor * Mathf.Max(0f, emissionIntensity));
        targetRenderer.SetPropertyBlock(Mpb);

        // Включаем ключ эмиссии, чтобы шейдер рисовал свечение
        var mat = targetRenderer.material; // создаёт инстанс, но нужен для ключа
        if (mat != null && !mat.IsKeywordEnabled("_EMISSION"))
        {
            mat.EnableKeyword("_EMISSION");
        }
    }
}
