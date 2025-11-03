using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StageUnlockManager : MonoBehaviour
{
    public GameObject[] stageButtons;
    public Image[] darkOverlays;

    // void Start()
    // {
    //     // ✅ 一時的にデバッグ用リセットを実行（本番ではコメントアウト）
    //     // ResetStageUnlockData();

    //     int unlockedStage = PlayerPrefs.GetInt("UnlockedStageCount", 1); // 今回までに解放されたステージ
    //     int justUnlocked = PlayerPrefs.GetInt("JustUnlocked", 0); // 今回新たに解放されたステージ（1〜9）

    //     Debug.Log($"🛠 Start()実行: UnlockedStage = {unlockedStage}, JustUnlocked = {justUnlocked}");

    //     // ✅ JustUnlockedが正しく設定されていて、演出可能範囲内なら実行
    //     if (justUnlocked >= 2 && justUnlocked < stageButtons.Length)
    //     {
    //         int fadeIndex = justUnlocked - 1; // 0ベースに変換（例：Stage5 → Index4）
    //         Debug.Log($"🔓 フェード演出対象: Stage {fadeIndex}");

    //         StartCoroutine(FadeInStage(fadeIndex));
    //     }
    //     else
    //     {
    //         Debug.Log("🔒 演出対象なし。JustUnlockedが0か、ステージ範囲外です。");
    //     }

    //     // ✅ JustUnlockedは一度だけ使うのでクリア
    //     PlayerPrefs.SetInt("JustUnlocked", 0);
    //     PlayerPrefs.Save();

    //     // ✅ 通常のステージボタン表示更新
    //     UpdateStageButtons();
    // }
    void Start()
    {
        // ✅ 一時的にデバッグ用リセットを実行（本番ではコメントアウト）
            // ResetStageUnlockData();

        int unlockedStage = PlayerPrefs.GetInt("UnlockedStageCount", 1);
        int justUnlocked = PlayerPrefs.GetInt("JustUnlocked", 0);

        // Debug.Log($"🛠 Start()実行: UnlockedStage = {unlockedStage}, JustUnlocked = {justUnlocked}");

        if (justUnlocked >= 2 && justUnlocked <= stageButtons.Length)
        {
            int fadeIndex = justUnlocked - 1;
            Debug.Log($"🎬 フェード演出の対象: Stage {fadeIndex + 1}");

            // ✅ 2秒待ってからフェードを開始
            StartCoroutine(DelayedFadeIn(fadeIndex, 0.7f));
        }
        else
        {
            // Debug.Log("🔒 フェード演出なし（JustUnlocked=0 または範囲外）");
        }

        PlayerPrefs.SetInt("JustUnlocked", 0);
        PlayerPrefs.Save();

        UpdateStageButtons();
    }

    private IEnumerator DelayedFadeIn(int stageIndex, float delay)
    {
        Debug.Log($"⏱ {delay}秒後に FadeInStage を開始予定：Stage {stageIndex + 1}");
        yield return new WaitForSeconds(delay);

        yield return StartCoroutine(FadeInStage(stageIndex));
    }


    private void UpdateStageButtons()
    {
        int unlockedStage = PlayerPrefs.GetInt("UnlockedStageCount", 1);

        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool isUnlocked = (i < unlockedStage);
            stageButtons[i].SetActive(isUnlocked);
            darkOverlays[i].gameObject.SetActive(!isUnlocked);

            if (!isUnlocked)
                darkOverlays[i].color = new Color(0f, 0f, 0f, 1f); // ✅ しっかり黒く
        }
    }

    public void OnStageCleared(int clearedStageIndex)
    {
        Debug.Log($"[OnStageCleared] index={clearedStageIndex}, time={Time.time}, scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

        UnlockNextStage(clearedStageIndex);
        StartCoroutine(FadeInStage(clearedStageIndex));
    }


    public void UnlockNextStage(int currentStage)
    {
        int unlocked = PlayerPrefs.GetInt("UnlockedStageCount", 1);
         Debug.Log($"[UnlockNextStage] arg(currentStage)={currentStage}, unlocked(before)={unlocked}");
        if (currentStage >= unlocked)
        {
            PlayerPrefs.SetInt("UnlockedStageCount", currentStage + 1);
            PlayerPrefs.Save();
        }
        UpdateStageButtons(); // ✅ 必ずUI反映
    }

    // public IEnumerator FadeInStage(int stageIndex)
    // {
    //     Debug.Log($"🧪 FadeInStage呼び出し: stageIndex = {stageIndex}");
    //     if (stageIndex >= darkOverlays.Length || stageIndex >= stageButtons.Length)
    //     {
    //         Debug.LogWarning($"❌ フェード中断: Index {stageIndex} が範囲外");
    //         yield break;
    //     }

    //     Image overlay = darkOverlays[stageIndex];
    //     GameObject stageButtonObj = stageButtons[stageIndex];

    //     // CanvasGroup を取得または追加
    //     CanvasGroup canvasGroup = stageButtonObj.GetComponent<CanvasGroup>();
    //     if (canvasGroup == null)
    //         canvasGroup = stageButtonObj.AddComponent<CanvasGroup>();

    //     // 初期状態設定
    //     overlay.gameObject.SetActive(true);
    //     overlay.color = new Color(0f, 0f, 0f, 1f);

    //     stageButtonObj.SetActive(true);
    //     canvasGroup.alpha = 0f;

    //     float duration = 2f;
    //     float time = 0f;

    //     // === Overlay フェードアウト ===
    //     Debug.Log($"🔓 Overlay フェード開始：Stage {stageIndex}");
    //     while (time < duration)
    //     {
    //         time += Time.deltaTime;
    //         float t = time / duration;
    //         overlay.color = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, t));
    //         yield return null;
    //     }
    //     overlay.gameObject.SetActive(false);
    //     Debug.Log($"🌓 Overlay フェード完了：Stage {stageIndex}");

    //     // === StageButton フェードイン ===
    //     time = 0f;
    //     Debug.Log($"✨ StageButton フェード開始：Stage {stageIndex}");
    //     while (time < duration)
    //     {
    //         time += Time.deltaTime;
    //         float t = time / duration;
    //         canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
    //         yield return null;
    //     }
    //     canvasGroup.alpha = 1f;
    //     Debug.Log($"🌕 StageButton フェード完了：Stage {stageIndex}");
    // }

    public IEnumerator FadeInStage(int stageIndex)
    {
        Debug.Log($"🧪 FadeInStage呼び出し: stageIndex = {stageIndex}");
        if (stageIndex >= darkOverlays.Length || stageIndex >= stageButtons.Length)
        {
            Debug.LogWarning($"❌ フェード中断: Index {stageIndex} が範囲外");
            yield break;
        }

        Image overlay = darkOverlays[stageIndex];
        GameObject stageButtonObj = stageButtons[stageIndex];

        // CanvasGroup を取得または追加
        CanvasGroup canvasGroup = stageButtonObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = stageButtonObj.AddComponent<CanvasGroup>();

        // ✅ 初期化：Overlayは真っ黒、ボタン非表示
        overlay.gameObject.SetActive(true);
        overlay.color = new Color(0f, 0f, 0f, 1f);
        stageButtonObj.SetActive(false);  // 一旦隠しておく

        // === ① Overlayフェードアウト：3秒 ===
        float overlayDuration = 3f;
        float time = 0f;

        Debug.Log($"🔓 Overlay フェード開始（3秒）：Stage {stageIndex + 1}");
        while (time < overlayDuration)
        {
            time += Time.deltaTime;
            float t = time / overlayDuration;
            overlay.color = new Color(0f, 0f, 0f, Mathf.Lerp(1f, 0f, t));
            yield return null;
        }

        overlay.color = new Color(0f, 0f, 0f, 0f);
        overlay.gameObject.SetActive(false);
        Debug.Log($"🌓 Overlay フェード完了：Stage {stageIndex + 1}");

        // === ② StageButton フェードイン：2秒 ===
        stageButtonObj.SetActive(true);
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        float buttonDuration = 2f;
        time = 0f;

        Debug.Log($"✨ StageButton フェード開始（2秒）：Stage {stageIndex + 1}");
        while (time < buttonDuration)
        {
            time += Time.deltaTime;
            float t = time / buttonDuration;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        Debug.Log($"🌕 StageButton フェード完了：Stage {stageIndex + 1}");
    }


    public void ResetStageUnlockData()
    {
        PlayerPrefs.DeleteKey("UnlockedStageCount");
        PlayerPrefs.DeleteKey("JustUnlocked");
        PlayerPrefs.Save();

        Debug.Log("🔁 ステージ解放データをリセットしました！");
    }

}

// using UnityEngine;
// using UnityEngine.UI;
// using System.Collections;

// public class StageUnlockManager : MonoBehaviour
// {
//     public GameObject[] stageButtons;      // ステージごとのボタン
//     public Image[] darkOverlays;           // 黒フェード用オーバーレイ（Image）
//     public float fadeDuration = 3f;        // フェード時間（Overlay用）
//     public float buttonFadeDuration = 2f;  // ボタンのフェードイン時間

//     void Start()
//     {
//         // ✅ 一時的にデバッグ用リセットを実行（本番ではコメントアウト）
//         ResetStageUnlockData();

//         int unlockedStage = PlayerPrefs.GetInt("UnlockedStageCount", 1);
//         int justUnlocked = PlayerPrefs.GetInt("JustUnlocked", 0);

//         for (int i = 0; i < stageButtons.Length; i++)
//         {
//             bool isUnlocked = (i + 1) <= unlockedStage;

//             stageButtons[i].SetActive(isUnlocked);
//             darkOverlays[i].gameObject.SetActive(true); // 最初はすべて黒表示
//             darkOverlays[i].color = new Color(0, 0, 0, isUnlocked ? 0f : 1f); // すでに解放済みは透明
//         }

//         if (justUnlocked > 0 && justUnlocked <= stageButtons.Length)
//         {
//             StartCoroutine(FadeInStage(justUnlocked - 1)); // インデックスに変換
//             PlayerPrefs.SetInt("JustUnlocked", 0); // ✅ リセット忘れずに
//         }
//     }

//     IEnumerator FadeInStage(int index)
//     {
//         Image overlay = darkOverlays[index];
//         GameObject stageButton = stageButtons[index];

//         // 初期状態：Overlayは黒く、ボタンは非表示
//         overlay.gameObject.SetActive(true);
//         overlay.color = new Color(0f, 0f, 0f, 1f);
//         stageButton.SetActive(false);

//         yield return new WaitForSeconds(0.5f); // 少し間を空けてもOK

//         float elapsed = 0f;

//         while (elapsed < fadeDuration)
//         {
//             float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
//             overlay.color = new Color(0f, 0f, 0f, alpha);
//             elapsed += Time.deltaTime;
//             yield return null;
//         }

//         overlay.color = new Color(0f, 0f, 0f, 0f); // 最終的に透明
//         overlay.gameObject.SetActive(false);

//         // その後にボタンをフェードイン表示
//         stageButton.SetActive(true);
//         CanvasGroup cg = stageButton.GetComponent<CanvasGroup>();
//         if (cg == null) cg = stageButton.AddComponent<CanvasGroup>();
//         cg.alpha = 0f;

//         elapsed = 0f;
//         while (elapsed < buttonFadeDuration)
//         {
//             cg.alpha = Mathf.Lerp(0f, 1f, elapsed / buttonFadeDuration);
//             elapsed += Time.deltaTime;
//             yield return null;
//         }

//         cg.alpha = 1f;
//     }

//     public void ResetStageUnlockData()
//     {
//         PlayerPrefs.DeleteKey("UnlockedStageCount");
//         PlayerPrefs.DeleteKey("JustUnlocked");
//         PlayerPrefs.Save();

//         Debug.Log("🔁 ステージ解放データをリセットしました！");
//     }
// }


