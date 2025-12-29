using System;
using System.Collections.Generic;
using UnityEngine;

public class InteractionDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float interactionDistance = 2f;
    [SerializeField] private LayerMask interactionLayer;
    [SerializeField] private Transform rayPoint;

    private IInteractable currentFocus;
    private readonly List<IInteractable> proximityCandidates = new List<IInteractable>();

    public static event Action<string> OnFocusChanged;
    private static bool hintsSuspended;
    private static string lastHintText; // Сохраняем последний hint

    public IInteractable CurrentFocus => currentFocus;

    public void RegisterProximity(IInteractable interactable)
    {
        if (interactable == null) return;
        if (!proximityCandidates.Contains(interactable))
        {
            proximityCandidates.Add(interactable);
        }
    }

    public void UnregisterProximity(IInteractable interactable)
    {
        if (interactable == null) return;
        proximityCandidates.Remove(interactable);

        if (currentFocus == interactable)
        {
            if (proximityCandidates.Count > 0)
            {
                SetFocus(proximityCandidates[proximityCandidates.Count - 1]);
            }
            else
            {
                ClearFocus();
            }
        }
    }

    private void Awake()
    {
        if (rayPoint != null) return;

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t != null && t.name.Trim() == "InteractionRayPoint")
            {
                rayPoint = t;
                break;
            }
        }
    }

    private void Update()
    {
        UpdateFocus();
    }

    public static void ShowHint(string hint)
    {
        if (hintsSuspended && !string.IsNullOrEmpty(hint)) return;
        
        // Если это системное сообщение (субтитры), сохраняем предыдущий hint
        if (!string.IsNullOrEmpty(hint) && !hint.StartsWith("[E] "))
        {
            lastHintText = GetCurrentHint();
        }
        else if (!string.IsNullOrEmpty(hint))
        {
            // Это обычный hint для интеракции
            lastHintText = hint;
        }
        
        OnFocusChanged?.Invoke(hint);
    }

    public static void ClearHint()
    {
        OnFocusChanged?.Invoke(null);
    }

    public static void RestoreLastHint()
    {
        OnFocusChanged?.Invoke(lastHintText);
    }

    private static string GetCurrentHint()
    {
        // Получаем текущий hint от UIController
        var ui = FindObjectOfType<UIController>();
        if (ui != null)
        {
            var hintText = ui.GetType().GetField("lastHint", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (hintText != null)
            {
                return hintText.GetValue(ui) as string;
            }
        }
        return null;
    }

    public static void SetHintsSuspended(bool value, bool clear = true)
    {
        hintsSuspended = value;
        if (clear)
        {
            OnFocusChanged?.Invoke(null);
        }
    }

    public void TryInteract()
    {
        if (currentFocus != null)
        {
            currentFocus.Interact();
            proximityCandidates.Remove(currentFocus);
            ClearFocus();
        }
    }

    private void UpdateFocus()
    {
        if (proximityCandidates.Count > 0)
        {
            var prox = proximityCandidates[proximityCandidates.Count - 1];
            if (prox != currentFocus)
            {
                SetFocus(prox);
            }
            return;
        }

        Vector3 origin = rayPoint != null ? rayPoint.position : transform.position + Vector3.up * 1.6f;
        Vector3 direction = transform.forward;

        Debug.DrawRay(origin, direction * interactionDistance, Color.magenta);

        if (Physics.Raycast(origin, direction, out RaycastHit hit, interactionDistance, interactionLayer))
        {
            var interactable = hit.collider.GetComponent<IInteractable>();
            if (interactable != currentFocus)
            {
                SetFocus(interactable);
            }
        }
        else if (currentFocus != null)
        {
            ClearFocus();
        }
    }

    private void SetFocus(IInteractable interactable)
    {
        currentFocus = interactable;
        string rawText = currentFocus?.GetInteractText();
        string hint = !string.IsNullOrEmpty(rawText) ? "[E] " + rawText : null;
        ShowHint(hint);
    }

    private void ClearFocus()
    {
        currentFocus = null;
        OnFocusChanged?.Invoke(null);
    }
}
