// Assets/Editor/AddBlockControllerToPrefabs.cs

using UnityEngine;
using UnityEditor;
using System.IO;

public class AddBlockControllerToPrefabs : EditorWindow
{
    [MenuItem("Tools/Add BlockController to Prefabs")]
    public static void AddControllerToPrefabs()
    {
        string targetFolder = "Assets/Prefab"; // ← 必要に応じて変更してください
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { targetFolder });

        int addedCount = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null) continue;

            // すでに BlockController があるか？
            if (prefab.GetComponent<BlockController>() != null)
            {
                continue;
            }

            // BlockGroup を持つものだけ対象
            if (prefab.GetComponent<BlockGroup>() != null)
            {
                // プレハブのインスタンスを編集可能に開く
                GameObject instance = PrefabUtility.LoadPrefabContents(path);

                if (instance.GetComponent<BlockController>() == null)
                {
                    instance.AddComponent<BlockController>();
                    Debug.Log($"✅ BlockController を追加: {path}");
                    addedCount++;
                }

                PrefabUtility.SaveAsPrefabAsset(instance, path);
                PrefabUtility.UnloadPrefabContents(instance);
            }
        }

        Debug.Log($"🧩 処理完了：BlockController を追加したPrefab数 = {addedCount}");
        EditorUtility.DisplayDialog("完了", $"BlockController を追加したPrefab数: {addedCount}", "OK");
    }
}
