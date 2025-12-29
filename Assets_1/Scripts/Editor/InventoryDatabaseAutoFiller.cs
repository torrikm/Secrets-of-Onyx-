using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class InventoryDatabaseAutoFiller : EditorWindow
{
    [MenuItem("Tools/Update Inventory Database")]
    public static void UpdateDatabase()
    {
        var manager = GameObject.FindAnyObjectByType<InventoryManager>();
        if (manager == null)
        {
            // Попробуем найти префаб
            string[] guids = AssetDatabase.FindAssets("t:Prefab InventoryManager");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                manager = AssetDatabase.LoadAssetAtPath<InventoryManager>(path);
            }
        }

        if (manager == null)
        {
            Debug.LogError("InventoryManager не найден ни на сцене, ни в префабах!");
            return;
        }

        // Находим все ItemData
        string[] itemGuids = AssetDatabase.FindAssets("t:ItemData");
        var items = new List<ItemData>();
        
        foreach (var guid in itemGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item != null)
            {
                // Убедимся, что у предмета есть ID (хотя OnValidate должен был сработать)
                if (string.IsNullOrEmpty(item.id))
                {
                    EditorUtility.SetDirty(item); // Чтобы OnValidate вызвался при сохранении или инспекторе, 
                    // но лучше принудительно, если бы был публичный метод. 
                    // Пока просто добавляем, OnValidate в скрипте ItemData сработает при загрузке ассета в редакторе.
                }
                items.Add(item);
            }
        }

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty databaseProp = so.FindProperty("allItemsDatabase");

        databaseProp.ClearArray();
        for (int i = 0; i < items.Count; i++)
        {
            databaseProp.InsertArrayElementAtIndex(i);
            databaseProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        so.ApplyModifiedProperties();
        Debug.Log($"[InventoryDatabase] Успешно обновлено! Добавлено предметов: {items.Count} в объект {manager.name}");
    }
}
