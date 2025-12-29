using System.Collections;
using UnityEngine;

public class FairyDepartureController : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField] private Transform flyTarget;
    [SerializeField] private float flySpeed = 5f;
    [SerializeField] private float rotateSpeed = 360f;
    [SerializeField] private float ascendHeight = 3f;
    [SerializeField] private float ascendSpeed = 4f;
    [SerializeField] private float minFlightTime = 5.5f;

    [Header("Visuals")]
    [SerializeField] private GameObject orbVisual;
    [SerializeField] private ParticleSystem orbParticles;

    private bool departing;

    public void BeginDeparture()
    {
        if (departing) return;
        departing = true;

        // Сохраняем состояние, что фея улетела
        if (SaveManager.Instance != null && SaveManager.Instance.Data != null)
        {
            SaveManager.Instance.Data.fairyHasLeft = true;
            SaveManager.Instance.SaveGame();
        }

        DisableInteraction();
        EnsureOrb();

        if (orbVisual != null) orbVisual.SetActive(true);
        if (orbParticles != null) orbParticles.Play(true);

        HideFairyVisuals();
        StartCoroutine(FlyRoutine());
    }

    public void SetTarget(Transform target)
    {
        flyTarget = target;
    }

    private void DisableInteraction()
    {
        var trigger = GetComponent<InkDialogueTrigger>();
        if (trigger != null) trigger.enabled = false;

        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    private void HideFairyVisuals()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (orbVisual != null && child.gameObject == orbVisual) continue;
            child.gameObject.SetActive(false);
        }

        var renderers = GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
        {
            if (orbVisual != null && r.transform.IsChildOf(orbVisual.transform)) continue;
            r.enabled = false;
        }

        var anim = GetComponentInChildren<Animator>(true);
        if (anim != null) anim.enabled = false;
    }

    private void EnsureOrb()
    {
        if (orbVisual == null)
        {
            orbVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbVisual.name = "FairyOrb";
            orbVisual.transform.SetParent(transform, false);
            orbVisual.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            orbVisual.transform.localScale = Vector3.one * 0.35f;

            var col = orbVisual.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var r = orbVisual.GetComponent<Renderer>();
            if (r != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");

                if (shader != null)
                {
                    var mat = new Material(shader);
                    var glow = new Color(0.15f, 0.9f, 0.15f, 1f);
                    mat.color = glow;
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", glow * 1.2f);
                    }
                    r.material = mat;
                }
            }

            orbVisual.SetActive(false);
        }

        if (orbParticles == null)
        {
            orbParticles = orbVisual.GetComponent<ParticleSystem>();
            if (orbParticles == null)
                orbParticles = orbVisual.AddComponent<ParticleSystem>();

            var main = orbParticles.main;
            main.loop = true;
            main.startLifetime = 0.8f;
            main.startSpeed = 0.55f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.15f, 1f, 0.4f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = orbParticles.emission;
            emission.rateOverTime = 32f;

            var shape = orbParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var renderer = orbParticles.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                EnsureParticleMaterial(renderer);
            }
        }
        else
        {
            var renderer = orbParticles.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
                EnsureParticleMaterial(renderer);
        }
    }

    private void EnsureParticleMaterial(ParticleSystemRenderer renderer)
    {
        if (renderer == null) return;

        // Фиолетовые частицы обычно означают, что материал/шейдер не найден для текущего рендера
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Surface");
        if (shader == null) return;

        var mat = new Material(shader);
        var glow = new Color(0.15f, 1f, 0.4f, 0.9f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glow);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", glow);
        renderer.material = mat;
    }

    private IEnumerator MoveTowardsRoutine(Vector3 targetPos, float speed, float stopDistance)
    {
        while (Vector3.Distance(transform.position, targetPos) > stopDistance)
        {
            var dir = (targetPos - transform.position);
            if (dir.sqrMagnitude > 0.0001f)
            {
                var desired = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, rotateSpeed * Time.unscaledDeltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    private IEnumerator FlyRoutine()
    {
        // 1) Взлетаем вверх
        var ascendTarget = transform.position + Vector3.up * Mathf.Max(0.5f, ascendHeight);
        yield return MoveTowardsRoutine(ascendTarget, ascendSpeed, 0.1f);

        // 2) Летим к точке назначения
        Vector3 targetPos = ascendTarget + Vector3.up * 5f + transform.forward * 4f;
        if (flyTarget != null)
        {
            targetPos = flyTarget.position + Vector3.up * 0.5f;
        }
        else
        {
            // fallback: ещё и вперёд по взгляду
            targetPos = transform.position + transform.forward * 6f + Vector3.up * 3f;
        }

        float flightTimer = 0f;
        while (Vector3.Distance(transform.position, targetPos) > 0.15f || flightTimer < minFlightTime)
        {
            var dir = (targetPos - transform.position);
            if (dir.sqrMagnitude > 0.0001f)
            {
                var desired = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, rotateSpeed * Time.unscaledDeltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, flySpeed * Time.unscaledDeltaTime);
            flightTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (orbParticles != null) orbParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        yield return new WaitForSecondsRealtime(0.35f);
        Destroy(gameObject);
    }
}
