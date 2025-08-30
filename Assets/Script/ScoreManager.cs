using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    // ====== UI ======
    public TextMeshProUGUI highScoreText;
    public TextMeshProUGUI highLineText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI lineText;

    // ====== ランタイム値（現在ステージ内） ======
    private int score = 0;
    private int linesCleared = 0;

    // ====== ステージ情報 ======
    public int StageIndex { get; private set; } = 1; // 1～9
    public int Multiplier { get; private set; } = 1; // スコア倍率（基本は StageIndex と同じ）

    // ====== ステージ別ハイ記録（現在ステージに対して） ======
    private int stageHighScore = 0;
    private int stageHighLines = 0;

    // ====== 全ステージのグローバル・ハイスコア（ランキングに使用） ======
    private const string GLOBAL_HIGH_SCORE_KEY = "GlobalHighScore";
    private const string GLOBAL_HIGH_SCORE_STAGE_KEY = "GlobalHighScoreStage";

    // ====== PlayerPrefs キー生成 ======
    private static string StageScoreKey(int stageIndex) => $"HighScore_S{stageIndex}";
    private static string StageLineKey(int stageIndex) => $"HighLine_S{stageIndex}";

    private string CurrentStageScoreKey => StageScoreKey(StageIndex);
    private string CurrentStageLineKey => StageLineKey(StageIndex);

    // --------------------------------------------------

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        InitStageInfoFromSelectors();
        LoadStageHighs();
        UpdateUI();
    }

    /// <summary>
    /// StageSelectManager → GameData.selectedStage → selectedStageIndex の順で
    /// ステージ番号を解決。倍率は基本「ステージ番号＝倍率」。
    /// </summary>
    private void InitStageInfoFromSelectors()
    {
        // 1) GameData.selectedStage（StageSelectManager.OnClickStartButton で設定される）
        if (GameData.selectedStage != null)
        {
            StageIndex = Mathf.Max(1, GameData.selectedStage.stageNumber);
            Multiplier = Mathf.Max(1, StageIndex); // 必要があればここで別倍率に差し替え可
            return;
        }

        // 2) フォールバック：StageSelectManager の static 値
        StageIndex = Mathf.Max(1, StageSelectManager.selectedStageIndex);
        Multiplier = Mathf.Max(1, StageIndex);
    }

    private void LoadStageHighs()
    {
        stageHighScore = PlayerPrefs.GetInt(CurrentStageScoreKey, 0);
        stageHighLines = PlayerPrefs.GetInt(CurrentStageLineKey, 0);
    }

    private void SaveStageHighs()
    {
        PlayerPrefs.SetInt(CurrentStageScoreKey, stageHighScore);
        PlayerPrefs.SetInt(CurrentStageLineKey, stageHighLines);
        PlayerPrefs.Save();
    }

    // --------------------------------------------------
    // ▼▼▼ ここからゲーム側が呼ぶ API ▼▼▼

    /// <summary>ブロック投入時：+10 × 倍率</summary>
    public void AddBlockSpawnScore()
    {
        AddScoreInternal(10 * Multiplier);
    }

    /// <summary>ライン消去時：+100 × 行数 × 倍率</summary>
    public void AddLinesScore(int clearedCount)
    {
        if (clearedCount <= 0) return;

        linesCleared += clearedCount;
        AddScoreInternal(100 * clearedCount * Multiplier);

        // ステージ別ハイ・ライン更新
        if (linesCleared > stageHighLines)
        {
            stageHighLines = linesCleared;
            PlayerPrefs.SetInt(CurrentStageLineKey, stageHighLines);
            PlayerPrefs.Save();
        }

        UpdateUI();
    }

    /// <summary>
    /// 任意の素点 or 倍率付きで加点したいときに使用。
    /// treatAsRaw=false の場合、(amount × 倍率)で加算。
    /// </summary>
    public void AddScore(int amount, bool treatAsRaw = true)
    {
        int delta = treatAsRaw ? amount : amount * Multiplier;
        AddScoreInternal(delta);
    }

    public void ResetScore()
    {
        score = 0;
        linesCleared = 0;
        UpdateUI();
    }

    // 取得系
    public int GetStageHighScore() => stageHighScore;
    public int GetStageHighLines() => stageHighLines;
    public int GetCurrentScore() => score;
    public int GetCurrentLines() => linesCleared;
    public int GetStageIndex() => StageIndex;
    public int GetMultiplier() => Multiplier;

    // ランキング用（全ステージの最高スコアのみを掲示）
    public static int GetGlobalHighScore() => PlayerPrefs.GetInt(GLOBAL_HIGH_SCORE_KEY, 0);
    public static int GetGlobalHighScoreStage() => PlayerPrefs.GetInt(GLOBAL_HIGH_SCORE_STAGE_KEY, 0);

    // 任意ステージのハイ記録取得（ランキング画面などで使用可）
    public static int GetStageHighScoreOf(int stageIndex) => PlayerPrefs.GetInt(StageScoreKey(stageIndex), 0);
    public static int GetStageHighLinesOf(int stageIndex) => PlayerPrefs.GetInt(StageLineKey(stageIndex), 0);

    // ▲▲▲ ここまでゲーム側が呼ぶ API ▲▲▲
    // --------------------------------------------------

    private void AddScoreInternal(int amount)
    {
        score += amount;

        // ステージ別ハイスコア更新
        if (score > stageHighScore)
        {
            stageHighScore = score;
            PlayerPrefs.SetInt(CurrentStageScoreKey, stageHighScore);

            // グローバル・ハイスコア更新
            int global = PlayerPrefs.GetInt(GLOBAL_HIGH_SCORE_KEY, 0);
            if (stageHighScore > global)
            {
                PlayerPrefs.SetInt(GLOBAL_HIGH_SCORE_KEY, stageHighScore);
                PlayerPrefs.SetInt(GLOBAL_HIGH_SCORE_STAGE_KEY, StageIndex);
            }
            PlayerPrefs.Save();
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (scoreText != null) scoreText.text = $"スコア: {ToZenkakuNumber(score)}";
        if (lineText != null) lineText.text = $"ライン: {ToZenkakuNumber(linesCleared)}";
        if (highScoreText != null) highScoreText.text = $"ハイスコア: {ToZenkakuNumber(stageHighScore)}";
        if (highLineText != null) highLineText.text = $"ハイライン: {ToZenkakuNumber(stageHighLines)}";
    }

    private string ToZenkakuNumber(int number)
    {
        string half = number.ToString();
        string full = "";
        foreach (char c in half) full += char.IsDigit(c) ? (char)(c + 0xFEE0) : c;
        return full;
    }
}


// using UnityEngine;
// using UnityEngine.UI;
// using TMPro; // ← これを追加


// public class ScoreManager : MonoBehaviour
// {
//     public static ScoreManager Instance;


//     private int highScore = 0;
//     private int highLines = 0;

//     const string HighScoreKey = "HighScore";
//     const string HighLineKey = "HighLine";
//     public TextMeshProUGUI highScoreText;
//     public TextMeshProUGUI highLineText;
//     public TextMeshProUGUI scoreText;
//     public TextMeshProUGUI lineText;

//     private int score = 0;
//     private int linesCleared = 0;

//     void Awake()
//     {
//         if (Instance == null) Instance = this;
//         else Destroy(gameObject);
//     }

//     void Start()
//     {
//         // 保存された値を読み込む
//         highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
//         highLines = PlayerPrefs.GetInt(HighLineKey, 0);

//         UpdateUI();
//     }

//     public void AddScore(int amount)
//     {
//         score += amount;
//         if (score > highScore)
//         {
//             highScore = score;
//             PlayerPrefs.SetInt(HighScoreKey, highScore);
//         }
//         UpdateUI();
//     }

//     public void AddLine(int count)
//     {
//         linesCleared += count;
//         score += 100 * count;
//         if (linesCleared > highLines)
//         {
//             highLines = linesCleared;
//             PlayerPrefs.SetInt(HighLineKey, highLines);
//         }
//         UpdateUI();
//     }

//     void UpdateUI()
//     {
//         // //半角数字の時
//         // if (scoreText != null) scoreText.text = $"スコア: {score}";
//         // if (lineText != null) lineText.text = $"ライン: {linesCleared}";

//         //全角数字の時
//         if (scoreText != null)
//             scoreText.text = $"スコア: {ToZenkakuNumber(score)}";

//         if (lineText != null)
//             lineText.text = $"ライン: {ToZenkakuNumber(linesCleared)}";

//         if (highScoreText != null)
//             highScoreText.text = $"ハイスコア: {ToZenkakuNumber(highScore)}";

//         if (highLineText != null)
//             highLineText.text = $"ハイライン: {ToZenkakuNumber(highLines)}";

//     }

//     string ToZenkakuNumber(int number)
//     {
//         string half = number.ToString();
//         string full = "";
//         foreach (char c in half)
//         {
//             if (char.IsDigit(c))
//             {
//                 // '0' → '０' に変換（Unicodeで +0xFEE0）
//                 full += (char)(c + 0xFEE0);
//             }
//             else
//             {
//                 full += c;
//             }
//         }
//         return full;
//     }

//     public void ResetScore()
//     {
//         score = 0;
//         linesCleared = 0;
//         UpdateUI();
//     }


//     public int GetHighScore()
//     {
//         return highScore;
//     }
// }
