using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

[DisallowMultipleComponent]
public class LoadingOverlay : MonoBehaviour
{
    // 追加パラメータ
    [Header("Progress Animation")]
    public float progressAnimSpeed = 0.6f;   // 1秒あたりの見た目進捗（0→1）
    float _visibleProgress = 0f;             // 画面に見せる進捗（ゆっくり）
    float _showStartTime = 0f;


    public static LoadingOverlay Instance;          // 同シーンに1個でOK

    [Header("Refs")]
    public CanvasGroup group;                       // ← 透過＆ブロック制御
    public RectTransform spinner;                   // ← くるくる回すImage等（任意）
    public Slider progressBar;                      // ← 任意（無くてもOK）
    public TextMeshProUGUI message;                 // ← 任意

    [Header("Timing")]
    public float fadeIn = 0.12f;
    public float fadeOut = 0.10f;

    AsyncOperation _op;
    Coroutine _coSpin, _coFade, _coProgress;

    void Awake()
    {
        Instance = this;
        if (!group) group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        gameObject.SetActive(false);               // 初期は隠す
    }

    // public void Show(AsyncOperation op = null, string msg = "ロードチュウ...")
    // {
    //     _op = op;
    //     if (message) message.text = msg;

    //     gameObject.SetActive(true);
    //     // 扉の下に置く：SplitTop/Bottom は Play() で SetAsLastSibling される想定
    //     transform.SetSiblingIndex(Mathf.Max(0, transform.parent.childCount - 3)); // Contentの上、扉の下あたり

    //     group.blocksRaycasts = true;               // 入力をブロック
    //     group.interactable = false;

    //     // フェードイン
    //     if (_coFade != null) StopCoroutine(_coFade);
    //     _coFade = StartCoroutine(Fade(1f, fadeIn));

    //     // スピナー
    //     if (spinner)
    //     {
    //         if (_coSpin != null) StopCoroutine(_coSpin);
    //         _coSpin = StartCoroutine(Spin());
    //     }

    //     // 進捗
    //     if (progressBar)
    //     {
    //         if (_coProgress != null) StopCoroutine(_coProgress);
    //         _coProgress = StartCoroutine(UpdateProgress());
    //     }
    // }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        if (_coFade != null) StopCoroutine(_coFade);
        _coFade = StartCoroutine(FadeOutAndDeactivate());
    }

    IEnumerator Fade(float target, float dur)
    {
        float s = group.alpha, t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.0001f, dur);
            group.alpha = Mathf.Lerp(s, target, t);
            yield return null;
        }
        group.alpha = target;
    }

    IEnumerator FadeOutAndDeactivate()
    {
        yield return Fade(0f, fadeOut);
        group.blocksRaycasts = false;
        _op = null;
        gameObject.SetActive(false);
    }

    IEnumerator Spin()
    {
        while (true)
        {
            spinner.Rotate(0, 0, -360f * Time.unscaledDeltaTime);
            yield return null;
        }
    }

    IEnumerator UpdateProgress()
    {
        progressBar.minValue = 0f; progressBar.maxValue = 1f;
        while (true)
        {
            float p = 0.1f;
            if (_op != null)
            {
                // AsyncOperation.progress は 0〜0.9 まで。0.9 を 1.0 に正規化
                p = Mathf.Clamp01(_op.progress / 0.9f);
            }
            progressBar.value = Mathf.Lerp(progressBar.value, p, 0.25f); // ならし
            yield return null;
        }
    }
    void SetupSliderDefaults()
    {
        if (!progressBar) return;
        progressBar.minValue = 0f;
        progressBar.maxValue = 1f;
        progressBar.wholeNumbers = false;
        progressBar.value = 0f;                                   // ★必ず0から
        progressBar.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        // 入力は受けない
        var nav = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        progressBar.navigation = nav;
        progressBar.interactable = false;
    }

    public void Show(AsyncOperation op = null, string msg = "ロードチュウ…")
    {
        _op = op;
        if (message) message.text = msg;

        gameObject.SetActive(true);
        group.blocksRaycasts = true;
        group.interactable = false;

        _visibleProgress = 0f;               // ★見た目進捗を初期化
        _showStartTime = Time.unscaledTime;
        SetupSliderDefaults();

        if (_coFade != null) StopCoroutine(_coFade);
        _coFade = StartCoroutine(Fade(1f, fadeIn));

        if (spinner)
        {
            if (_coSpin != null) StopCoroutine(_coSpin);
            _coSpin = StartCoroutine(Spin());
        }

        if (progressBar)
        {
            if (_coProgress != null) StopCoroutine(_coProgress);
            _coProgress = StartCoroutine(UpdateProgressSmooth());
        }
    }

    IEnumerator UpdateProgressSmooth()
    {
        while (true)
        {
            float target = 0f;
            if (_op != null)
            {
                // AsyncOperation.progress は 0〜0.9 なので 1.0 に正規化
                target = Mathf.Clamp01(_op.progress / 0.9f);
            }

            // 見た目は一定速度で target に近づける
            _visibleProgress = Mathf.MoveTowards(
                _visibleProgress, target,
                progressAnimSpeed * Time.unscaledDeltaTime
            );

            progressBar.value = _visibleProgress;
            yield return null;
        }
    }

    // （任意）切替直前に100%まで埋めたい時に使う
    public IEnumerator CompleteToOne(float speed = 2.0f)
    {
        if (!progressBar) yield break;
        while (_visibleProgress < 0.999f)
        {
            _visibleProgress = Mathf.MoveTowards(_visibleProgress, 1f, speed * Time.unscaledDeltaTime);
            progressBar.value = _visibleProgress;
            yield return null;
        }
        progressBar.value = 1f;
    }
}
