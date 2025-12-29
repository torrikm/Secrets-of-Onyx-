using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public class FixTerrainData : EditorWindow
{
    [MenuItem("Tools/Fix Level 2 Terrain Data")]
    public static void FixData()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("В сцене не найден активный Terrain!");
            return;
        }

        TerrainData currentData = terrain.terrainData;
        if (currentData == null)
        {
            Debug.LogError("У террейна нет TerrainData!");
            return;
        }

        string currentPath = AssetDatabase.GetAssetPath(currentData);
        if (string.IsNullOrEmpty(currentPath))
        {
            Debug.LogError("TerrainData не сохранена как ассет!");
            return;
        }

        // Формируем путь для новой копии
        string newPath = currentPath.Replace(".asset", "_Level2.asset");
        
        // Если уже существует, пытаемся найти уникальное имя
        if (AssetDatabase.LoadAssetAtPath<TerrainData>(newPath) != null)
        {
            newPath = AssetDatabase.GenerateUniqueAssetPath(newPath);
        }

        // Копируем ассет
        if (AssetDatabase.CopyAsset(currentPath, newPath))
        {
            AssetDatabase.Refresh();
            
            // Загружаем новую копию
            TerrainData newData = AssetDatabase.LoadAssetAtPath<TerrainData>(newPath);
            
            // Назначаем террейну
            terrain.terrainData = newData;
            
            // Назначаем коллайдеру
            TerrainCollider collider = terrain.GetComponent<TerrainCollider>();
            if (collider != null)
            {
                collider.terrainData = newData;
            }

            Debug.Log($"Успешно! Создана копия TerrainData: {newPath}\nТеперь изменения в этой сцене не затронут Level1.");
            
            // Помечаем сцену как "грязную", чтобы сохранить изменения ссылки
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        else
        {
            Debug.LogError("Не удалось скопировать ассет TerrainData.");
        }
    }
}
