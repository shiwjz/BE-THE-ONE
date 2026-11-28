
using UnityEngine;
using UnityEditor;

public static class CheckNPCMaterials
{
    [MenuItem("Tools/Check Missing Materials")]
    public static void Check()
    {
        int count = 0;

        foreach (var renderer in Object.FindObjectsByType<Renderer>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None))
        {
            if (!renderer.gameObject.scene.IsValid()) continue;

            var materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    Debug.LogWarning(
                        $"Missing Material: {renderer.name}, Element {i}",
                        renderer.gameObject
                    );
                    count++;
                }
            }
        }

        Debug.Log($"검사 완료: 빈 머티리얼 {count}개");
    }
}
