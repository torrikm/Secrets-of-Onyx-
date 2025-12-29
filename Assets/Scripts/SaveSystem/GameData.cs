using System;
using System.Collections.Generic;

[Serializable]
public class GameData
{
    // Квесты (храним ID)
    public List<string> activeQuestIds = new List<string>();
    public List<string> completedQuestIds = new List<string>();

    // Диалоги (список записей вместо Dictionary для JsonUtility)
    public List<DialogueRecord> dialogueRecords = new List<DialogueRecord>();

    // Состояние игрока
    public bool isSecondFormUnlocked;
    public int currentForm = 1;
    public float playerPosX;
    public float playerPosY;
    public float playerPosZ;
    public float playerRotY;
    public bool hasSavedPlayerTransform;

    // Инвентарь
    public List<InventoryItemRecord> inventory = new List<InventoryItemRecord>();

    // Пазл/книга
    public bool isBookUnlocked;
    
    // Фея
    public bool fairyHasLeft;
    
    // Субтитры
    public bool level2IntroSubtitleShown;
    
    // Подобранные предметы
    public System.Collections.Generic.List<string> collectedItemIds = new System.Collections.Generic.List<string>();

    public string lastSceneName = "Level1";

    // Конструктор
    public GameData()
    {
        activeQuestIds = new List<string>();
        completedQuestIds = new List<string>();
        dialogueRecords = new List<DialogueRecord>();
        inventory = new List<InventoryItemRecord>();
        currentForm = 1;
        isSecondFormUnlocked = false;
        lastSceneName = "Level1";
        playerPosX = playerPosY = playerPosZ = 0f;
        playerRotY = 0f;
        isBookUnlocked = false;
        fairyHasLeft = false;
        level2IntroSubtitleShown = false;
        collectedItemIds = new System.Collections.Generic.List<string>();
        hasSavedPlayerTransform = false;
    }

    // Хелперы для работы с диалогами
    public string GetDialogueNode(string id)
    {
        var record = dialogueRecords.Find(x => x.dialogueId == id);
        return record != null ? record.knotName : "";
    }

    public void SetDialogueNode(string id, string knot)
    {
        var record = dialogueRecords.Find(x => x.dialogueId == id);
        if (record != null)
        {
            record.knotName = knot;
        }
        else
        {
            dialogueRecords.Add(new DialogueRecord { dialogueId = id, knotName = knot });
        }
    }
    
    public void ClearDialogue(string id)
    {
         var record = dialogueRecords.Find(x => x.dialogueId == id);
         if (record != null) dialogueRecords.Remove(record);
    }
}

[Serializable]
public class DialogueRecord
{
    public string dialogueId;
    public string knotName;
}

[Serializable]
public class InventoryItemRecord
{
    public string itemId;
    public int quantity;
}
