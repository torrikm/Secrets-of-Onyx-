using UnityEngine;

public class QuestGate : MonoBehaviour
{
    [SerializeField] private GameObject gateVisuals;
    [SerializeField] private Collider gateCollider;

    public void OpenGate()
    {
        if (gateVisuals != null) gateVisuals.SetActive(false);
        if (gateCollider != null) gateCollider.enabled = false;
        
        Debug.Log("[QuestGate] Ворота открыты!");
    }

    public void CloseGate()
    {
        if (gateVisuals != null) gateVisuals.SetActive(true);
        if (gateCollider != null) gateCollider.enabled = true;
    }
}
