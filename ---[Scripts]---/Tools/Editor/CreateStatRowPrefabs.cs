using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public static class CreateStatRowPrefabs
{
    const string TargetFolder = "Assets/Resources/UI/Prefabs";

    [MenuItem("Tools/Create Stat Row Prefabs")]
    public static void CreatePrefabs()
    {
        EnsureFolderExists(TargetFolder);

        // --- 기본 statRowPrefab ---
        GameObject root = new GameObject("statRowPrefab", typeof(RectTransform));
        var hlg = root.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var csf = root.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // LabelText
        GameObject labelGO = new GameObject("LabelText", typeof(RectTransform));
        labelGO.transform.SetParent(root.transform, false);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = "Label";
        label.fontSize = 14;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Left;
        var leLabel = labelGO.AddComponent<LayoutElement>();
        leLabel.preferredWidth = 220;
        leLabel.flexibleWidth = 0;

        // ValueText
        GameObject valueGO = new GameObject("ValueText", typeof(RectTransform));
        valueGO.transform.SetParent(root.transform, false);
        var value = valueGO.AddComponent<TextMeshProUGUI>();
        value.text = "Value";
        value.fontSize = 14;
        value.color = Color.white;
        value.alignment = TextAlignmentOptions.Right;
        var leValue = valueGO.AddComponent<LayoutElement>();
        leValue.preferredWidth = 160;
        leValue.flexibleWidth = 0;

        string path1 = TargetFolder + "/statRowPrefab.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path1);

        // --- 강조 statRowHighlightPrefab ---
        GameObject highlight = Object.Instantiate(root);
        highlight.name = "statRowHighlightPrefab";
        var img = highlight.AddComponent<Image>();
        img.color = new Color(0.95f, 0.6f, 0.08f, 1f); // 주황색

        var lbl2 = highlight.transform.Find("LabelText").GetComponent<TextMeshProUGUI>();
        var val2 = highlight.transform.Find("ValueText").GetComponent<TextMeshProUGUI>();
        lbl2.color = Color.black;
        val2.color = Color.black;

        string path2 = TargetFolder + "/statRowHighlightPrefab.prefab";
        PrefabUtility.SaveAsPrefabAsset(highlight, path2);

        // cleanup
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(highlight);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Create Stat Row Prefabs", $"생성됨:\n{path1}\n{path2}", "OK");
    }

    static void EnsureFolderExists(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}