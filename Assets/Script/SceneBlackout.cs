using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneBlackout : MonoBehaviour
{
    static SceneBlackout _instance;
    Image _img;

    public static void Show()
    {
        if (_instance == null) Create();
        _instance.gameObject.SetActive(true);
        _instance._img.color = new Color(0, 0, 0, 1); // 完全黒
    }

    public static void HideNextFrame()
    {
        if (_instance == null) return;
        _instance.StartCoroutine(_instance.CoHideNextFrame());
    }

    static void Create()
    {
        var go = new GameObject("__SceneBlackout");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue; // 最前面

        var cg = go.AddComponent<CanvasGroup>();
        var imgGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(go.transform, false);

        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        var img = imgGo.GetComponent<Image>();
        img.color = new Color(0, 0, 0, 1);
        img.raycastTarget = true; // 入力ブロック

        _instance = go.AddComponent<SceneBlackout>();
        _instance._img = img;
        go.SetActive(false);
    }

    System.Collections.IEnumerator CoHideNextFrame()
    {
        // 新シーン描画1フレーム待ってから外す
        yield return null;
        gameObject.SetActive(false);
    }
}
