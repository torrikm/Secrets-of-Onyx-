using UnityEngine;

[System.Serializable]
public class DialogueData
{
    public string dialogueID;
    public string characterName;

    [TextArea(3, 10)]
    public string[] sentences;
}
