using UnityEngine;

public class Level1AutoSetup : MonoBehaviour
{
    [Header("Quest Setup")]
    [SerializeField] private ItemData potionItem;
    [SerializeField] private QuestDataSO potionQuestData;
    [SerializeField] private GameObject potionPrefab;
    
    [Header("Settings")]
    [SerializeField] private Transform spawnCenter; // Например, фея
    [SerializeField] private float spawnRadius = 5f;
    [SerializeField] private int potionCount = 5;

    [Header("Fairy")]
    [SerializeField] private GameObject fairyPrefab;

    private void Start()
    {
        SetupFairy();
        SetupPotionQuest();
        SetupPlayerVisuals();
        SpawnPotions();
    }

    private void SetupFairy()
    {
        // Проверяем, улетела ли фея
        if (SaveManager.Instance != null && SaveManager.Instance.Data != null && SaveManager.Instance.Data.fairyHasLeft)
        {
            // Если фея улетела, ищем и уничтожаем её на сцене
            var fairy = GameObject.FindWithTag("Fairy");
            if (fairy != null)
            {
                Destroy(fairy);
                Debug.Log("[AutoSetup] Фея улетела ранее - объект уничтожен");
            }
        }
        else if (fairyPrefab != null)
        {
            // Если фея не улетела и префаб назначен, проверяем есть ли она на сцене
            var existingFairy = GameObject.FindWithTag("Fairy");
            if (existingFairy == null)
            {
                var fairy = Instantiate(fairyPrefab);
                fairy.tag = "Fairy";
                Debug.Log("[AutoSetup] Фея создана");
            }
        }
    }

    private void SetupPotionQuest()
    {
        var quest = FindAnyObjectByType<PotionCollectionQuest>();
        if (quest == null)
        {
            var go = new GameObject("PotionQuest_AutoManager");
            quest = go.AddComponent<PotionCollectionQuest>();
            Debug.Log("[AutoSetup] Создан PotionCollectionQuest");
        }
    }

    private void SetupPlayerVisuals()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            if (player.GetComponent<PlayerFormVisuals>() == null)
            {
                player.AddComponent<PlayerFormVisuals>();
                Debug.Log("[AutoSetup] Добавлен PlayerFormVisuals на игрока");
            }
        }
    }

    private void SpawnPotions()
    {
        if (potionPrefab == null)
        {
            Debug.LogWarning("[AutoSetup] Potion Prefab не назначен! Зелья не заспавнены.");
            return;
        }

        Vector3 center = spawnCenter != null ? spawnCenter.position : transform.position;

        for (int i = 0; i < potionCount; i++)
        {
            Vector3 randomPos = center + Random.insideUnitSphere * spawnRadius;
            randomPos.y = center.y; // Держим на той же высоте (примерно)
            
            // Пытаемся поставить на землю
            if (Physics.Raycast(randomPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f))
            {
                randomPos = hit.point;
            }

            var potion = Instantiate(potionPrefab, randomPos, Quaternion.identity);
            
            // Настраиваем ItemPickup, если нужно
            var pickup = potion.GetComponent<ItemPickup>();
            if (pickup != null && potionItem != null)
            {
                // Если у ItemPickup есть публичный метод или поле для ItemData, можно назначить.
                // Иначе предполагаем, что префаб уже настроен.
            }
        }
        Debug.Log($"[AutoSetup] Заспавнено {potionCount} зелий вокруг {center}");
    }
}
