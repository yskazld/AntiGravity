using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class StageSelectManager : MonoBehaviour
{
    AsyncOperation _loadOp;

    public GameObject confirmPanel;
    public TextMeshProUGUI stageNameText;
    public TextMeshProUGUI stageSizeText;
    public TextMeshProUGUI blockKindText;
    public TextMeshProUGUI clearConditionText;
    public TextMeshProUGUI gravityTypeText;

    public static int selectedStageIndex = 1;
    public GameObject freeModePanel; // 使うならInspectorでセット

    // ─────────────────────────────────────────────────────────
    // ステージ選択ボタン（1〜9の各ボタン）から呼ばれる
    public void OnClickStageButton(int stageIndex)
    {
        selectedStageIndex = stageIndex;

        // 表示用テキスト更新
        string stageSize = GetStageSize(stageIndex);
        string blockKinds = $"{GetBlockKindCount(stageIndex)} コ";
        string gravity = GetGravity(stageIndex);
        string clearLine = $"{GetClearLineCount(stageIndex)} ライン";

        // 参照するだけでもOK（エラー回避用）
        float _ = GetTopLineY(stageIndex);

        stageNameText.text = $"ステージ{ToZenkaku(stageIndex.ToString())}";
        stageSizeText.text = stageSize;
        blockKindText.text = ToZenkaku(blockKinds);
        clearConditionText.text = ToZenkaku(clearLine);
        gravityTypeText.text = gravity;

        confirmPanel.SetActive(true);

        // ★ ここでプリロード開始（早めに着手）
        BeginPreloadSelectedStage();
    }
    // ─────────────────────────────────────────────────────────

    // StartボタンのOnClickに残したい場合は「事前準備だけ」行う
    public void OnClickStartButton()
    {
        PrepareSelectedStageData(); // ロードはしない（扉完了時に行う）
    }

    // 扉が開き切った後（SplitConfirmPanel.OnCompleted）にこれ1つを呼ぶ
    public void StartSelectedStageAfterDoor()
    {
        StartCoroutine(CoStartSelectedStageAfterDoor());
    }

    private IEnumerator CoStartSelectedStageAfterDoor()
    {
        // 念のためデータ準備（OnClickStartButtonを飛ばしても安全）
        PrepareSelectedStageData();

        // 演出の余韻（任意・unscaled）
        yield return new WaitForSecondsRealtime(0.1f);

        // 念のため時間を再開
        Time.timeScale = 1f;

        // シーン遷移
        SceneManager.LoadScene("GameScene");
    }

    // ▼ データ準備（GameSceneが参照する値をまとめてセット）
    private void PrepareSelectedStageData()
    {
        // ステージサイズタイプ
        switch (selectedStageIndex)
        {
            case 1: StageSetup.stageSizeType = StageSetup.StageSizeType.Normal; break;
            case 2: StageSetup.stageSizeType = StageSetup.StageSizeType.SquareSmall; break;
            case 3: StageSetup.stageSizeType = StageSetup.StageSizeType.Huge; break;
            case 4: StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge; break;
            case 5: StageSetup.stageSizeType = StageSetup.StageSizeType.Normal; break;
            case 6: StageSetup.stageSizeType = StageSetup.StageSizeType.SquareSmall; break;
            case 7: StageSetup.stageSizeType = StageSetup.StageSizeType.Huge; break;
            case 8: StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge; break;
            case 9: StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge; break;
            default: StageSetup.stageSizeType = StageSetup.StageSizeType.Normal; break;
        }

        // GameData（GameSceneで使うパラメータ群）
        GameData.selectedStage = new StageData
        {
            stageNumber = selectedStageIndex,
            stageSize = GetStageSize(selectedStageIndex),
            blockKindCount = GetBlockKindCount(selectedStageIndex),
            gravityType = GetGravity(selectedStageIndex),
            clearLineCount = GetClearLineCount(selectedStageIndex),
            gridWidth = GetStageWidth(selectedStageIndex),
            gridHeight = GetStageHeight(selectedStageIndex),
            topLineY = GetTopLineY(selectedStageIndex)
        };
    }

    // ─────────── 表示/設定用のヘルパ ───────────
    string GetStageSize(int stage)
    {
        switch (stage)
        {
            case 1: return "ノーマル";
            case 2: return "スクエア(小)";
            case 3: return "ヒュージ";
            case 4: return "スクエア(大)";
            case 5: return "ノーマル";
            case 6: return "スクエア(小)";
            case 7: return "ヒュージ";
            case 8: return "スクエア(大)";
            case 9: return "スクエア(大)";
            default: return "不明";
        }
    }

    public static int GetBlockKindCount(int stage)
    {
        switch (stage)
        {
            case 1: return 7;
            case 2: return 7;
            case 3: return 15;
            case 4: return 22;
            case 5: return 22;
            case 6: return 15;
            case 7: return 30;
            case 8: return 30;
            case 9: return 36;
            default: return 0;
        }
    }

    string GetGravity(int stage)
    {
        switch (stage)
        {
            case 1:
            case 3:
            case 5:
            case 7: return "下 のみ";
            case 2:
            case 4: return "下/上";
            case 6:
            case 8:
            case 9: return "下/上/左/右";
            default: return "不明";
        }
    }

    public static int GetClearLineCount(int stage)
    {
        switch (stage)
        {
            case 1:
            case 2: return 5; //5
            case 3:
            case 4: return 7; //7
            case 5:
            case 6: return 10; //10
            case 7:
            case 8: return 10; //10
            case 9: return 20; //20
            default: return 0;
        }
    }

    public void CloseConfirmPanel() => confirmPanel.SetActive(false);

    public static string ToZenkaku(string input)
    {
        return input.Replace("0", "０")
                    .Replace("1", "１")
                    .Replace("2", "２")
                    .Replace("3", "３")
                    .Replace("4", "４")
                    .Replace("5", "５")
                    .Replace("6", "６")
                    .Replace("7", "７")
                    .Replace("8", "８")
                    .Replace("9", "９");
    }

    int GetStageWidth(int stage)
    {
        switch (stage)
        {
            case 1: return 10;
            case 2: return 10;
            case 3: return 20;
            case 4: return 20;
            case 5: return 10;
            case 6: return 10;
            case 7: return 20;
            case 8: return 20;
            case 9: return 20;
            default: return 10;
        }
    }

    int GetStageHeight(int stage)
    {
        switch (stage)
        {
            case 1: return 20;
            case 2: return 10;
            case 3: return 40;
            case 4: return 20;
            case 5: return 20;
            case 6: return 10;
            case 7: return 40;
            case 8: return 20;
            case 9: return 20;
            default: return 20;
        }
    }

    float GetTopLineY(int stage)
    {
        switch (stage)
        {
            case 1: return 25f;
            case 2: return 20f;
            case 3: return 35f;
            case 4: return 25f;
            case 5: return 25f;
            case 6: return 20f;
            case 7: return 35f;
            case 8: return 25f;
            case 9: return 25f; // フリーモード仮
            default: return 10f;
        }
    }
    // StartボタンのOnClickで最初に呼ぶ：データ準備＋非同期ロード開始（まだ遷移しない）
    public void BeginPreloadSelectedStage()
    {
        PrepareSelectedStageData();   // ← 前回渡したやつ（選択ステージの各種セット）
        Time.timeScale = 1f;          // 念のため再開

        if (_loadOp == null)
        {
            _loadOp = SceneManager.LoadSceneAsync("GameScene");
            _loadOp.allowSceneActivation = false;   // 扉が開き切るまで待機

            // // ★ ここで Overlay を表示（扉とほぼ同時に被せる）
            // LoadingOverlay.Instance?.Show(_loadOp, "ロードチュウ...");
        }
    }
    public void ShowOverlayNow()
    {
        if (LoadingOverlay.Instance != null)
            LoadingOverlay.Instance.Show(_loadOp, "ロードチュウ…");
    }

    // 扉開き切ったら呼ぶ：プリロード済みシーンをアクティブ化して一気に切替
    // public void ActivatePreloadedScene()
    // {
    //     StartCoroutine(CoActivatePreloadedScene());
    // }
    // ★ 開き切ったら即アクティベート（待機しない版）
    public void ActivatePreloadedScene()
    {
        if (_loadOp != null)
        {
            _loadOp.allowSceneActivation = true;    // すぐ切替
            _loadOp = null;
        }
        else
        {
            // 念のため（プリロードが無かった場合）
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
        }
    }

    IEnumerator CoActivatePreloadedScene()
    {
        if (_loadOp == null)
        {
            // もしプリロードがまだなら保険として同期ロード
            SceneManager.LoadScene("GameScene");
            yield break;
        }

        // ほぼ読み込み完了(0.9付近)まで待つ。扉アニメはゆっくり進行中。
        while (_loadOp.progress < 0.89f)
            yield return null;

        // 演出の余韻（任意）
        yield return new WaitForSecondsRealtime(0.05f);

        _loadOp.allowSceneActivation = true;   // ここで一気に切替
        _loadOp = null;
    }

}



// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using TMPro;
// using UnityEngine.SceneManagement; // ← すでに入っていれば不要！

// public class StageSelectManager : MonoBehaviour
// {
//     public GameObject confirmPanel;
//     public TextMeshProUGUI stageNameText;
//     public TextMeshProUGUI stageSizeText;
//     public TextMeshProUGUI blockKindText;
//     public TextMeshProUGUI clearConditionText;
//     public TextMeshProUGUI gravityTypeText;
//     public static int selectedStageIndex = 1;


//     public GameObject freeModePanel; // ← Inspectorで「自由設定パネル」をアサイン


//     public void OnClickStageButton(int stageIndex)
//     {
//         selectedStageIndex = stageIndex;

//         // ステージごとの条件を取得
//         string stageName = $"ステージ{stageIndex}";
//         string stageSize = GetStageSize(stageIndex);
//         string blockKinds = $"{GetBlockKindCount(stageIndex)} シュルイ";
//         string gravity = GetGravity(stageIndex);
//         string clearLine = $"{GetClearLineCount(stageIndex)} ライン";

//         // ✅ TopLineYをステージ別に取得
//         float topLineY = GetTopLineY(stageIndex); // ← ここで安全に呼び出し

//         // UIに反映
//         stageNameText.text = $"ステージ{ToZenkaku(stageIndex.ToString())}";
//         blockKindText.text = $"{ToZenkaku(blockKinds.ToString())}";
//         clearConditionText.text = $"{ToZenkaku(clearLine.ToString())}";
//         // stageNameText.text = stageName;
//         stageSizeText.text = $"{stageSize}";
//         // blockKindText.text = $"ブロックタイプ：{blockKinds}";
//         gravityTypeText.text = $"{gravity}";
//         // clearConditionText.text = $"クリアジョウケン：{clearLine}ライン";

//         confirmPanel.SetActive(true);
//     }

//     string GetStageSize(int stage)
//     {
//         switch (stage)
//         {
//             // case 1: return "ミニ";
//             case 1: return "ノーマル";
//             case 2: return "スクエア(小)";
//             case 3: return "ヒュージ";
//             case 4: return "スクエア(大)";
//             case 5: return "ノーマル";
//             case 6: return "スクエア(小)";
//             case 7: return "ヒュージ";
//             case 8: return "スクエア(大)";
//             case 9: return "スクエア(大)";
//             default: return "不明";
//         }
//     }

//     public static int GetBlockKindCount(int stage)
//     {
//         switch (stage)
//         {
//             case 1: return 7;
//             case 2: return 7;
//             case 3: return 15;
//             case 4: return 22;
//             case 5: return 22;
//             case 6: return 15;
//             case 7: return 30;
//             case 8: return 30;
//             case 9: return 36;
//             default: return 0;
//         }
//     }

//     string GetGravity(int stage)
//     {
//         switch (stage)
//         {
//             case 1:
//             case 3:
//             case 5:
//             case 7: return "下のみ";
//             case 2:
//             case 4: return "上下";
//             case 6:
//             case 8:
//             case 9: return "上下左右";
//             default: return "不明";
//         }
//     }

//     public static int GetClearLineCount(int stage)
//     {
//         switch (stage)
//         {
//             case 1:
//             case 2: return 5; //5
//             case 3:
//             case 4: return 7; //7
//             case 5:
//             case 6: return 10; //10
//             case 7:
//             case 8: return 10; //10
//             case 9: return 20; //20
//             default: return 0;
//         }
//     }
//     public void CloseConfirmPanel()
//     {
//         confirmPanel.SetActive(false);
//     }
//     public static string ToZenkaku(string input)
//     {
//         return input.Replace("0", "０")
//                     .Replace("1", "１")
//                     .Replace("2", "２")
//                     .Replace("3", "３")
//                     .Replace("4", "４")
//                     .Replace("5", "５")
//                     .Replace("6", "６")
//                     .Replace("7", "７")
//                     .Replace("8", "８")
//                     .Replace("9", "９");
//     }

//     public void OnClickStartButton()
//     {
//         // if (selectedStageIndex == 9)
//         // {
//         //     // ステージ9（フリーモード）の場合は、設定パネルを開く
//         //     confirmPanel.SetActive(false);
//         //     freeModePanel.SetActive(true);
//         //     return;
//         // }

//         // // ✅ ステージサイズタイプを設定（GameSceneで使用される！）
//         switch (selectedStageIndex)
//         {
//             case 1:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.Normal;
//                 break;
//             case 2:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.SquareSmall;
//                 break;
//             case 3:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.Huge;
//                 break;
//             case 4:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge;
//                 break;
//             case 5:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.Normal;
//                 break;
//             case 6:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.SquareSmall;
//                 break;
//             case 7:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.Huge;
//                 break;
//             case 8:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge;
//                 break;
//             case 9:
//                 StageSetup.stageSizeType = StageSetup.StageSizeType.SquareLarge;
//                 break;
//         }




//         // 通常ステージの処理（1〜8）
//         GameData.selectedStage = new StageData()
//         {
//             stageNumber = selectedStageIndex,
//             stageSize = GetStageSize(selectedStageIndex),
//             blockKindCount = GetBlockKindCount(selectedStageIndex),
//             gravityType = GetGravity(selectedStageIndex),
//             clearLineCount = GetClearLineCount(selectedStageIndex),

//             // サイズマッピング
//             gridWidth = GetStageWidth(selectedStageIndex),
//             gridHeight = GetStageHeight(selectedStageIndex),
//             topLineY = GetTopLineY(selectedStageIndex) // ← これを追加！
//         };

//         // SceneManager.LoadScene("GameScene");
//     }

//     int GetStageWidth(int stage)
//     {
//         switch (stage)
//         {
//             case 1: return 10;
//             case 2: return 10;
//             case 3: return 20;
//             case 4: return 20;
//             case 5: return 10;
//             case 6: return 10;
//             case 7: return 20;
//             case 8: return 20;
//             case 9: return 20;
//             default: return 10;
//         }
//     }

//     int GetStageHeight(int stage)
//     {
//         switch (stage)
//         {
//             case 1: return 20;
//             case 2: return 10;
//             case 3: return 40;
//             case 4: return 20;
//             case 5: return 20;
//             case 6: return 10;
//             case 7: return 40;
//             case 8: return 20;
//             case 9: return 20;
//             default: return 20;
//         }
//     }

//     ///////重力反転するライン条件は、GameManagerの  void CheckAutoGravityRotation()メソッドの中

//     float GetTopLineY(int stage)
//     {
//         switch (stage)
//         {
//             case 1: return 25f;
//             case 2: return 20f;
//             case 3: return 25f;
//             case 4: return 25f;
//             case 5: return 25f;
//             case 6: return 20f;
//             case 7: return 25f;
//             case 8: return 25f;
//             case 9: return 25f; // フリーモード仮値
//             default: return 10f;
//         }
//     }

//     public void LoadGameSceneAfterDoor()
//     {
//         StartCoroutine(CoLoad());
//     }

//     System.Collections.IEnumerator CoLoad()
//     {
//         // 必要なら0.05〜0.15秒だけ、演出の余韻を取る（任意）
//         yield return new WaitForSecondsRealtime(0.1f);

//         // 非同期ロードにしてもOK（SEは常駐なので切れない）
//         // var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("GameScene");
//         // op.allowSceneActivation = true;

//         UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
//     }
// }
