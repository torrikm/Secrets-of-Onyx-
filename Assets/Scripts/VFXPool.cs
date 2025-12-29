using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Простой пул VFX с кольцевой очередью: берём старый объект, используем, возвращаем в конец.
/// Предполагается, что у эффекта в ParticleSystem стоит Stop Action = Disable,
/// чтобы после проигрывания он сам выключался.
/// </summary>
public class VFXPool : MonoBehaviour
{
    public static VFXPool Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private GameObject prefab;   // Префаб эффекта
    [SerializeField] private int poolSize = 30;   // Размер пула
    [SerializeField] private Color fallbackColor = new Color(0.8f, 0.9f, 1f, 1f);

    private readonly Queue<GameObject> pool = new Queue<GameObject>();

    private void Awake()
    {
        // Синглтон
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializePool();
    }

    private void InitializePool()
    {
        if (prefab == null)
        {
            prefab = CreateFallbackPrefab();
            if (prefab == null)
            {
                Debug.LogError("[VFXPool] Prefab не назначен и не удалось создать запасной эффект.");
                return;
            }
        }

        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = Instantiate(prefab, transform);
            obj.SetActive(false);
            pool.Enqueue(obj);
        }
    }

    public void Spawn(Vector3 position, Quaternion rotation)
    {
        if (pool.Count == 0) return;

        // 1. Извлекаем объект из начала очереди
        GameObject obj = pool.Dequeue();

        // 2. Устанавливаем позицию и поворот
        obj.transform.SetPositionAndRotation(position, rotation);

        // 3. Перезапускаем VFX (включение объекта само по себе не гарантирует Play при PlayOnAwake = false)
        if (obj.activeSelf)
            obj.SetActive(false);
        obj.SetActive(true);

        var systems = obj.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var ps = systems[i];
            if (ps == null) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Clear(true);
            ps.Play(true);
        }

        // 4. Возвращаем объект в конец очереди
        pool.Enqueue(obj);
    }

    private GameObject CreateFallbackPrefab()
    {
        var go = new GameObject("VFX_Fallback");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        main.startColor = fallbackColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = false;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20, 30) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(fallbackColor, 0f),
                new GradientColorKey(new Color(fallbackColor.r * 0.6f, fallbackColor.g * 0.6f, fallbackColor.b, 0.6f), 0.6f),
                new GradientColorKey(new Color(0.1f, 0.1f, 0.2f, 0.3f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.4f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        var sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
            renderer.material.SetColor("_Color", Color.white);
        }

        // Важно: Stop Action = Disable, чтобы объект выключался сам
        var stopAction = ps.main;
        stopAction.stopAction = ParticleSystemStopAction.Disable;

        go.SetActive(false);
        return go;
    }
}
