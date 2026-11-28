using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class NPCSceneBuilder
{
    [MenuItem("BE-THE-ONE/Create NPC Scene")]
    public static void CreateScene()
    {
        if (GameObject.Find("NPC_TestSpace") != null)
        {
            Debug.LogWarning("NPC scene already exists.");
            return;
        }

        GameObject root = new GameObject("NPC_TestSpace");

        // 바닥 생성
        GameObject floor = GameObject.CreatePrimitive(
            PrimitiveType.Cube);

        floor.name = "Floor";
        floor.transform.SetParent(root.transform);
        floor.transform.position = new Vector3(0, -0.15f, 0);
        floor.transform.localScale = new Vector3(16, 0.3f, 12);

        // NPC 4명 생성
        string[] names = {
            "NPC_01",
            "NPC_02",
            "NPC_03",
            "NPC_Teacher"
        };

        Color[] colors = {
            new Color(0.3f, 0.5f, 0.9f),
            new Color(0.3f, 0.8f, 0.4f),
            new Color(0.9f, 0.6f, 0.2f),
            new Color(0.6f, 0.3f, 0.8f)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject npc = GameObject.CreatePrimitive(
                PrimitiveType.Capsule);

            npc.name = names[i];
            npc.transform.SetParent(root.transform);
            npc.transform.position =
                new Vector3(-4.5f + i * 3f, 1f, 2f);

            Material material = new Material(
                Shader.Find("Universal Render Pipeline/Lit"));

            material.color = colors[i];
            npc.GetComponent<Renderer>().sharedMaterial = material;
        }

        // 카메라 위치 설정
        Camera camera = Camera.main;

        if (camera != null)
        {
            camera.transform.position = new Vector3(0, 4, -10);
            camera.transform.LookAt(new Vector3(0, 1, 2));
            camera.fieldOfView = 60;
        }

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = root;

        Debug.Log("NPC test scene created successfully.");
    }
}
