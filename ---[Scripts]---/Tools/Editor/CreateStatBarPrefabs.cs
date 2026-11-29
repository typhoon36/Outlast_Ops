using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public static class CreateStatBarPrefabs
{
    const string TargetFolder = "Assets/Resources/UI/Prefabs";

    [MenuItem("Tools/Create Stat Bar Prefab")]
    public static void CreatePrefabs()
    {
        EnsureFolderExists(TargetFolder);

        // Root
        GameObject root = new GameObject("statBarPrefab", typeof(RectTransform));
        var hlg = root.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;

        var csf = root.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // LabelText
        GameObject labelGO = new GameObject("LabelText", typeof(RectTransform));
        labelGO.transform.SetParent(root.transform, false);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = "스탯명";
        label.fontSize = 14;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Left;
        var leLabel = labelGO.AddComponent<LayoutElement>();
        leLabel.preferredWidth = 220;
        leLabel.flexibleWidth = 0;

        // BarRoot (background)
        GameObject barRoot = new GameObject("BarRoot", typeof(RectTransform));
        barRoot.transform.SetParent(root.transform, false);
        var bg = barRoot.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        var leBar = barRoot.AddComponent<LayoutElement>();
        leBar.preferredWidth = 260;
        leBar.flexibleWidth = 1;
        leBar.minHeight = 18;

        // Fill (child)
        GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
        fillGO.transform.SetParent(barRoot.transform, false);
        var fillImg = fillGO.AddComponent<Image>();
        fillImg.color = new Color(0.22f, 0.6f, 1f, 1f);
        // Anchor/stretch to left
        RectTransform rt = fillGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(0f, 0f);

        // ValueText
        GameObject valueGO = new GameObject("ValueText", typeof(RectTransform));
        valueGO.transform.SetParent(root.transform, false);
        var value = valueGO.AddComponent<TextMeshProUGUI>();
        value.text = "0";
        value.fontSize = 14;
        value.color = Color.white;
        value.alignment = TextAlignmentOptions.Right;
        var leValue = valueGO.AddComponent<LayoutElement>();
        leValue.preferredWidth = 80;
        leValue.flexibleWidth = 0;

        // Save prefab
        string path = TargetFolder + "/statBarPrefab.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);

        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Create Stat Bar Prefab", $"Prefab created:\n{path}", "OK");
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