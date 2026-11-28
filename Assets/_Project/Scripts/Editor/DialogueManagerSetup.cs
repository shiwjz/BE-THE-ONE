using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class DialogueManagerSetup
{
    [MenuItem("BE-THE-ONE/Setup Dialogue Manager")]
    public static void Setup()
    {
        GameObject manager =
            GameObject.Find("DialogueManager");

        if (manager == null)
        {
            manager = new GameObject("DialogueManager");
        }

        if (manager.GetComponent<DialogueManager>() == null)
        {
            manager.AddComponent<DialogueManager>();
        }

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = manager;

        Debug.Log("Dialogue Manager Setup Complete!");
    }
}
