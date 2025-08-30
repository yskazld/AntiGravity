using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections;

[DisallowMultipleComponent]
public class SplitConfirmPanel : MonoBehaviour
{
    // ── Refs ────────────────────────────────────────────────
    [Header("Refs")]
    public RectTransform confirmPanel;   // ← 自分(ConfirmPanel)
    public RectTransform splitTop;       // ← SplitTop
    public RectTransform splitBottom;    // ← SplitBottom
    public CanvasGroup canvasGroup;      // ← 無ければ自動で付与

    // 実行時に取得するキャッシュ
    private Image _topImg;
    private Image _botImg;

    // ── Timing / Easing ─────────────────────────────────────
    [Header("Timing")]
    public float delayBefore = 0.05f;    // クリック～動き出しの小さな間
    public float duration = 2f;    // 割れていく時間

    [Header("Easing")]
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    // ── Event ───────────────────────────────────────────────
    [Header("After")]
    public UnityEvent onCompleted;       // 終了後にゲーム開始などを呼ぶ

    private bool _running = false;
    public CanvasGroup contentGroup;   // ← Content に付ける（なければ自動で付与してもOK）



    // ── Unity Lifecycle ─────────────────────────────────────
    void Reset()
    {
        confirmPanel = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
    }

    void Awake()
    {
        // 参照の自動補完
        if (!confirmPanel) confirmPanel = GetComponent<RectTransform>();
        if (!canvasGroup) canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();

        if (!splitTop) splitTop = transform.Find("SplitTop") as RectTransform;
        if (!splitBottom) splitBottom = transform.Find("SplitBottom") as RectTransform;

        // 画像とレイキャスト設定
        _topImg = splitTop ? splitTop.GetComponent<Image>() : null;
        _botImg = splitBottom ? splitBottom.GetComponent<Image>() : null;

        if (_topImg) _topImg.raycastTarget = false;   // クリックを邪魔しない
        if (_botImg) _botImg.raycastTarget = false;

        // アンカーを理想形に
        SetupAnchors();

        // Content の CanvasGroup を確保
        var content = transform.Find("Content") as RectTransform;
        if (content)
            contentGroup = content.GetComponent<CanvasGroup>() ?? content.gameObject.AddComponent<CanvasGroup>();


        // 初期状態は扉を非表示（Start ボタンを押せるように）
        if (splitTop) splitTop.gameObject.SetActive(false);
        if (splitBottom) splitBottom.gameObject.SetActive(false);
    }

    // ── Setup ───────────────────────────────────────────────
    void SetupAnchors()
    {
        if (splitTop)
        {
            splitTop.anchorMin = new Vector2(0f, 0.5f);
            splitTop.anchorMax = new Vector2(1f, 1f);
            splitTop.offsetMin = Vector2.zero;
            splitTop.offsetMax = Vector2.zero;
        }

        if (splitBottom)
        {
            splitBottom.anchorMin = new Vector2(0f, 0f);
            splitBottom.anchorMax = new Vector2(1f, 0.5f);
            splitBottom.offsetMin = Vector2.zero;
            splitBottom.offsetMax = Vector2.zero;
        }
    }

    // ── API ─────────────────────────────────────────────────
    // public void Play()
    // {
    //     if (_running) return;

    //     // 扉を表示して最前面へ、位置は中央にリセット
    //     if (splitTop)
    //     {
    //         splitTop.gameObject.SetActive(true);
    //         splitTop.SetAsLastSibling();
    //         splitTop.anchoredPosition = Vector2.zero;
    //     }
    //     if (splitBottom)
    //     {
    //         splitBottom.gameObject.SetActive(true);
    //         splitBottom.SetAsLastSibling();
    //         splitBottom.anchoredPosition = Vector2.zero;
    //     }

    //     StartCoroutine(CoPlay());
    // }
    public void Play()
    {
        if (_running) return;

        // 扉を表示して最前面へ／位置リセット
        if (splitTop) { splitTop.gameObject.SetActive(true); splitTop.SetAsLastSibling(); splitTop.anchoredPosition = Vector2.zero; }
        if (splitBottom) { splitBottom.gameObject.SetActive(true); splitBottom.SetAsLastSibling(); splitBottom.anchoredPosition = Vector2.zero; }

        // 中身はすぐ消す（見えないように）
        if (contentGroup) contentGroup.alpha = 0f;

        StartCoroutine(CoPlay());
    }

    // IEnumerator CoPlay()
    // {
    //     _running = true;

    //     // パネル配下の操作を止める（誤クリック防止）
    //     canvasGroup.interactable = false;
    //     canvasGroup.blocksRaycasts = false;

    //     if (delayBefore > 0f)
    //         yield return new WaitForSecondsRealtime(delayBefore);

    //     float height = confirmPanel ? confirmPanel.rect.height
    //                                 : (transform as RectTransform).rect.height;

    //     Vector2 topStart = splitTop ? splitTop.anchoredPosition : Vector2.zero;
    //     Vector2 botStart = splitBottom ? splitBottom.anchoredPosition : Vector2.zero;

    //     Vector2 topTarget = new Vector2(0f, height);
    //     Vector2 botTarget = new Vector2(0f, -height);

    //     float t = 0f;
    //     while (t < 1f)
    //     {
    //         t += Time.unscaledDeltaTime / duration;
    //         float k = ease.Evaluate(Mathf.Clamp01(t));

    //         if (splitTop) splitTop.anchoredPosition = Vector2.LerpUnclamped(topStart, topTarget, k);
    //         if (splitBottom) splitBottom.anchoredPosition = Vector2.LerpUnclamped(botStart, botTarget, k);

    //         // ほんのりフェード（見た目の馴染ませ）
    //         canvasGroup.alpha = 1f - k * 0.15f;

    //         yield return null;
    //     }

    //     // パネルを退場 → 完了コールバック
    //     gameObject.SetActive(false);
    //     onCompleted?.Invoke();

    //     _running = false;
    // }
    IEnumerator CoPlay()
    {
        _running = true;

        // 操作不可
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (delayBefore > 0f) yield return new WaitForSecondsRealtime(delayBefore);

        float height = confirmPanel.rect.height;
        Vector2 topTarget = new Vector2(0f, height);
        Vector2 botTarget = new Vector2(0f, -height);
        Vector2 topStart = splitTop.anchoredPosition;
        Vector2 botStart = splitBottom.anchoredPosition;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;   // ← ここを長め(例: 1.2f～1.6f)に設定
            float k = ease.Evaluate(Mathf.Clamp01(t));

            splitTop.anchoredPosition = Vector2.LerpUnclamped(topStart, topTarget, k);
            splitBottom.anchoredPosition = Vector2.LerpUnclamped(botStart, botTarget, k);

            // パネルをフェードさせない（完全に覆ってチラ見え防止）
            // canvasGroup.alpha = 1f - k * 0.15f; ← これをやめる

            yield return null;
        }

        // 扉アニメが終わったら…
        gameObject.SetActive(false);   // ← ConfirmPanelを即退場させる（重要）

        // ここでシーン切替をトリガー（OnCompleted）→ 直後にシーンが変わるので非表示化は不要
        onCompleted?.Invoke();

        // 念のため：もし同一シーンで再表示することがあるなら消す
        // gameObject.SetActive(false);

        _running = false;
    }

    // 便利：扉スプライトをまとめて差し替え（任意）
    public void SetDoorSprite(Sprite sprite, Color color)
    {
        if (splitTop)
        {
            var img = splitTop.GetComponent<Image>() ?? splitTop.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
        }
        if (splitBottom)
        {
            var img = splitBottom.GetComponent<Image>() ?? splitBottom.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
