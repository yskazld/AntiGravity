using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class UIHoldRepeater : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    // UIHoldRepeater に追記（差分）
    [Header("Repeat Guard")]
    [SerializeField] float minHoldForRepeat = 0.15f; // これ未満の押し時間ならリピート開始しない

    private bool pressed;
    private float pressedAt;


    [Header("Events")]
    public UnityEvent onTap;     // 押した瞬間に1回
    public UnityEvent onRepeat;  // 押しっぱ中の繰り返し

    [Header("Repeat Settings")]
    public bool useAutoRepeat = true;
    public float initialDelay = 0.12f;  // 押し始め→最初の繰り返し
    public float repeatMin = 0.05f;   // 最速
    public float repeatMax = 0.12f;   // 最遅

    [Tooltip("SoftDrop倍率で間隔を短縮する（Downボタン用）")]
    public bool scaleBySoftDrop = false;

    [Tooltip("タップ時にSoftDrop倍率をバンプする（Downボタン用）")]
    public bool bumpSoftDropOnTap = false;

    private float nextAt;

    // void Update()
    // {
    //     if (!pressed) return;
    //     if (GameManager.IsPaused) return; // ポーズ中無効

    //     float interval = repeatMax;
    //     if (scaleBySoftDrop)
    //     {
    //         // BlockController側の式と完全一致
    //         interval = BlockController.GetSoftDropInterval(repeatMin, repeatMax);
    //     }

    //     if (Time.unscaledTime >= nextAt)
    //     {
    //         onRepeat?.Invoke();
    //         nextAt = Time.unscaledTime + interval;
    //     }
    // }
    void Update()
    {
        if (!pressed) return;
        if (GameManager.IsPaused) return;

        // しきい値を超えるまでリピート解禁しない
        if (Time.unscaledTime - pressedAt < minHoldForRepeat) return;

        float interval = repeatMax;
        if (scaleBySoftDrop)
            interval = BlockController.GetSoftDropInterval(repeatMin, repeatMax);

        if (Time.unscaledTime >= nextAt)
        {
            onRepeat?.Invoke();
            nextAt = Time.unscaledTime + interval;
        }
    }

    // public void OnPointerDown(PointerEventData eventData)
    // {
    //     if (GameManager.IsPaused) return;

    //     // タップ1回分
    //     onTap?.Invoke();

    //     if (bumpSoftDropOnTap)
    //     {
    //         BlockController.BumpSoftDropOnTapExternal(); // 連打倍率アップ
    //     }

    //     if (useAutoRepeat)
    //     {
    //         pressed = true;
    //         nextAt = Time.unscaledTime + initialDelay;
    //     }
    // }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (GameManager.IsPaused) return;

        onTap?.Invoke(); // まず単発

        pressed = useAutoRepeat;       // リピート候補としてマーク
        pressedAt = Time.unscaledTime; // 押し始めの時刻を記録
        nextAt = Time.unscaledTime + initialDelay;
    }

    public void OnPointerUp(PointerEventData eventData) { pressed = false; }
    public void OnPointerExit(PointerEventData eventData) { pressed = false; }


}
