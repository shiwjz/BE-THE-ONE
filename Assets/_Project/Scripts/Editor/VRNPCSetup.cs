using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class VRNPCSetup
{
    [MenuItem("BE-THE-ONE/Setup VR NPC Interaction")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying ||
            EditorSceneManager.GetActiveScene().name != "Test_Jeongheon")
        {
            Debug.LogWarning("Open Test_Jeongheon in Edit mode.");
            return;
        }

        string[] names = {
            "NPC_01",
            "NPC_02",
            "NPC_03",
            "NPC_Teacher"
        };

        NpcRole[] roles = {
            NpcRole.Victim,
            NpcRole.Bully,
            NpcRole.Friend,
            NpcRole.Teacher
        };

        int count = 0;

        for (int i = 0; i < names.Length; i++)
        {
            GameObject npc = GameObject.Find(names[i]);

            if (npc == null)
            {
                Debug.LogWarning(names[i] + " not found.");
                continue;
            }

            SphereCollider trigger =
                npc.GetComponent<SphereCollider>();

            if (trigger == null)
                trigger = npc.AddComponent<SphereCollider>();

            trigger.isTrigger = true;
            trigger.radius = 1.2f;

            NpcInteractionController controller =
                npc.GetComponent<NpcInteractionController>();

            if (controller == null)
                controller = npc.AddComponent<NpcInteractionController>();

            SerializedObject so =
                new SerializedObject(controller);

            so.FindProperty("npcRole").enumValueIndex =
                (int)roles[i];

            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(npc);
            count++;
        }

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        Debug.Log("VR NPC Setup Complete: " + count + "/4");
    }
}
