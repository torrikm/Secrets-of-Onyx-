using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public class QuestDatabaseAutoFiller : EditorWindow
{
    [MenuItem("Tools/Update Quest Database")]
    public static void UpdateDatabase()
    {
        // 1) Приоритет: выделенный объект
        QuestManager manager = null;
        if (Selection.activeGameObject != null)
        {
            manager = Selection.activeGameObject.GetComponentInChildren<QuestManager>(true);
        }

        // 2) Иначе ищем в открытых сценах
        if (manager == null)
        {
            manager = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        }

        // 3) Иначе пытаемся найти префаб с QuestManager и обновить его как ассет
        if (manager == null)
        {
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab");
            foreach (var guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                var prefabManager = prefab.GetComponentInChildren<QuestManager>(true);
                if (prefabManager == null) continue;

                UpdatePrefabAtPath(path);
                return;
            }

            Debug.LogError("QuestManager не найден ни на сцене, ни в префабах! Выдели объект с QuestManager или добавь его в сцену.");
            return;
        }

        // Находим все QuestDataSO
        string[] questGuids = AssetDatabase.FindAssets("t:QuestDataSO");
        var quests = new List<QuestDataSO>();
        
        foreach (var guid in questGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var quest = AssetDatabase.LoadAssetAtPath<QuestDataSO>(path);
            if (quest != null)
            {
                quests.Add(quest);
            }
        }

        Undo.RecordObject(manager, "Update Quest Database");

        // Через SerializedObject, чтобы корректно работать с приватным [SerializeField]
        SerializedObject so = new SerializedObject(manager);
        SerializedProperty databaseProp = so.FindProperty("allQuestsDatabase");

        databaseProp.ClearArray();

        // Детерминированный порядок
        var ordered = quests.Where(q => q != null).OrderBy(q => q.name).ToList();

        for (int i = 0; i < ordered.Count; i++)
        {
            databaseProp.InsertArrayElementAtIndex(i);
            databaseProp.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
        }

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(manager);
        if (manager.gameObject.scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        }
        AssetDatabase.SaveAssets();

        Debug.Log($"[QuestDatabase] Успешно обновлено! Добавлено квестов: {ordered.Count} в объект {manager.name}");
    }

    private static void UpdatePrefabAtPath(string prefabPath)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var manager = root.GetComponentInChildren<QuestManager>(true);
            if (manager == null)
            {
                Debug.LogError($"[QuestDatabase] В префабе нет QuestManager: {prefabPath}");
                return;
            }

            string[] questGuids = AssetDatabase.FindAssets("t:QuestDataSO");
            var quests = new List<QuestDataSO>();
            foreach (var guid in questGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var quest = AssetDatabase.LoadAssetAtPath<QuestDataSO>(path);
                if (quest != null) quests.Add(quest);
            }

            var ordered = quests.Where(q => q != null).OrderBy(q => q.name).ToList();

            SerializedObject so = new SerializedObject(manager);
            SerializedProperty databaseProp = so.FindProperty("allQuestsDatabase");
            databaseProp.ClearArray();
            for (int i = 0; i < ordered.Count; i++)
            {
                databaseProp.InsertArrayElementAtIndex(i);
                databaseProp.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            }

            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[QuestDatabase] Успешно обновлено! Добавлено квестов: {ordered.Count} в префаб {prefabPath}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
