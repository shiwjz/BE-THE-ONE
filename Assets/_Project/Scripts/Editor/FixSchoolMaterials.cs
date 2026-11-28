
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FixSchoolMaterials
{
    [MenuItem("Tools/Fix School Materials")]
    public static void Fix()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) return;

        int count = 0;

        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null ||
                filter.sharedMesh.subMeshCount != 1) continue;

            var materials = renderer.sharedMaterials;
            if (materials.Length <= 1) continue;

            Material valid = null;
            int validCount = 0;

            foreach (var mat in materials)
            {
                if (mat == null) continue;
                valid = mat;
                validCount++;
            }

            if (validCount != 1) continue;

            Undo.RecordObject(renderer, "Fix School Materials");
            renderer.sharedMaterials = new Material[] { valid };
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            EditorSceneManager.MarkSceneDirty(renderer.gameObject.scene);
            count++;
        }

        Debug.Log($"머티리얼 자동 수정 완료: {count}개");
    }
}
