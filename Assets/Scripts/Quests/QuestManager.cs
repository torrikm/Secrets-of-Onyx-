using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    public event Action OnQuestListChanged;
    public event Action<QuestDataSO> OnQuestCompleted;

    [Header("Database")]
    [Tooltip("Add all possible quests here so they can be loaded by ID")]
    [SerializeField] private List<QuestDataSO> allQuestsDatabase = new List<QuestDataSO>();

    [Header("Runtime State")]
    [SerializeField] private List<QuestDataSO> activeQuests = new List<QuestDataSO>();
    [SerializeField] private List<QuestDataSO> completedQuests = new List<QuestDataSO>();

    public IReadOnlyList<QuestDataSO> ActiveQuests => activeQuests;
    public IReadOnlyList<QuestDataSO> CompletedQuests => completedQuests;

    public QuestDataSO GetQuestById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return allQuestsDatabase.Find(q => q != null && q.id == id);
    }

    public QuestDataSO GetQuestByKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;

        string nk = NormalizeKey(key);
        for (int i = 0; i < allQuestsDatabase.Count; i++)
        {
            var q = allQuestsDatabase[i];
            if (q == null) continue;

            if (!string.IsNullOrWhiteSpace(q.id) && NormalizeKey(q.id) == nk) return q;
            if (!string.IsNullOrWhiteSpace(q.name) && NormalizeKey(q.name) == nk) return q;
            if (!string.IsNullOrWhiteSpace(q.title) && NormalizeKey(q.title) == nk) return q;
        }

        return null;
    }

    private static string NormalizeKey(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        s = s.Trim().ToLowerInvariant();
        s = s.Replace(" ", "").Replace("_", "").Replace("-", "");
        return s;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

#if UNITY_EDITOR
        // Emergency fix: Refresh database if it seems incomplete
        if (allQuestsDatabase == null || allQuestsDatabase.Count < 3) // We expect at least 3-4 quests
        {
            Debug.LogWarning("[QuestManager] Database incomplete! Auto-filling from project...");
            var guids = UnityEditor.AssetDatabase.FindAssets("t:QuestDataSO");
            allQuestsDatabase = new List<QuestDataSO>();
            foreach (var g in guids)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                var q = UnityEditor.AssetDatabase.LoadAssetAtPath<QuestDataSO>(path);
                if (q != null) 
                {
                    allQuestsDatabase.Add(q);
                    Debug.Log($"[QuestManager] Auto-added: {q.name} ({q.id})");
                }
            }
        }
#endif
    }

    private void Start()
    {

        if (SaveManager.Instance != null)
        {
            LoadFromSave();
            SaveManager.Instance.OnGameLoaded += LoadFromSave;
        }
    }

    private void OnDestroy()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameLoaded -= LoadFromSave;
        }
    }

    private void LoadFromSave()
    {
        activeQuests.Clear();
        completedQuests.Clear();

        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return;

        var data = SaveManager.Instance.Data;

        // Restore active quests
        foreach (var id in data.activeQuestIds)
        {
            var quest = allQuestsDatabase.Find(q => q.id == id);
            if (quest != null) activeQuests.Add(quest);
        }

        // Restore completed quests
        foreach (var id in data.completedQuestIds)
        {
            var quest = allQuestsDatabase.Find(q => q.id == id);
            if (quest != null) completedQuests.Add(quest);
        }

        OnQuestListChanged?.Invoke();
    }

    public void AcceptQuest(QuestDataSO quest)
    {
        if (quest == null) return;
        if (HasQuest(quest)) return;

        activeQuests.Add(quest);
        
        // Save to data
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.Data.activeQuestIds.Add(quest.id);
        }

        Debug.Log($"Квест принят: {quest.title}");
        OnQuestListChanged?.Invoke();
    }

    public void CompleteQuest(QuestDataSO quest)
    {
        if (quest == null || !activeQuests.Contains(quest)) return;

        activeQuests.Remove(quest);
        completedQuests.Add(quest);

        // Update save data
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.Data.activeQuestIds.Remove(quest.id);
            if (!SaveManager.Instance.Data.completedQuestIds.Contains(quest.id))
            {
                SaveManager.Instance.Data.completedQuestIds.Add(quest.id);
            }
            SaveManager.Instance.SaveGame();
        }

        Debug.Log($"Квест завершен: {quest.title}");
        OnQuestListChanged?.Invoke();
        OnQuestCompleted?.Invoke(quest);
    }

    public bool HasQuest(QuestDataSO quest)
    {
        if (quest == null) return false;
        return activeQuests.Contains(quest) || completedQuests.Contains(quest);
    }

    public bool IsQuestActive(QuestDataSO quest)
    {
        return quest != null && activeQuests.Contains(quest);
    }

    public bool IsQuestCompleted(QuestDataSO quest)
    {
        return quest != null && completedQuests.Contains(quest);
    }

    public void ResetProgress()
    {
        activeQuests.Clear();
        completedQuests.Clear();
        
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.Data.activeQuestIds.Clear();
            SaveManager.Instance.Data.completedQuestIds.Clear();
            SaveManager.Instance.SaveGame();
        }

        OnQuestListChanged?.Invoke();
        Debug.Log("[QuestManager] Прогресс квестов сброшен");
    }
}
