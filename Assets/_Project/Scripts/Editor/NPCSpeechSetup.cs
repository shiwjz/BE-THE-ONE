using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class NPCSpeechSetup
{
    [MenuItem("BE-THE-ONE/Setup NPC Speech")]
    public static void Setup()
    {
        NPCDialogue[] npcs =
            Object.FindObjectsByType<NPCDialogue>(
                FindObjectsSortMode.None);

        foreach (NPCDialogue npc in npcs)
        {
            if (npc.GetComponent<NPCSpeech>() == null)
            {
                npc.gameObject.AddComponent<NPCSpeech>();
            }

            EditorUtility.SetDirty(npc.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        Debug.Log("NPC Speech Setup Complete: " + npcs.Length);
    }
}
