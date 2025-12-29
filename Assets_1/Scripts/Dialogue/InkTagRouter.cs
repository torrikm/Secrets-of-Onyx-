using System;
using UnityEngine;
using UnityEngine.UIElements;

public class InkTagRouter : MonoBehaviour
{
    [Header("Quests")]
    [SerializeField] private QuestDataSO findCaveQuest;
    [SerializeField] private QuestDataSO collectPotionQuest;
    [SerializeField] private QuestDataSO collectKeyQuest;
    [SerializeField] private QuestDataSO destroyBookQuest;

    [Header("Quest Controllers")]
    [SerializeField] private PotionCollectionQuest potionCollectionQuest;
    [SerializeField] private KeyCollectionQuest keyCollectionQuest;

    private bool pendingFairyDeparture;

    private void OnEnable()
    {
        InkDialogueManager.OnInkTag += HandleTag;
        InkDialogueManager.OnDialogueEnd += HandleDialogueEnd;
    }

    private void OnDisable()
    {
        InkDialogueManager.OnInkTag -= HandleTag;
        InkDialogueManager.OnDialogueEnd -= HandleDialogueEnd;
    }

    private void HandleDialogueEnd(string _)
    {
        if (!pendingFairyDeparture) return;
        pendingFairyDeparture = false;

        var fairy = FindAnyObjectByType<FairyDepartureController>();
        if (fairy != null)
        {
            fairy.BeginDeparture();
        }
    }

    private void HandleTag(string tag)
    {
        Debug.Log($"[InkTagRouter] Received tag: {tag}");
        if (string.IsNullOrWhiteSpace(tag)) return;

        var parts = tag.Split(new[] { ':' }, 2, StringSplitOptions.RemoveEmptyEntries);
        var cmd = parts.Length > 0 ? parts[0].Trim().ToLowerInvariant() : string.Empty;
        var argRaw = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        switch (cmd)
        {
            case "quest_accept":
                AcceptQuestByKey(argRaw.ToLowerInvariant());
                break;
            case "quest_complete":
                CompleteQuestByKey(argRaw.ToLowerInvariant());
                break;
            case "potion_quest_complete":
                CompletePotionQuest();
                break;
            case "key_quest_complete":
                CompleteKeyQuest();
                break;
            case "form_unlock2":
                PlayerFormState.UnlockSecondForm();
                break;
            case "form_set":
                if (int.TryParse(argRaw, out var form))
                    PlayerFormState.SetForm(form);
                break;
            case "dialogue_set":
                HandleDialogueSet(argRaw);
                break;
            case "dialogue_clear":
                HandleDialogueClear(argRaw);
                break;
            case "fairy_depart":
                pendingFairyDeparture = true;
                break;
        }
    }

    private void HandleDialogueSet(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;

        var parts = raw.Split(new[] { ':' }, 2, StringSplitOptions.RemoveEmptyEntries);
        var dialogueId = parts.Length > 0 ? parts[0].Trim() : string.Empty;
        var knot = parts.Length > 1 ? parts[1].Trim() : string.Empty;

        if (string.IsNullOrWhiteSpace(dialogueId) || string.IsNullOrWhiteSpace(knot)) return;
        DialogueProgressStore.SetStartKnot(dialogueId, knot);
    }

    private void HandleDialogueClear(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        DialogueProgressStore.Clear(raw);
    }

    private void CompletePotionQuest()
    {
        if (potionCollectionQuest == null)
            potionCollectionQuest = FindAnyObjectByType<PotionCollectionQuest>();

        if (potionCollectionQuest == null)
        {
            Debug.LogWarning("[InkTagRouter] PotionCollectionQuest не найден в сцене (тег potion_quest_complete проигнорирован)");
            return;
        }

        bool ok = potionCollectionQuest.TryCompleteQuest();
        Debug.Log($"[InkTagRouter] potion_quest_complete -> {ok}");
        if (!ok)
        {
            InteractionDetector.ShowHint("Сначала собери все зелья.");
            // Вместо отложенного сохранения узла сразу прыгаем в ветку ожидания
            if (InkDialogueManager.Instance != null)
                InkDialogueManager.Instance.JumpToKnot("waiting_for_potions");
            
            // На всякий случай сохраняем и в прогресс
            DialogueProgressStore.SetStartKnot("FairyDialogue", "waiting_for_potions");
        }
    }

    private void CompleteKeyQuest()
    {
        if (keyCollectionQuest == null)
            keyCollectionQuest = FindAnyObjectByType<KeyCollectionQuest>();

        if (keyCollectionQuest == null)
        {
            Debug.LogWarning("[InkTagRouter] KeyCollectionQuest не найден в сцене (тег key_quest_complete проигнорирован)");
            return;
        }

        bool ok = keyCollectionQuest.TryCompleteQuest();
        Debug.Log($"[InkTagRouter] key_quest_complete -> {ok}");
        if (!ok)
        {
            InteractionDetector.ShowHint("Нужно больше ключей.");
            if (InkDialogueManager.Instance != null)
                InkDialogueManager.Instance.JumpToKnot("waiting_for_keys");
            
            DialogueProgressStore.SetStartKnot("FairyDialogue", "waiting_for_keys");
        }
        else
        {
            // При успешной сдаче ключей переводим диалог в фазу уничтожения книги и выдаём квест
            AcceptQuestByKey("destroy_book");
            DialogueProgressStore.SetStartKnot("FairyDialogue", "puzzle_active");
        }
    }

    private void AcceptQuestByKey(string key)
    {
        Debug.Log($"[InkTagRouter] AcceptQuestByKey called with key: {key}");
        var q = ResolveQuest(key);
        Debug.Log($"[InkTagRouter] Resolved quest: {q?.name ?? "null"}");
        if (q == null) return;
        if (QuestManager.Instance == null)
        {
            Debug.LogError("[InkTagRouter] QuestManager.Instance is null!");
            return;
        }
        if (QuestManager.Instance.HasQuest(q)) 
        {
            Debug.Log("[InkTagRouter] Player already has this quest");
            return;
        }
        QuestManager.Instance.AcceptQuest(q);
        Debug.Log($"[InkTagRouter] Quest '{q.title}' accepted and sent to QuestManager");
    }

    private void CompleteQuestByKey(string key)
    {
        var q = ResolveQuest(key);
        if (q == null) return;
        if (QuestManager.Instance == null) return;
        QuestManager.Instance.CompleteQuest(q);
    }

    private QuestDataSO ResolveQuest(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;

        QuestDataSO FromDb(string questId)
        {
            var res = QuestManager.Instance != null ? QuestManager.Instance.GetQuestByKey(questId) : null;
            return res;
        }

        switch (key)
        {
            case "find_cave":
            case "cave":
            case "quest1":
                return findCaveQuest != null ? findCaveQuest : FromDb("find_cave");
            case "collect_potion":
            case "potion":
            case "quest2":
                return collectPotionQuest != null ? collectPotionQuest : FromDb("collect_potion");
            case "collect_key":
            case "key":
            case "quest3":
                return collectKeyQuest != null ? collectKeyQuest : FromDb("collect_key");
            case "destroy_book":
            case "destroybook":
            case "book_destroy":
            case "quest4":
                return destroyBookQuest != null ? destroyBookQuest : FromDb("destroy_book");
            default:
                return null;
        }
    }
}
