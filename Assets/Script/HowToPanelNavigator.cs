using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HowToPanelNavigator : MonoBehaviour
{
    [Header("Root (全体の覆い: 背景Dim＋各ページの親)")]
    public GameObject root;                 // 例: HowToRoot
    public CanvasGroup rootCanvasGroup;     // フェード用（任意）

    [Header("Pages (順番にドラッグ: 1→2→3→4)")]
    public GameObject[] pages;

    [Header("Options")]
    public float fadeDuration = 0.15f;      // 開閉フェード（0で無効）

    int current = -1;

    void Awake()
    {
        if (root == null) root = gameObject;
        if (rootCanvasGroup == null) rootCanvasGroup = root.GetComponent<CanvasGroup>();
        ResetToClosedState();
    }

    // --- タイトルの「遊び方」ボタンに割り当てる ---
    public void OpenFirst() => Open(0);

    // 任意ページから開くとき用
    public void Open(int pageIndex)
    {
        if (root) root.SetActive(true);
        GoTo(pageIndex);
        if (rootCanvasGroup && fadeDuration > 0f) StartCoroutine(FadeTo(1f));
        else if (rootCanvasGroup) rootCanvasGroup.alpha = 1f;
    }

    // --- ページ内の「次へ」「戻る」に割り当て ---
    public void Next()
    {
        if (current < pages.Length - 1) GoTo(current + 1);
    }

    public void Prev()
    {
        if (current > 0) GoTo(current - 1);
    }

    // --- 最終ページの「閉じる」に割り当て ---
    public void CloseAll()
    {
        if (rootCanvasGroup && fadeDuration > 0f)
            StartCoroutine(FadeTo(0f, () => { HideAll(); if (root) root.SetActive(false); }));
        else
        {
            if (rootCanvasGroup) rootCanvasGroup.alpha = 0f;
            HideAll();
            if (root) root.SetActive(false);
        }
    }

    // 内部処理
    void GoTo(int index)
    {
        index = Mathf.Clamp(index, 0, pages.Length - 1);
        for (int i = 0; i < pages.Length; i++) if (pages[i]) pages[i].SetActive(i == index);
        current = index;
    }

    void HideAll()
    {
        foreach (var p in pages) if (p) p.SetActive(false);
    }

    void ResetToClosedState()
    {
        HideAll();
        current = -1;
        if (rootCanvasGroup) rootCanvasGroup.alpha = 0f;
        if (root) root.SetActive(false);
    }

    IEnumerator FadeTo(float target, System.Action onDone = null)
    {
        float start = rootCanvasGroup.alpha;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            rootCanvasGroup.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        rootCanvasGroup.alpha = target;
        onDone?.Invoke();
    }
}
