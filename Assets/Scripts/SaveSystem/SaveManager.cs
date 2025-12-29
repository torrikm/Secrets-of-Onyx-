using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    private const string SaveFileName = "savegame.json";
    private string saveFilePath;

    public GameData Data { get; private set; }

    public bool IsBookUnlocked()
    {
        return Data != null && Data.isBookUnlocked;
    }

    public void SetBookUnlocked(bool value, bool saveImmediately = true)
    {
        if (Data == null) Data = new GameData();
        Data.isBookUnlocked = value;
        if (saveImmediately) SaveGame();
    }

    public event Action OnGameLoaded;
    public event Action OnGameSaveStarted;
    public event Action OnGameSaved;

    [SerializeField, Min(0)]
    private int autosaveMinutes = 5;

    private Coroutine autosaveRoutine;
    private bool pendingRestore;
    private Coroutine restoreRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        saveFilePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        SceneManager.sceneLoaded += OnSceneLoadedRestore;
        LoadGame();

        RestartAutosaveRoutine();
    }

    public bool HasSaveFile()
    {
        return File.Exists(saveFilePath);
    }

    private void RestartAutosaveRoutine()
    {
        if (!Application.isPlaying) return;

        if (autosaveRoutine != null)
        {
            StopCoroutine(autosaveRoutine);
            autosaveRoutine = null;
        }

        if (autosaveMinutes <= 0) return;
        autosaveRoutine = StartCoroutine(AutosaveRoutine());
    }

    private System.Collections.IEnumerator AutosaveRoutine()
    {
        var wait = new WaitForSecondsRealtime(Mathf.Max(1, autosaveMinutes) * 60f);
        while (true)
        {
            yield return wait;
            SaveGame();
        }
    }

    public void NewGame()
    {
        Data = new GameData();
        UpdateLastSceneNameIfNeeded();
        SaveGame();
        OnGameLoaded?.Invoke();
        Debug.Log("[SaveManager] New game started.");
    }

    public void SaveGame()
    {
        if (Data == null) Data = new GameData();

        UpdateLastSceneNameIfNeeded();
        UpdatePlayerTransform();

        try
        {
            OnGameSaveStarted?.Invoke();
            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(saveFilePath, json);
            OnGameSaved?.Invoke();
            Debug.Log("[SaveManager] Game saved.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Failed to save game: {e.Message}");
        }
    }

    public void LoadGame()
    {
        if (File.Exists(saveFilePath))
        {
            try
            {
                string json = File.ReadAllText(saveFilePath);
                Data = JsonUtility.FromJson<GameData>(json);
                Debug.Log("[SaveManager] Game loaded.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to load game: {e.Message}. Creating new data.");
                Data = new GameData();
            }
        }
        else
        {
            Data = new GameData();
        }
        
        OnGameLoaded?.Invoke();
        pendingRestore = true;
        StartRestorePlayerTransform();
    }

    public void DeleteSave()
    {
        if (File.Exists(saveFilePath))
        {
            File.Delete(saveFilePath);
            Debug.Log("[SaveManager] Save file deleted.");
        }
        NewGame();
    }

    public void DeleteSaveFileOnly()
    {
        if (File.Exists(saveFilePath))
        {
            File.Delete(saveFilePath);
            Debug.Log("[SaveManager] Save file deleted (no NewGame).");
        }
    }

    private void UpdateLastSceneNameIfNeeded()
    {
        if (Data == null) return;

        var sceneName = SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) return;
        if (sceneName == "MainMenuScene") return;
        if (sceneName == "LoadingScene") return;

        Data.lastSceneName = sceneName;
    }

    private void UpdatePlayerTransform()
    {
        if (Data == null) return;

        if (!TryGetPlayerTransform(out var t)) return;
        Data.playerPosX = t.position.x;
        Data.playerPosY = t.position.y;
        Data.playerPosZ = t.position.z;
        Data.playerRotY = t.eulerAngles.y;
        Data.hasSavedPlayerTransform = true;
    }

    private void RestorePlayerTransform()
    {
        if (Data == null) return;
        if (!Data.hasSavedPlayerTransform) return;

        var sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenuScene") return;
        if (sceneName == "LoadingScene") return;

        if (!TryGetPlayerTransform(out var t))
        {
            pendingRestore = true;
            return;
        }

        var cc = t.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        t.position = new Vector3(Data.playerPosX, Data.playerPosY, Data.playerPosZ);
        t.rotation = Quaternion.Euler(0f, Data.playerRotY, 0f);

        var pm = t.GetComponent<PlayerMovement>();
        if (pm != null) pm.ResetVelocity();

        if (cc != null) cc.enabled = true;
        pendingRestore = false;
    }
    
    private void OnSceneLoadedRestore(Scene scene, LoadSceneMode mode)
    {
        // Если загружен второй уровень и игрок во второй форме, переключаем на первую
        if (scene.name == "Level2" && Data != null && Data.currentForm == PlayerFormState.FormSecond)
        {
            Data.currentForm = PlayerFormState.FormHuman;
            SaveGame();
            
            // Применяем форму через PlayerFormState
            PlayerFormState.SetForm(PlayerFormState.FormHuman);
            
            Debug.Log("[SaveManager] Автоматически переключили на первую форму при загрузке Level2");
        }
        
        if (pendingRestore)
        {
            StartRestorePlayerTransform();
        }
    }

    private void StartRestorePlayerTransform()
    {
        if (!Application.isPlaying) return;

        if (restoreRoutine != null)
        {
            StopCoroutine(restoreRoutine);
            restoreRoutine = null;
        }

        restoreRoutine = StartCoroutine(RestorePlayerTransformRoutine());
    }

    private System.Collections.IEnumerator RestorePlayerTransformRoutine()
    {
        // Ждём появления игрока (например, если он создаётся после загрузки сцены)
        float timer = 0f;
        const float timeout = 2f;

        while (timer < timeout)
        {
            RestorePlayerTransform();
            if (!pendingRestore) yield break;

            timer += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private bool TryGetPlayerTransform(out Transform t)
    {
        t = null;

        var byTag = GameObject.FindGameObjectWithTag("Player");
        if (byTag != null)
        {
            t = byTag.transform;
            return true;
        }

        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            t = pc.transform;
            return true;
        }

        return false;
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }
    
    // Опционально: сохранять при потере фокуса (на мобилках полезно)
    private void OnApplicationFocus(bool focus)
    {
        if (!focus)
        {
            SaveGame();
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedRestore;
    }
}
