using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[InitializeOnLoad]
public class AutoFixQuestDatabaseAndRouter
{
    static AutoFixQuestDatabaseAndRouter()
    {
        EditorApplication.delayCall += RunAutoFix;
    }

    private static void RunAutoFix()
    {
        // 1. Находим все QuestDataSO ассеты
        string[] questGuids = AssetDatabase.FindAssets("t:QuestDataSO");
        var allQuests = new List<QuestDataSO>();
        foreach (var guid in questGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var quest = AssetDatabase.LoadAssetAtPath<QuestDataSO>(path);
            if (quest != null) allQuests.Add(quest);
        }

        Debug.Log($"[AutoFix] Найдено {allQuests.Count} квестов в проекте.");

        if (allQuests.Count == 0) return;

        // 2. Ищем QuestManager на сцене
        var qm = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        if (qm != null)
        {
            SerializedObject so = new SerializedObject(qm);
            SerializedProperty dbProp = so.FindProperty("allQuestsDatabase");
            
            // Сверяем, нужно ли обновление
            bool needUpdate = dbProp.arraySize != allQuests.Count;
            if (!needUpdate)
            {
                for (int i = 0; i < allQuests.Count; i++)
                {
                    var elem = dbProp.GetArrayElementAtIndex(i).objectReferenceValue as QuestDataSO;
                    if (elem == null) { needUpdate = true; break; }
                }
            }

            if (needUpdate)
            {
                dbProp.ClearArray();
                for (int i = 0; i < allQuests.Count; i++)
                {
                    dbProp.InsertArrayElementAtIndex(i);
                    dbProp.GetArrayElementAtIndex(i).objectReferenceValue = allQuests[i];
                }
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(qm);
                Debug.Log($"[AutoFix] QuestManager (Scene) обновлен: добавлено {allQuests.Count} квестов.");
            }
        }

        // 3. Ищем InkTagRouter и чиним ссылки
        var router = Object.FindAnyObjectByType<InkTagRouter>(FindObjectsInactive.Include);
        if (router != null)
        {
            SerializedObject so = new SerializedObject(router);
            bool routerChanged = false;

            routerChanged |= TryAssignQuest(so, "findCaveQuest", "find_cave", allQuests);
            routerChanged |= TryAssignQuest(so, "collectPotionQuest", "collect_potion", allQuests);
            routerChanged |= TryAssignQuest(so, "collectKeyQuest", "collect_key", allQuests);
            routerChanged |= TryAssignQuest(so, "destroyBookQuest", "destroy_book", allQuests);

            if (routerChanged)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(router);
                Debug.Log("[AutoFix] InkTagRouter ссылки восстановлены.");
            }
        }
    }

    private static bool TryAssignQuest(SerializedObject so, string propName, string questId, List<QuestDataSO> quests)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null && prop.objectReferenceValue == null)
        {
            var target = quests.FirstOrDefault(q => q.id == questId);
            if (target != null)
            {
                prop.objectReferenceValue = target;
                return true;
            }
        }
        return false;
    }
}
