#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class IconCheck
{
    [MenuItem("Tools/Check Starter Icons")]
    static void Run()
    {
        string[] targets =
        {
            "Armor/ArmyCap(Black)", "Armor/Balaclava1", "Armor/headset1",
            "Armor/SentryLightVest", "Armor/SmallBag", "Weapon/R08",
        };

        foreach (string t in targets)
        {
            Sprite s = Resources.Load<Sprite>("Art/UI/Item/" + t);
            string fileName = t.Substring(t.IndexOf('/') + 1);

            Debug.Log($"[IconCheck] {t} → Resources.Load: {(s != null ? "성공" : "실패")}");

            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Sprite"))
                Debug.Log($"    실제 위치: {AssetDatabase.GUIDToAssetPath(guid)}");
        }
    }
}
#endif