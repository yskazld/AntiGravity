using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class BlockColorEditor : EditorWindow
{
    // ▼ 先頭7色＝ビビッド固定（はっきりした基本色）
    private static readonly string[] vivid7 = new string[]
    {
        "#FF3B30", // Red
        "#FF9500", // Orange
        "#FFCC00", // Yellow
        "#34C759", // Green
        "#00C7BE", // Cyan/Teal
        "#007AFF", // Blue
        "#AF52DE", // Violet
    };

    // // ▼ 追加29色（重複なし・被りにくいバランス）
    // private static readonly string[] extra29 = new string[]
    // {
    //     "#FF6B6B", "#FF7043", "#FFD166", "#AEEA00", "#00E5FF",
    //     "#42A5F5", "#5C6BC0", "#AB47BC", "#EC407A", "#8D6E63",
    //     "#26A69A", "#66BB6A", "#9CCC65", "#26C6DA", "#29B6F6",
    //     "#7E57C2", "#FF8A80", "#FFB74D", "#FFF176", "#B39DDB",
    //     "#80CBC4", "#90CAF9", "#CE93D8", "#F06292", "#A1887F",
    //     "#78909C", "#D4E157", "#8BC34A", "#C2185B"
    // };

    // ▼ 鮮やか重視の29色（灰・黒・茶を排除／被りを抑えて色相を広くカバー）
    private static readonly string[] extra29 = new string[]
    {
    "#FF1744", "#FF5252", "#FF5A5F", // vivid reds　８〜１０
    "#FF6D00", "#FF9100", "#FFAB40", // oranges　１１〜１３
    "#FFC400", "#FFD740",            // amber/yellow (高明度)　１４〜１５
    "#C6FF00", "#00E676", "#76FF03", // lime系　１６〜１８
    "#00B8D4",                       // green accent　１９
    "#1DE9B6", "#64FFDA",            // mint/teal　２０〜２１
    "#00E5FF", "#18FFFF", "#00B0FF", // cyan系　２２〜２４
    "#40C4FF", "#3D5AFE", "#2979FF", // light/blue　２５〜２７
    "#651FFF", "#7C4DFF", "#E040FB", // indigo/deep purple　２８〜３０
    "#B388FF", "#D500F9", "#F50057", // purple/magenta　３１〜３３
    "#FF4081", "#AEEA00", "#FF80AB"  // pink系　３４〜３６
    };

    // 実際に使う36色（先頭7色固定＋残り29色→順序最適化ボタンで並び替え可能）
    private List<string> hexColors;

    public List<GameObject> blockPrefabs = new List<GameObject>();
    private Vector2 scroll;

    [MenuItem("Tools/Block Color Assigner")]
    public static void ShowWindow()
    {
        GetWindow<BlockColorEditor>("Block Color Assigner");
    }

    private void OnEnable()
    {
        // デフォルトは [ビビッド7 + 残り29] の連結
        hexColors = vivid7.Concat(extra29).ToList(); // 7 + 29 = 36
    }

    void OnGUI()
    {
        GUILayout.Label("🧱 ブロックカラー割り当てツール", EditorStyles.boldLabel);
        GUILayout.Space(6);

        // プレハブ一覧
        SerializedObject so = new SerializedObject(this);
        SerializedProperty prop = so.FindProperty("blockPrefabs");
        EditorGUILayout.PropertyField(prop, new GUIContent("ブロックプレハブ一覧"), true);
        so.ApplyModifiedProperties();

        GUILayout.Space(8);

        // 操作ボタン群
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("色を一括適用する", GUILayout.Height(26)))
                AssignColorsToBlocks();

            if (GUILayout.Button("診断：類似色チェック", GUILayout.Height(26)))
                DiagnosePalette();

            if (GUILayout.Button("順序最適化（視認性）", GUILayout.Height(26)))
                OptimizeOrderFarthest();
        }

        GUILayout.Space(10);

        // 一覧プレビュー
        scroll = EditorGUILayout.BeginScrollView(scroll);
        for (int i = 0; i < hexColors.Count; i++)
        {
            if (ColorUtility.TryParseHtmlString(hexColors[i], out Color color))
            {
                EditorGUILayout.BeginHorizontal();
                var prev = GUI.backgroundColor;
                GUI.backgroundColor = color;
                GUILayout.Button($"#{i:00}  {hexColors[i]}", GUILayout.Height(20));
                GUI.backgroundColor = prev;

                // 色コードの直接編集も可能にしておく
                string edited = EditorGUILayout.TextField(hexColors[i], GUILayout.MaxWidth(120));
                if (edited != hexColors[i] && ColorUtility.TryParseHtmlString(edited, out _))
                    hexColors[i] = edited;

                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.EndScrollView();

        GUILayout.Space(6);
        EditorGUILayout.HelpBox("・先頭7色はビビッド固定。\n・「順序最適化」で隣り合う色の類似を軽減。\n・「診断」で最小ΔE（Lab距離）と近似ペアを表示。", MessageType.Info);
    }

    private void AssignColorsToBlocks()
    {
        if (blockPrefabs == null || blockPrefabs.Count == 0)
        {
            Debug.LogWarning("⚠️ blockPrefabs が未設定です。");
            return;
        }

        for (int i = 0; i < blockPrefabs.Count; i++)
        {
            GameObject prefab = blockPrefabs[i];
            if (prefab == null) continue;

            string hex = hexColors[i % hexColors.Count];
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                Debug.LogWarning($"❌ 色変換失敗: index={i}, hex={hex}");
                continue;
            }

            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject instance = PrefabUtility.LoadPrefabContents(path);

            SpriteRenderer[] children = instance.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in children) sr.color = color;

            PrefabUtility.SaveAsPrefabAsset(instance, path);
            PrefabUtility.UnloadPrefabContents(instance);

            Debug.Log($"✅ Block {i} に色 {hex} を適用しました");
        }
    }

    // —— 診断：最小距離と近似ペアを出力（ΔE*76, Lab）
    private void DiagnosePalette()
    {
        var labs = hexColors.Select(HexToLab).ToList();
        float minDist = float.MaxValue;
        (int a, int b) minPair = (-1, -1);

        for (int i = 0; i < labs.Count; i++)
        {
            for (int j = i + 1; j < labs.Count; j++)
            {
                float d = DeltaE76(labs[i], labs[j]);
                if (d < minDist) { minDist = d; minPair = (i, j); }
            }
        }

        Debug.Log($"🔎 最小ΔE ≈ {minDist:F1} （#{minPair.a:00}:{hexColors[minPair.a]} と #{minPair.b:00}:{hexColors[minPair.b]}）");
        if (minDist < 15f)
            Debug.LogWarning("⚠️ 一部の色が少し似ています（ΔE<15）。必要なら手動で差し替えや順序最適化を。");
        else
            Debug.Log("👍 全体として十分に区別可能な配色です。");
    }

    // —— 順序最適化：ファーストポイント（先頭7は固定、残り29を最遠選択で並べ替え）
    private void OptimizeOrderFarthest()
    {
        var fixedHead = hexColors.Take(7).ToList();           // ビビッド7は固定
        var pool = hexColors.Skip(7).ToList();                // 残り29を最適化対象

        var ordered = new List<string>(fixedHead);
        if (pool.Count == 0) return;

        // スタートはもっとも彩度高そうな色を選ぶ（ざっくり：HSVのSが高い順）
        string start = pool.OrderByDescending(h => RGBToHSV(ParseHex(h)).s).First();
        ordered.Add(start);
        pool.Remove(start);

        while (pool.Count > 0)
        {
            // 既存ordered全体からの最小距離が最大になる色を選ぶ
            string best = null;
            float bestScore = -1f;

            foreach (var h in pool)
            {
                var labH = HexToLab(h);
                float minD = float.MaxValue;
                foreach (var oh in ordered)
                {
                    float d = DeltaE76(labH, HexToLab(oh));
                    if (d < minD) minD = d;
                }
                if (minD > bestScore)
                {
                    bestScore = minD;
                    best = h;
                }
            }

            ordered.Add(best);
            pool.Remove(best);
        }

        hexColors = ordered;
        Debug.Log("🔁 順序最適化が完了しました（隣接色の似通いを軽減）。");
    }

    // ========= 色ユーティリティ =========

    private static (float h, float s, float v) RGBToHSV(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return (h, s, v);
    }

    private static Color ParseHex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
        return Color.magenta;
    }

    private static Vector3 HexToLab(string hex)
    {
        var c = ParseHex(hex);
        return RGBToLab(c);
    }

    // sRGB -> Linear
    private static float SrgbToLinear(float c)
    {
        return (c <= 0.04045f) ? (c / 12.92f) : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
    }

    // RGB(0-1) -> XYZ(D65)
    private static Vector3 RGBToXYZ(Color c)
    {
        float r = SrgbToLinear(c.r);
        float g = SrgbToLinear(c.g);
        float b = SrgbToLinear(c.b);

        // 行列は sRGB -> XYZ (D65)
        float x = r * 0.4124564f + g * 0.3575761f + b * 0.1804375f;
        float y = r * 0.2126729f + g * 0.7151522f + b * 0.0721750f;
        float z = r * 0.0193339f + g * 0.1191920f + b * 0.9503041f;
        return new Vector3(x, y, z);
    }

    // XYZ -> Lab
    private static Vector3 RGBToLab(Color c)
    {
        Vector3 xyz = RGBToXYZ(c);
        // 参照白 D65
        float xr = xyz.x / 0.95047f;
        float yr = xyz.y / 1.00000f;
        float zr = xyz.z / 1.08883f;

        float fx = LabF(xr);
        float fy = LabF(yr);
        float fz = LabF(zr);

        float L = 116f * fy - 16f;
        float a = 500f * (fx - fy);
        float b = 200f * (fy - fz);
        return new Vector3(L, a, b);
    }

    private static float LabF(float t)
    {
        return (t > 0.008856f) ? Mathf.Pow(t, 1f / 3f) : (7.787f * t + 16f / 116f);
    }

    // ΔE*76
    private static float DeltaE76(Vector3 lab1, Vector3 lab2)
    {
        return Vector3.Distance(lab1, lab2);
    }
}


// using UnityEngine;
// using UnityEditor;
// using System.Collections.Generic;

// public class BlockColorEditor : EditorWindow
// {
//     // private string[] hexColors = new string[]
//     // {
//     //     "#FF5733", "#33FF57", "#3357FF", "#FF33A1", "#A133FF",
//     //     "#33FFF2", "#FF8C33", "#8CFF33", "#338CFF", "#FF33D4",
//     //     "#D433FF", "#33FFD4", "#FFD433", "#A1FF33", "#33A1FF",
//     //     "#FF3380", "#8033FF", "#33FF80", "#FF8033", "#80FF33",
//     //     "#3380FF", "#FF33B8", "#B833FF", "#33FFB8", "#FFB833",
//     //     "#33B8FF", "#FF6633", "#66FF33", "#3366FF", "#FF3366",
//     //     "#6633FF", "#33FF66", "#FF9933", "#99FF33", "#3399FF"
//     // };

//     private string[] hexColors = new string[]
// {
//     "#FF4B4B", // 赤
//     "#FF9933", // オレンジ
//     "#FFEB3B", // 黄
//     "#B5E61D", // 黄緑
//     "#4CAF50", // 緑
//     "#00BCD4", // 青緑
//     "#00CFFF", // 水色
//     "#2196F3", // 青
//     "#3F51B5", // 紺
//     "#9C27B0", // 紫
//     "#E91E63", // 赤紫
//     "#FF80AB", // ピンク
//     "#8D6E63", // 茶色
//     "#FF5722", // 濃オレンジ
//     "#CDDC39", // ライム
//     "#00E676", // ミント
//     "#1565C0", // ディープブルー
//     "#673AB7", // ディープパープル
//     "#CE93D8", // ラベンダー
//     "#FF8A65", // サーモンピンク
//     "#40E0D0", // ターコイズ
//     "#F50057", // マゼンタ
//     "#3F51B5", // インディゴ
//     "#9E9E9E", // グレー
//     "#263238", // 黒に近い紺
//     "#FFF3E0", // ベージュ

//     // 🔽 追加の新色（10色）
//     "#C0CA33", // オリーブグリーン
//     "#4DD0E1", // スカイブルー
//     "#FFD54F", // クリームイエロー
//     "#F06292", // スモーキーピンク
//     "#A1887F", // モカブラウン
//     "#90A4AE", // ブルーグレー
//     "#FFB74D", // キャロットオレンジ
//     "#BA68C8", // ライラックパープル
//     "#81C784", // リーフグリーン
//     "#FFCDD2"  // ペールピンク
// };

//     public List<GameObject> blockPrefabs = new List<GameObject>();

//     private Vector2 scroll;

//     [MenuItem("Tools/Block Color Assigner")]
//     public static void ShowWindow()
//     {
//         GetWindow<BlockColorEditor>("Block Color Assigner");
//     }

//     void OnGUI()
//     {
//         GUILayout.Label("🧱 ブロックカラー割り当てツール", EditorStyles.boldLabel);
//         GUILayout.Space(5);

//         SerializedObject so = new SerializedObject(this);
//         SerializedProperty prop = so.FindProperty("blockPrefabs");
//         EditorGUILayout.PropertyField(prop, new GUIContent("ブロックプレハブ一覧"), true);
//         so.ApplyModifiedProperties();

//         GUILayout.Space(10);

//         if (GUILayout.Button("色を一括適用する", GUILayout.Height(30)))
//         {
//             AssignColorsToBlocks();
//         }

//         GUILayout.Space(10);
//         scroll = EditorGUILayout.BeginScrollView(scroll);
//         for (int i = 0; i < hexColors.Length; i++)
//         {
//             if (ColorUtility.TryParseHtmlString(hexColors[i], out Color color))
//             {
//                 EditorGUILayout.BeginHorizontal();
//                 GUI.backgroundColor = color;
//                 GUILayout.Button($"Block {i} - {hexColors[i]}", GUILayout.Height(20));
//                 GUI.backgroundColor = Color.white;
//                 EditorGUILayout.EndHorizontal();
//             }
//         }
//         EditorGUILayout.EndScrollView();
//     }

//     private void AssignColorsToBlocks()
//     {
//         for (int i = 0; i < blockPrefabs.Count; i++)
//         {
//             GameObject prefab = blockPrefabs[i];
//             if (prefab == null) continue;

//             // HexからColor取得
//             if (!ColorUtility.TryParseHtmlString(hexColors[i % hexColors.Length], out Color color))
//             {
//                 Debug.LogWarning($"❌ 色変換失敗: index={i}, hex={hexColors[i]}");
//                 continue;
//             }

//             // Prefabを編集可能にする
//             string path = AssetDatabase.GetAssetPath(prefab);
//             GameObject instance = PrefabUtility.LoadPrefabContents(path);

//             // 子の BlockUnit をすべて取得して色変更
//             SpriteRenderer[] children = instance.GetComponentsInChildren<SpriteRenderer>();
//             foreach (var sr in children)
//             {
//                 sr.color = color;
//             }

//             // 保存してアンロード
//             PrefabUtility.SaveAsPrefabAsset(instance, path);
//             PrefabUtility.UnloadPrefabContents(instance);

//             Debug.Log($"✅ Block {i} に色 {hexColors[i]} を適用しました");
//         }
//     }
// }
