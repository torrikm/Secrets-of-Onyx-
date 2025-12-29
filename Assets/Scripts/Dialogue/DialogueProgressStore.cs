using UnityEngine;

public static class DialogueProgressStore
{
    public static string GetStartKnot(string dialogueId)
    {
        var id = NormalizeId(dialogueId);
        if (string.IsNullOrEmpty(id)) return string.Empty;
        
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return string.Empty;

        return SaveManager.Instance.Data.GetDialogueNode(id);
    }

    public static void SetStartKnot(string dialogueId, string knot)
    {
        var id = NormalizeId(dialogueId);
        if (string.IsNullOrEmpty(id)) return;
        
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return;

        var k = string.IsNullOrWhiteSpace(knot) ? "start" : knot.Trim();
        SaveManager.Instance.Data.SetDialogueNode(id, k);
        SaveManager.Instance.SaveGame();
    }

    public static void Clear(string dialogueId)
    {
        var id = NormalizeId(dialogueId);
        if (string.IsNullOrEmpty(id)) return;

        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return;

        SaveManager.Instance.Data.ClearDialogue(id);
        SaveManager.Instance.SaveGame();
    }

    public static void ClearAll()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return;

        SaveManager.Instance.Data.dialogueRecords.Clear();
        SaveManager.Instance.SaveGame();
        Debug.Log("[DialogueProgressStore] Весь прогресс диалогов сброшен (через SaveManager)");
    }

    private static string NormalizeId(string dialogueId)
    {
        return string.IsNullOrWhiteSpace(dialogueId) ? string.Empty : dialogueId.Trim().ToLowerInvariant();
    }
}
