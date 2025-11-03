using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class RankingEntry
{
    public string name;
    public int score;
    public bool isPlayer; // ★自分フラグ

    public RankingEntry(string name, int score, bool isPlayer = false)
    {
        this.name = name;
        this.score = score;
        this.isPlayer = isPlayer;
    }
}

public class FakeRankingManager : MonoBehaviour
{
    [Header("ハッチング用パネル（Yだけ合わせる）")]
    public RectTransform hatchingPanel;

    private Canvas parentCanvas; // 座標変換用

    [Header("順位の表示欄（10個）")]
    public List<TextMeshProUGUI> rankTexts;

    [Header("ランキングパネル本体")]
    public GameObject rankingPanel;

    [Header("名前の表示欄（10個）")]
    public List<TextMeshProUGUI> nameTexts;

    [Header("スコアの表示欄（10個）")]
    public List<TextMeshProUGUI> scoreTexts;

    // ★行コンテナ（任意）。未設定なら nameText の親を行として使う
    [Header("各行のRect（任意。未設定ならnameの親を使用）")]
    public List<RectTransform> rowRects;

    [Tooltip("パネルをテキストの上に重ねる（true）/下に敷く（false）")]
    public bool hatchingOnTop = true;


    private List<RankingEntry> finalRanking = new List<RankingEntry>();

    private List<RankingEntry> baseRanking = new List<RankingEntry>()
    {
        new RankingEntry("モサムリシタ伯爵", 999999),
        new RankingEntry("ニオシーカ星人", 99999),
        new RankingEntry("零ノヴァ", 50000),
        new RankingEntry("アカシレコード", 9999),
        new RankingEntry("GOD-VALLEY.S", 5000),
        new RankingEntry("BLOッく-MEン", 2000),
        new RankingEntry("ポニョるん", 500),
    };

    void Awake()
    {
        parentCanvas = GetComponentInParent<Canvas>();
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(false);
        }
    }

    // void Start()
    // {
    //     int playerHighScore = ScoreManager.Instance.GetHighScore();
    //     GenerateRanking(playerHighScore);
    //     DisplayRanking();
    // }
    // public void RefreshRanking()
    // {
    //     // GameSceneのScoreManagerが無くてもOK
    //     int playerHighScore = PlayerPrefs.GetInt("HighScore", 0);

    //     GenerateRanking(playerHighScore);
    //     DisplayRanking();
    // }

    public void RefreshRanking()
    {
        // ScoreManager の「全ステージ中の最高スコア」を取得
        int playerHighScore = 0;
        // ScoreManagerのstaticを優先
        playerHighScore = ScoreManager.GetGlobalHighScore();

        // 念のためフォールバック（古いキーや未保存対策）
        if (playerHighScore == 0)
        {
            playerHighScore = PlayerPrefs.GetInt("GlobalHighScore",
                               PlayerPrefs.GetInt("HighScore", 0));
        }

        GenerateRanking(playerHighScore);
        DisplayRanking();
    }


    public void GenerateRanking(int playerScore)
    {
        finalRanking = new List<RankingEntry>(baseRanking);

        // ★自分を追加（isPlayer=true）
        finalRanking.Add(new RankingEntry("あなた", playerScore, true));
        // RankingEntry playerEntry = new RankingEntry("あなた", playerScore);
        // finalRanking.Add(playerEntry);

        finalRanking.Add(new RankingEntry("？？？", 100));
        finalRanking.Add(new RankingEntry("システムAI", 50));

        finalRanking.Sort((a, b) => b.score.CompareTo(a.score));
        finalRanking = finalRanking.GetRange(0, Mathf.Min(10, finalRanking.Count));
    }

    public void DisplayRanking()
    {
        int myIndex = -1;

        // for (int i = 0; i < finalRanking.Count; i++)
        // {
        //     // 🔢 ランク表示
        //     if (i < rankTexts.Count)
        //         rankTexts[i].text = $"{i + 1}.";

        //     if (i < nameTexts.Count)
        //         nameTexts[i].text = $"/*{i + 1}. */{finalRanking[i].name}";

        //     if (i < scoreTexts.Count)
        //         scoreTexts[i].text = ToZenkakuNumber(finalRanking[i].score);
        // }
        for (int i = 0; i < finalRanking.Count; i++)
        {
            // 🔢 ランク表示（全角）
            if (i < rankTexts.Count)
                rankTexts[i].text = $"{ToZenkakuNumber(i + 1)}.";

            // 📝 名前のみ（数字なし）
            if (i < nameTexts.Count)
                nameTexts[i].text = finalRanking[i].name;

            // 💯 スコア（全角）
            if (i < scoreTexts.Count)
                scoreTexts[i].text = ToZenkakuNumber(finalRanking[i].score);

            if (finalRanking[i].isPlayer) myIndex = i;
        }

        // 余った欄は空白に
        for (int i = finalRanking.Count; i < nameTexts.Count; i++)
        {
            rankTexts[i].text = "";
            nameTexts[i].text = "";
            scoreTexts[i].text = "";
        }
        // // ★ハッチングを自分の行へ
        // if (myIndex >= 0) StartCoroutine(MoveHatchingNextFrame(myIndex));
        // else if (hatchingPanel) hatchingPanel.gameObject.SetActive(false);
        // ★ “あなた”の行のYへハッチングを移動（X/幅/高さは触らない）
        if (myIndex >= 0 && hatchingPanel != null)
            StartCoroutine(SnapHatchingYToName(myIndex));
        else if (hatchingPanel != null)
            hatchingPanel.gameObject.SetActive(false);
    }

    private string ToZenkakuNumber(int number)
    {
        string half = number.ToString();
        string full = "";
        foreach (char c in half)
        {
            if (char.IsDigit(c)) full += (char)(c + 0xFEE0);
            else full += c;
        }
        return full;
    }

    public void OpenRankingPanel()
    {
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(true);
            RefreshRanking(); // ← 表示時に更新！
        }
    }

    public void CloseRankingPanel()
    {
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(false);
        }
    }
    // ▼ レイアウト確定後に動かす（ContentSizeFitter等のため1フレーム待つ）
    private IEnumerator MoveHatchingNextFrame(int rowIndex)
    {
        yield return null; // 1フレーム待機
        MoveHatchingToRow(rowIndex);
    }

    private void MoveHatchingToRow(int rowIndex)
    {
        if (hatchingPanel == null) return;

        RectTransform row = GetRowRect(rowIndex);
        if (row == null)
        {
            hatchingPanel.gameObject.SetActive(false);
            return;
        }

        // 親をその行へ
        hatchingPanel.SetParent(row, false);
        hatchingPanel.localScale = Vector3.one;

        // 行全体にフィット（Stretch）
        hatchingPanel.anchorMin = Vector2.zero;
        hatchingPanel.anchorMax = Vector2.one;
        hatchingPanel.pivot = new Vector2(0.5f, 0.5f);
        hatchingPanel.offsetMin = Vector2.zero;
        hatchingPanel.offsetMax = Vector2.zero;

        // Z順（上に重ねる/下に敷く）
        if (hatchingOnTop) hatchingPanel.SetAsLastSibling();
        else hatchingPanel.SetAsFirstSibling();

        hatchingPanel.gameObject.SetActive(true);
    }

    // 行Rectの取得：rowRectsが未設定なら nameText の親を使う
    private RectTransform GetRowRect(int index)
    {
        if (rowRects != null && index < rowRects.Count && rowRects[index] != null)
            return rowRects[index];

        if (nameTexts != null && index < nameTexts.Count && nameTexts[index] != null)
        {
            var parent = nameTexts[index].transform.parent as RectTransform;
            return parent != null ? parent : nameTexts[index].transform as RectTransform;
        }
        return null;
    }
    private System.Collections.IEnumerator SnapHatchingYToName(int index)
    {
        // レイアウトの確定を待つ（ContentSizeFitter/AutoLayout対策）
        yield return new WaitForEndOfFrame();

        if (index < 0 || index >= nameTexts.Count) yield break;
        if (nameTexts[index] == null || hatchingPanel == null) yield break;

        RectTransform targetRT = nameTexts[index].rectTransform;
        RectTransform parentRT = hatchingPanel.parent as RectTransform;
        if (parentRT == null) yield break;

        Camera cam = parentCanvas ? parentCanvas.worldCamera : null;

        // “あなた”テキストの中心ワールド座標 → ハッチングの親ローカル座標へ変換
        Vector3 worldCenter = targetRT.TransformPoint(targetRT.rect.center);
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
        Vector2 localInParent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRT, screen, cam, out localInParent);

        // ★Yだけ合わせる（X/幅/高さは現状維持）
        Vector2 pos = hatchingPanel.anchoredPosition;
        pos.y = localInParent.y;
        hatchingPanel.anchoredPosition = pos;

        hatchingPanel.gameObject.SetActive(true);
    }

}
