using UnityEngine;
using UnityEditor;
using System.IO;

public class ExportBlockPrefabsToSprite : EditorWindow
{
    [MenuItem("Tools/Export Block Prefabs to PNG Sprites")]
    public static void ExportSprites()
    {
        string prefabFolder = "Assets/Prefab";
        string saveFolder = "Assets/Sprites/Generated";

        if (!Directory.Exists(saveFolder))
            Directory.CreateDirectory(saveFolder);

        string[] prefabPaths = Directory.GetFiles(prefabFolder, "*.prefab", SearchOption.AllDirectories);

        foreach (string path in prefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.sprite == null) continue;

            Texture2D tex = sr.sprite.texture;
            if (tex == null) continue;

            // Texture全体から該当範囲を切り出し
            Rect rect = sr.sprite.textureRect;
            Texture2D croppedTex = new Texture2D((int)rect.width, (int)rect.height);
            Color[] pixels = tex.GetPixels(
                (int)rect.x,
                (int)rect.y,
                (int)rect.width,
                (int)rect.height
            );
            croppedTex.SetPixels(pixels);
            croppedTex.Apply();

            // PNGに保存
            byte[] pngData = croppedTex.EncodeToPNG();
            string filename = Path.GetFileNameWithoutExtension(path);
            string savePath = Path.Combine(saveFolder, filename + ".png");
            File.WriteAllBytes(savePath, pngData);

            Debug.Log($"✅ Exported: {filename}.png");
        }

        AssetDatabase.Refresh();
        Debug.Log("✅ 全てのSpriteを書き出しました！");
    }
}
