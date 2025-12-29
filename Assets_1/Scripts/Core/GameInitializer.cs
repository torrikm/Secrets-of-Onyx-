using UnityEngine;

public static class GameInitializer
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void InitializeManagers()
    {
        // Проверяем, есть ли уже SaveManager (на случай перезагрузки домена)
        if (SaveManager.Instance == null)
        {
            var go = new GameObject("SaveManager");
            go.AddComponent<SaveManager>();
            // DontDestroyOnLoad вызывается внутри Awake
        }

        if (SoundManager.Instance == null)
        {
            var prefab = Resources.Load<GameObject>("SoundManager");
            if (prefab != null)
            {
                Object.Instantiate(prefab); 
            }
            else
            {
                var go = new GameObject("SoundManager");
                go.AddComponent<SoundManager>();
            }
        }

        // QuestManager мы пока не трогаем, так как он может требовать настройки в инспекторе (база квестов).
        // Но если он настроен как префаб, его можно было бы тоже тут создавать.
        // Пока оставим его на совести сцен или префабов.
    }
}
