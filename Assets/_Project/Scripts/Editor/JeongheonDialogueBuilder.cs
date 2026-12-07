using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class JeongheonDialogueBuilder
{
    private const string Folder =
        "Assets/_Project/Prefabs/UI";

    [MenuItem("BE-THE-ONE/Create Dialogue Prefab")]
    public static void Create()
    {
        var scene = UnityEngine.SceneManagement
            .SceneManager.GetActiveScene();

        if (scene.name != "Test_Jeongheon")
        {
            Debug.LogError("Open Test_Jeongheon first.");
            return;
        }

        var manager = GameObject.Find("DialogueManager");

        if (manager == null)
        {
            Debug.LogError("DialogueManager not found.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder(
                "Assets/_Project/Prefabs", "UI");

        var source = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/Resources/DialogueFonts/NotoSansCJKkr-Regular.otf");

        if (source == null)
        {
            Debug.LogError("Korean font not found.");
            return;
        }

        string fontPath = Folder + "/DialogueKorean.asset";

        var font = AssetDatabase
            .LoadAssetAtPath<TMP_FontAsset>(fontPath);

        if (font == null)
        {
            font = TMP_FontAsset.CreateFontAsset(source);
            font.atlasPopulationMode =
                AtlasPopulationMode.Dynamic;

            AssetDatabase.CreateAsset(font, fontPath);

            foreach (var texture in font.atlasTextures)
                if (texture != null &&
                    !AssetDatabase.Contains(texture))
                    AssetDatabase.AddObjectToAsset(texture, font);

            if (font.material != null &&
                !AssetDatabase.Contains(font.material))
                AssetDatabase.AddObjectToAsset(
                    font.material, font);

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        string prefabPath = Folder + "/DialogueCanvas.prefab";

        if (AssetDatabase.LoadAssetAtPath<GameObject>(
            prefabPath) != null)
        {
            Debug.LogWarning("Dialogue prefab already exists.");
            return;
        }

        var root = new GameObject(
            "DialogueCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(Image));

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(760, 500);
        rect.localScale = Vector3.one * 0.002f;

        root.GetComponent<Image>().color =
            new Color(0.07f, 0.12f, 0.19f, 0.96f);

        AddText(root, font, "NameText", 30, -15, 55);
        AddText(root, font, "PlayerText", 25, -75, 65);
        AddText(root, font, "NpcText", 28, -145, 115);
        AddText(root, font, "StatusText", 22, -265, 40);
        AddText(root, font, "ChoiceText", 24, -310, 125);
        AddText(root, font, "GuideText", 19, -450, 40);

        var prefab = PrefabUtility.SaveAsPrefabAsset(
            root, prefabPath);

        Object.DestroyImmediate(root);

        var instance = (GameObject)
            PrefabUtility.InstantiatePrefab(prefab, scene);

        var cam = Camera.main;

        if (cam != null)
        {
            instance.transform.position =
                cam.transform.position +
                cam.transform.forward * 2f;

            instance.transform.rotation =
                cam.transform.rotation;
        }

        var ui = manager.GetComponent<VRDialogueUI>();

        if (ui == null)
            ui = manager.AddComponent<VRDialogueUI>();

        var so = new SerializedObject(ui);

        so.FindProperty("prefabCanvas").objectReferenceValue =
            instance.GetComponent<Canvas>();

        Bind(so, instance, "nameText", "NameText");
        Bind(so, instance, "npcText", "NpcText");
        Bind(so, instance, "playerText", "PlayerText");
        Bind(so, instance, "statusText", "StatusText");
        Bind(so, instance, "prefabChoiceText", "ChoiceText");
        Bind(so, instance, "prefabGuideText", "GuideText");

        so.ApplyModifiedProperties();

        instance.SetActive(false);

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("Dialogue prefab created successfully");
    }

    private static void Bind(
        SerializedObject so, GameObject root,
        string field, string child)
    {
        so.FindProperty(field).objectReferenceValue =
            root.transform.Find(child).GetComponent<TMP_Text>();
    }

    private static void AddText(
        GameObject root, TMP_FontAsset font,
        string name, int size, float y, float height)
    {
        var obj = new GameObject(
            name, typeof(RectTransform),
            typeof(TextMeshProUGUI));

        obj.transform.SetParent(root.transform, false);

        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, y);
        rect.sizeDelta = new Vector2(720, height);

        var text = obj.GetComponent<TextMeshProUGUI>();

        text.font = font;
        text.fontSize = size;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = "";

        if (name == "NameText")
            text.color = new Color(0.55f, 0.85f, 1f);

        if (name == "GuideText")
            text.color = Color.yellow;
    }
}
