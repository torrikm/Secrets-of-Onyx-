using UnityEngine;

[CreateAssetMenu(fileName = "New Quest", menuName = "Quests/Quest Data")]
public class QuestDataSO : ScriptableObject
{
    [Header("Info")]
    public string id;
    public string title;
    [TextArea(3, 10)]
    public string description;
}
