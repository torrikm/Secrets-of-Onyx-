using System.Collections.Generic;
using UnityEngine;

/// Зона, в которой запрещено перевоплощаться.
/// Достаточно повесить на объект возле пещеры/стражей. По запросу проверяется расстояние до игрока.
public class ShapeshiftRestrictionZone : MonoBehaviour
{
    private static readonly List<ShapeshiftRestrictionZone> zones = new List<ShapeshiftRestrictionZone>();

    [Tooltip("Радиус, в котором запрещено перевоплощение от центра этого объекта.")]
    [SerializeField] private float blockRadius = 5f;

    [Tooltip("Текст предупреждения при попытке перевоплощения в пределах зоны.")]
    [SerializeField] private string warningText = "Я не могу перевоплотиться, нельзя чтобы меня заметили";

    private void OnEnable()
    {
        if (!zones.Contains(this))
            zones.Add(this);
    }

    private void OnDisable()
    {
        zones.Remove(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, blockRadius);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.1f);
        Gizmos.DrawSphere(transform.position, blockRadius);
    }

    public static bool IsPlayerRestricted(out string warning)
    {
        warning = null;
        if (zones.Count == 0) return false;

        var player = FindAnyObjectByType<PlayerController>();
        if (player == null) return false;

        Vector3 playerPos = player.transform.position;

        for (int i = 0; i < zones.Count; i++)
        {
            var z = zones[i];
            if (z == null) continue;
            float dist = Vector3.Distance(playerPos, z.transform.position);
            if (dist <= z.blockRadius)
            {
                warning = string.IsNullOrWhiteSpace(z.warningText)
                    ? null
                    : z.warningText;
                return true;
            }
        }

        return false;
    }
}
