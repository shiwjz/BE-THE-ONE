using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    public string npcName;

    [TextArea]
    public string greeting;

    public string[] choices;

    [TextArea]
    public string[] responses;
}
