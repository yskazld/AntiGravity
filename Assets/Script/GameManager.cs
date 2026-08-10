using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // ← すでに入っていれば不要！
using TMPro;
using System.Collections; // ← これが必要です！
using System;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{

    // 1) フィールド追加
    public GameObject pausePanel; // ← Inspectorに割り当て（新規パネル）

    // GameManager フィールドに追加
    private bool stageClearRecorded = false;
    private bool clearPanelShown = false;   // ステージ内で1度だけ表示するためのフラグ


    // ▼ 追加：一時停止フラグ（どこからでも読める）
    public static bool IsPaused { get; private set; } = false;
    public static event System.Action<bool> OnPauseChanged;


    // 7バッグ用
    private readonly System.Collections.Generic.Queue<int> pieceBag = new System.Collections.Generic.Queue<int>();
    private bool firstPieceSpawned = false;

    // 「I のインデックス」。0でない環境も想定して自動検出にします
    private int iPieceIndex = -1;

    // 広告出なかったかどうかのデバッグ用　▼ GameManager のフィールドに追加　
    [Header("Rewardテスト用")]
    public bool simulateRewardAdFail = false;  // ← これをInspectorでONにするだけ！
    public float simulateFailDelay = 0.5f;     // 失敗演出の待ち時間(見た目確認用)
    private bool adStarted = false;     // 「広告が開いた」を検知

    //広告出なかった時のためのメッセージ
    public GameObject luckyPopupPanel;         // ← Inspectorで割り当て
    public TextMeshProUGUI luckyPopupText;     // ← Inspectorで割り当て
    private bool rewardGranted = false; // フェイルセーフ用フラグ

    public StageData currentStageData;

    //広告時に、強制的にブロック落下させる用
    private bool isReviving = false;
    private float lastReviveTime = 0f;
    public GameObject fillerBlockPrefab; // 1マスの補完ブロック用

    //背景画像用のオブジェクト
    public Sprite[] stageBackgrounds;              // ステージごとの背景画像
    public SpriteRenderer backgroundRenderer;      // 背景表示用オブジェクトの SpriteRenderer
    //ステージクリアまであと何ラインかを表示する
    public TMP_Text lineProgressText; // ← TextMeshPro使う場合は TMP_Text に

    //ステージ９　時間制限で重力変化用　
    public TMP_Text gravityTimerText; // ← TextMeshProを使う場合は TMP_Text に変更
    private float gravityChangeInterval = 60f; // 1分（60秒）
    private float lastGravityChangeTime = 0f;

    //ブロック指定用
    public int currentStage = 1; // 例：初期値を1に

    //クリア用
    public GameObject clearPanel;
    public int clearLineTarget;
    public int clearedLines;
    public TextMeshProUGUI clearConditionText;// または TextMeshProUGUI


    //重力変化用
    public int clearedLineCount = 0; //←ClearedLineとなっているが、重力変更用の変数

    //Hold用
    public Image stockBlockImage;       // ← StockBlockPanelのImageをアサイン

    // NextBlock用
    public Image nextBlockImage;          // ← UIのImageをアサイン
    private int nextBlockIndex;

    public Sprite[] blockSprites;         // ← ブロックに対応するSprite

    // private GameObject stockBlock = null;     // Holdされたブロック
    private bool hasHeldThisTurn = false;     // 1ターンに1回だけHold可
    private int? stockBlockIndex = null; // ← indexで保持。null = 未ストック




    public Transform nextBlockPanel;       // ← 空のGameObject（Canvasではない）
    private GameObject nextBlockObject;    // ← 表示用のGameObject
    public GameObject[] blockPrefabs;      // ← ブロックの実体（プレハブ）
    // private int nextBlockIndex = -1;       // ← 初期は未設定
    public RectTransform nextBlockUIRect;  // ← Canvas内のUIのRectTransformをアサイン
    public Transform nextBlockAnchor;      // カメラの子にしておく空のAnchor

    //その他
    public Transform spawnPoint;        // 上部の出現位置
    public GameObject gameOverPanel; // ← Inspectorでアサイン
    public float gameOverYThreshold;    // ← StageSetupから代入される
    private GameObject currentBlock;
    private bool isGameOver = false;

    public static GameManager Instance;

    void Awake()
    {
        Instance = this;

        // ★ 新規ステージ開始時に必ず解除（static汚れの掃除）
        SetPaused(false);
        stageClearRecorded = false;
        clearPanelShown = false;

        // 初期状態では透明にしておく
        Color c = stockBlockImage.color;
        c.a = 0f;
        stockBlockImage.color = c;

        // クリア条件とパネルの初期化は最優先で実行（開始直後の誤判定防止）
        int stageIndexAtAwake = StageSelectManager.selectedStageIndex;
        clearLineTarget = StageSelectManager.GetClearLineCount(stageIndexAtAwake);
        clearedLines = 0;
        if (clearPanel != null)
        {
            clearPanel.SetActive(false);
        }
    }

    IEnumerator Start()
    {
        AdmobLibrary.FirstSetting();
        AdmobLibrary.LoadReward(); // 初回ロード
        currentStage = StageSelectManager.selectedStageIndex; // ← ⭐️これを追加！！

        // AdmobLibrary.OnCloseInterstitial += OnInterstitialClosed;
        // Debug.Log("🟢 OnCloseInterstitial に GameManager の OnInterstitialClosed を登録しました");

        yield return null; // ← ★1フレーム待ってから初期化スタート
        yield return null;  // ← 2フレーム目（これで GameData.selectedStage の反映を保証）

        // Debug.Log($"🎮 GameManager開始：StageSelectManager.selectedStageIndex = {StageSelectManager.selectedStageIndex}");

        // ★ ここを追加：TopLineの基準を1ヶ所で確定
        currentStageData = GameData.selectedStage;
        if (currentStageData != null)
        {
            gameOverYThreshold = currentStageData.topLineY;
            // 念のためログ
            Debug.Log($"📏 TopLineY = {gameOverYThreshold:F3} (Stage {currentStageData.stageNumber})");
        }

        GenerateNextBlock(); // 最初の1個目のnextを準備

        int stage = StageSelectManager.selectedStageIndex; // ← 現在のステージ番号（1〜8）
        // int stage = currentStage; // ← こっちも currentStage を使ってもOK
        if (stage >= 1 && stage <= stageBackgrounds.Length)
        {
            backgroundRenderer.sprite = stageBackgrounds[stage - 1];
        }
        FitBackgroundToCamera(); // ← これを追加！

        // Awake() でクリア条件とパネルは初期化済み
        UpdateLineProgressText();

        // ★ タイマーUIはステージ9以外では非表示！
        if (gravityTimerText != null)
        {
            gravityTimerText.gameObject.SetActive(stage == 9);
        }

        // 👇 ここで初期メッセージ表示
        if (clearConditionText != null)
        {
            string zenkakuTarget = ToZenkakuNumber(clearLineTarget);
            clearConditionText.text = $"クリアするには\n”{zenkakuTarget}ライン”\nケシテネ";
            // clearConditionText.text = $"クリアするには{clearLineTarget}ライン/n/ケシテネ";
            clearConditionText.gameObject.SetActive(true);
            StartCoroutine(HideClearConditionAfterDelay(2f));
        }

        // 📌 カメラ制御の初期化
        CameraController cameraController = FindObjectOfType<CameraController>();
        // 🎯 ステージに応じた初期角度（2/4/6/8は180°開始）
        int initialAngle = (stage == 2 || stage == 4 || stage == 6 || stage == 8) ? 180 : 0;
        cameraController.SetDirection(initialAngle);

        // ステージサイズに応じて回転を許可するかどうか
        if (StageSetup.stageSizeType == StageSetup.StageSizeType.SquareSmall ||
            StageSetup.stageSizeType == StageSetup.StageSizeType.SquareLarge)
        {
            cameraController.allowRotation = true;
        }
        else
        {
            cameraController.allowRotation = false;
        }
        SpawnNewBlock();

    }
    IEnumerator HideClearConditionAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (clearConditionText != null)
        {
            clearConditionText.gameObject.SetActive(false);
        }
    }
    void Update()
    {
        // ✅ 復活後の猶予期間（GameOver判定スキップ）
        if (isReviving)
        {
            if (Time.time - lastReviveTime < 2f)
            {
                return; // 復活後2秒間は他の処理をスキップ
            }
            isReviving = false; // 2秒経過したら通常処理へ
        }

        // ✅ ステージ9だけ重力チェック
        if (StageSelectManager.selectedStageIndex == 9)
        {
            CheckAutoGravityRotation();
        }

    }
    // public void SpawnNewBlock()
    // {
    //     if (isGameOver) return; // ← これだけでもOK

    //     // 今回出すブロックは nextBlockIndex
    //     int index = nextBlockIndex;
    //     // int index = Random.Range(0, blockPrefabs.Length);
    //     GameObject block = Instantiate(blockPrefabs[index], spawnPoint.position, Quaternion.identity);
    //     block.transform.parent = GameObject.Find("BlockParent").transform;
    //     currentBlock = block; // ←✅ これが必要！

    //     // ✅【ここに追加】スポーン直後にグリッドに吸着
    //     Vector3 pos = block.transform.position;
    //     pos.x = Mathf.Round(pos.x * 2f) / 2f;
    //     pos.y = Mathf.Round(pos.y * 2f) / 2f;
    //     pos.z = 0f; // 念のため2D用に固定
    //     block.transform.position = pos;


    //     // ✅ スコア +10 加算
    //     // ScoreManager.Instance.AddScore(10);
    //     ScoreManager.Instance.AddBlockSpawnScore();
    //     // 次のnextBlockを生成（インデックス＆表示更新）
    //     GenerateNextBlock();
    //     hasHeldThisTurn = false;  // ← 次のターンに入るので解除
    // }
    public void SpawnNewBlock()
    {
        // Debug.Log($"🟢 SpawnNewBlock 呼び出し: index={nextBlockIndex}");
        if (isGameOver) return;

        int index = nextBlockIndex;
        // ★ スポーン位置もスナップ済みにしてから生成すると誤差が減ります
        Vector3 spawnPos = GridManager.GridMath.SnapWorld(spawnPoint.position);

        GameObject block = Instantiate(blockPrefabs[index], spawnPos, Quaternion.identity);
        block.transform.parent = GameObject.Find("BlockParent").transform;
        currentBlock = block;

        // ★ 念のためスポーン後も一度スナップ（親Pivotのズレ対策）
        block.transform.position = GridManager.GridMath.SnapWorld(block.transform.position);

        ScoreManager.Instance.AddBlockSpawnScore();
        GenerateNextBlock();
        hasHeldThisTurn = false;

        firstPieceSpawned = true; // ★追加

        // 新ターン開始なのでソフトドロップ倍率を初期化
        BlockController.ResetSoftDrop();
    }

    // void GenerateNextBlock()
    // {
    //     int kindCount = GameData.selectedStage.blockKindCount; // ✅ 確実に渡されている数値を使用！
    //     int stage = GameData.selectedStage.stageNumber;

    //     // Debug.Log($"🧱 使用可能なブロック数：{kindCount}（インデックス範囲：0 ～ {kindCount - 1}）");
    //     // Debug.Log($"🧱 ステージ{stage}：使用可能なブロック数：{kindCount}（インデックス範囲：0 ～ {kindCount - 1}）");

    //     nextBlockIndex = Random.Range(0, kindCount);

    //     // ✅ ここでログを出す（初回含めてすべてのnext生成時）
    //     // Debug.Log($"🎲 GenerateNextBlock: ステージ{stage}, 使用可能ブロック数 = {kindCount}, 選ばれたインデックス = {nextBlockIndex}");

    //     nextBlockImage.sprite = blockSprites[nextBlockIndex];
    //     nextBlockImage.SetNativeSize();
    //     nextBlockImage.rectTransform.sizeDelta *= 1f;
    //     // FitSquareToParent(nextBlockImage, (RectTransform)nextBlockImage.transform.parent);
    // }

    void GenerateNextBlock()
    {
        DetectIPieceIndexOnce();

        if (pieceBag.Count == 0)
            RefillPieceBag();

        int candidate = pieceBag.Dequeue();

        // ★初手I禁止したい場合（外したいならこの if を削除）
        if (!firstPieceSpawned && candidate == iPieceIndex && pieceBag.Count > 0)
        {
            // 次のやつと差し替え（簡単なスワップ）
            int alt = pieceBag.Dequeue();
            pieceBag.Enqueue(candidate); // I は袋の末尾へ回す
            candidate = alt;
        }

        nextBlockIndex = candidate;

        // UI更新
        nextBlockImage.sprite = blockSprites[nextBlockIndex];
        nextBlockImage.SetNativeSize();
        nextBlockImage.rectTransform.sizeDelta *= 1f;
    }



    // public void TriggerGameOver()
    // {
    //     // if (isGameOver) return; // 二重実行防止
    //     if (isGameOver || isReviving) return; // ✅ 復活中なら中断！
    //     isGameOver = true;

    //     Debug.Log("🔴 Game Over!");
    //     gameOverPanel.SetActive(true);
    //     Time.timeScale = 0f; // ゲーム停止（必要なら）
    // }

    public void TriggerGameOver()
    {
        // 復活猶予/ゲームオーバー重複のガード
        if (isGameOver || isReviving) return;

        // ★ 最終確認：本当にTopLine超過があるかチェック（なければ無視）
        const float EPS = 1e-4f;
        bool exceeded = false;

        // 1) 落下中のブロック（BlockGroup の子）を確認
        var active = FindObjectsOfType<BlockGroup>();
        foreach (var bg in active)
        {
            foreach (Transform c in bg.transform)
            {
                float y = GridManager.GridMath.SnapWorld(c.position).y;
                if (y > gameOverYThreshold + EPS)
                {
                    exceeded = true;
                    break;
                }
            }
            if (exceeded) break;
        }

        // 2) グリッド登録済みのセルも保険で確認
        if (!exceeded && GridManager.grid != null)
        {
            for (int x = 0; x < GridManager.width && !exceeded; x++)
            {
                for (int yIdx = 0; yIdx < GridManager.heightTotal; yIdx++)
                {
                    var t = GridManager.grid[x, yIdx];
                    if (t == null) continue;
                    if (!t) { GridManager.grid[x, yIdx] = null; continue; }
                    if (t.position.y > gameOverYThreshold + EPS) { exceeded = true; break; }
                }
            }
        }

        if (!exceeded)
        {
            Debug.Log("ℹ️ TriggerGameOver が呼ばれたが、TopLine超過が見つからないため無視");
            return;
        }

        isGameOver = true;
        Debug.Log("🔴 Game Over!");
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        // Time.timeScale = 0f;
        SetPaused(true); // ← 統一
    }

    public bool IsGameOver()
    {
        return isGameOver;
    }

    private Vector3 GetWorldPositionFromRect(RectTransform rect)
    {
        // RectTransform の中央のスクリーン座標を取得
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, rect.position);

        // スクリーン座標 → ワールド座標に変換（カメラ前提）
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPoint);
        worldPos.z = 0; // Zを0（2D）に固定
        return worldPos;
    }

    public bool HoldCurrentBlock()
    {
        if (hasHeldThisTurn || currentBlock == null) return false; // ← 失敗した場合

        int currentIndex = GetBlockIndexFromPrefab(currentBlock);

        if (stockBlockIndex == null)
        {
            stockBlockIndex = currentIndex;
            Destroy(currentBlock);
            SpawnNewBlock();

            stockBlockImage.sprite = blockSprites[currentIndex];
            stockBlockImage.SetNativeSize();
            stockBlockImage.rectTransform.sizeDelta *= 1f;
            // FitSquareToParent(stockBlockImage, (RectTransform)stockBlockImage.transform.parent);

            Color c = stockBlockImage.color;
            c.a = 1f;
            stockBlockImage.color = c;
        }
        else
        {
            int heldIndex = stockBlockIndex.Value;
            stockBlockIndex = currentIndex;

            stockBlockImage.sprite = blockSprites[currentIndex];
            stockBlockImage.SetNativeSize();
            stockBlockImage.rectTransform.sizeDelta *= 1f;
            // FitSquareToParent(stockBlockImage, (RectTransform)stockBlockImage.transform.parent);

            // Destroy(currentBlock);
            // currentBlock = Instantiate(blockPrefabs[heldIndex], spawnPoint.position, Quaternion.identity);
            // currentBlock.transform.parent = GameObject.Find("BlockParent").transform;

            // Hold入れ替えの再生成部分だけ差し替え
            Destroy(currentBlock);
            currentBlock = Instantiate(blockPrefabs[heldIndex],
                GridManager.GridMath.SnapWorld(spawnPoint.position),
                Quaternion.identity);
            currentBlock.transform.parent = GameObject.Find("BlockParent").transform;
            // 念のためもう一度
            currentBlock.transform.position = GridManager.GridMath.SnapWorld(currentBlock.transform.position);

            BlockGroup bg = currentBlock.GetComponent<BlockGroup>();
            if (bg != null) bg.enabled = true;
        }

        hasHeldThisTurn = true;
        return true; // ← 成功した場合
    }


    private int GetBlockIndexFromPrefab(GameObject block)
    {
        string name = block.name.Replace("(Clone)", "").Trim();

        for (int i = 0; i < blockPrefabs.Length; i++)
        {
            if (blockPrefabs[i].name == name)
            {
                return i;
            }
        }

        Debug.LogWarning($"対応するブロックインデックスが見つかりません：{name}");
        return 0; // fallback
    }

    public float GetCurrentGravity(int clearedLineCount)
    {
        if (clearedLineCount <= 1)
            return 0.1f;

        float gravity = clearedLineCount / 5f;
        return Mathf.Min(gravity, 10f);
    }

    // public void OnLineCleared()
    // {
    //     clearedLines++;
    //     // Debug.Log($"clearedLines: {clearedLines} / target: {clearLineTarget}");

    //     UpdateLineProgressText(); // ← ★表示を更新

    //     CheckAutoGravityRotation(); // ← ★ここを追加！

    //     if (clearedLines == clearLineTarget)
    //     {
    //         ShowClearPanel();
    //     }
    // }
    public void OnLineCleared()
    {
        clearedLines++;
        Debug.Log($"🧪[GM] OnLineCleared() stage={StageSelectManager.selectedStageIndex} clearedLines={clearedLines}/{clearLineTarget}");

        UpdateLineProgressText();
        CheckAutoGravityRotation();

        if (!clearPanelShown && clearLineTarget > 0 && clearedLines >= clearLineTarget)
        {
            RecordStageClearIfNeeded();                // ★ この瞬間に確定保存
            StartCoroutine(ShowClearPanelWithDelay()); // ← 遅延バージョンを使う！
        }
    }
    private IEnumerator ShowClearPanelWithDelay()
    {
        yield return new WaitForSeconds(0.0f); // ← エフェクト完了＋マージン

        ShowClearPanel();
    }



    // public void ShowClearPanel()
    // {
    //     // Debug.Log("🎉 ステージクリア！");
    //     clearPanel.SetActive(true);
    //     Time.timeScale = 0f; // 必要なら一時停止（オプション）
    // }
    public void ShowClearPanel()
    {
        if (clearPanelShown) return; // すでに表示済みなら何もしない
        clearPanelShown = true;
        // ★ まず記録してしまう（続行してもOK、あとからタイトルに戻ってもOK）
        // RecordStageClear();

        // ポーズでここを呼ばないようにする（呼ぶのは OnLineCleared → ShowClearPanel のみ）
        if (clearedLines >= clearLineTarget)  // 念のための保険
        {
            RecordStageClearIfNeeded();
        }

        clearPanel.SetActive(true);
        SetPaused(true);  // ★これだけでOK（Time.timeScale も内包）
    }
    // public void CloseClearPanel()
    // {
    //     clearPanel.SetActive(false);

    //     Time.timeScale = 1f; // ← ⏱ゲームを再開！
    // }
    public void CloseClearPanel()
    {
        clearPanel.SetActive(false);
        SetPaused(false); // 再開
    }

    public void GoToTitle()
    {
        StartCoroutine(GoToTitleCoroutine());
        // OnClickGoToTitle(); // ← 新しい方式にリダイレクト
    }

    private IEnumerator GoToTitleCoroutine()
    {
        Time.timeScale = 1f;

        int currentStage = GameManager.Instance.currentStage;
        int unlocked = PlayerPrefs.GetInt("UnlockedStageCount", 1);

        Debug.Log($"▶️ GoToTitleCoroutine開始: currentStage = {currentStage}, unlocked = {unlocked}, clearedRecorded = {stageClearRecorded}");

        // ここではクリア済みの場合のみ解放を記録する。
        // 解放の一次記録は ShowClearPanel() -> RecordStageClear() で行っているため、
        // 誤って未クリアでタイトルに戻ったときに解放されるのを防ぐ。
        if (stageClearRecorded)
        {
            int targetNext = currentStage + 1;
            if (targetNext > unlocked)
            {
                PlayerPrefs.SetInt("UnlockedStageCount", targetNext);
                PlayerPrefs.SetInt("JustUnlocked", targetNext); // タイトルでフェード演出に使用
                PlayerPrefs.Save();
                Debug.Log($"🔓 新ステージ解放: {targetNext}");
            }
            else
            {
                Debug.Log($"ℹ️ 解放は既に記録済み: unlocked={unlocked}, targetNext={targetNext}");
            }
        }
        else
        {
            Debug.Log("⛔ 未クリアのため解放処理はスキップ");
        }

        yield return null; // 🔧 1フレーム待って保存反映

        bool adClosed = false;

        // ✅ コールバックを一時的に登録
        System.Action onClosed = () => { adClosed = true; };
        AdmobLibrary.OnCloseInterstitial += onClosed;

        // ✅ 広告を表示したかどうかを確認
        bool adPlayed = AdCounterManager.IncrementAndCheckTitleAd(() =>
        {
            AdmobLibrary.PlayInterstitial();
        });

        if (adPlayed)
        {
            // ✅ 広告が閉じられるまで待つ。ただし無限待機は避ける。
            float timeout = Time.unscaledTime + 5f;
            yield return new WaitUntil(() => adClosed || Time.unscaledTime >= timeout);
            AdmobLibrary.OnCloseInterstitial -= onClosed;
        }
        else
        {
            // ✅ 広告が出なかった場合は念のため即解除
            AdmobLibrary.OnCloseInterstitial -= onClosed;
        }

        // ✅ タイトルシーンへ遷移
        SceneManager.LoadScene("TitleScene");
    }


    string ToZenkakuNumber(int number)
    {
        string hankaku = number.ToString();
        string zenkaku = "";

        foreach (char c in hankaku)
        {
            if (char.IsDigit(c))
            {
                // 全角の「０」は Unicodeで '０' = '\uFF10'
                zenkaku += (char)(c + 0xFEE0);
            }
            else
            {
                zenkaku += c; // 数字以外はそのまま
            }
        }

        return zenkaku;
    }

    public string ToZenkakuNumber(float number)
    {
        string hankaku = number.ToString("F1"); // 小数点1桁にフォーマット（例: "8.0"）
        string zenkaku = "";

        foreach (char c in hankaku)
        {
            if (char.IsDigit(c))
            {
                zenkaku += (char)(c + 0xFEE0); // 半角数字 → 全角数字
            }
            else if (c == '.')
            {
                zenkaku += '.'; // ← 半角ピリオド（そのまま）
            }
            else
            {
                zenkaku += c; // その他記号（念のため）
            }
        }

        return zenkaku;
    }


    private int GetAvailableBlockCount()
    {
        return StageSelectManager.GetBlockKindCount(currentStage);
    }

    void CheckAutoGravityRotation()
    {
        CameraController cameraController = FindObjectOfType<CameraController>();
        if (cameraController == null || !cameraController.allowRotation) return;

        int stage = StageSelectManager.selectedStageIndex;

        if (stage == 9)
        {
            float elapsed = Time.time - lastGravityChangeTime;
            float remainingSeconds = Mathf.Max(0f, gravityChangeInterval - elapsed);

            if (gravityTimerText != null)
            {
                gravityTimerText.text = $"タイマ：{GameManager.Instance.ToZenkakuNumber(remainingSeconds)}";
            }

            if (remainingSeconds <= 0f)
            {
                lastGravityChangeTime = Time.time;
                int rotationCount = Random.Range(1, 4);
                Debug.Log($"🌞 ステージ9: {rotationCount * 90}°ランダム回転！");
                for (int i = 0; i < rotationCount; i++)
                {
                    cameraController.RotateClockwise();
                }
            }
            return; // ← 🔒 他のステージ条件を通さないようにする！
        }


        if (stage == 2 || stage == 4)
        {
            //3の倍数ラインを消した時に、重力変化
            if (clearedLines % 3 == 0)
            {
                Debug.Log($"🔁 ステージ{stage}: 180°反転！");
                cameraController.RotateClockwise();
                cameraController.RotateClockwise();
            }
        }
        else if (stage == 6)
        {
            //４の倍数ラインを消した時に、重力変化　ステージ６のみ
            if (clearedLines % 4 == 0)
            {
                int rotationCount = Random.Range(1, 4); // 1〜3回回転（90°,180°,270°）
                Debug.Log($"🔁 ステージ6: {rotationCount * 90}°ランダム回転！");
                for (int i = 0; i < rotationCount; i++)
                {
                    cameraController.RotateClockwise();
                }
            }
        }
        else if (stage == 8)
        {
            //5の倍数ラインを消した時に、重力変化　ステージ８のみ
            if (clearedLines % 5 == 0)
            {
                int rotationCount = Random.Range(1, 4); // 1〜3回回転
                Debug.Log($"🔁 ステージ8: {rotationCount * 90}°ランダム回転！");
                for (int i = 0; i < rotationCount; i++)
                {
                    cameraController.RotateClockwise();
                }
            }
        }
    }
    void UpdateLineProgressText()
    {
        // Debug.Log($"🔍 更新：clearedLines = {clearedLines}, clearLineTarget = {clearLineTarget}");


        int remaining = Mathf.Max(0, clearLineTarget - clearedLines);
        string zenkaku = ToZenkakuNumber(remaining); // ← すでにあるやつを使用
        if (lineProgressText != null)
        {
            lineProgressText.text = $"あと {zenkaku} ライン";
        }
    }

    void FitBackgroundToCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        float height = cam.orthographicSize * 2f;
        float width = height * cam.aspect;

        Transform bg = backgroundRenderer.transform;
        Sprite sprite = backgroundRenderer.sprite;

        if (sprite != null)
        {
            // スプライトのピクセルサイズを取得
            float spriteWidth = sprite.bounds.size.x;
            float spriteHeight = sprite.bounds.size.y;

            // スケール倍率を計算
            float scaleX = width / spriteWidth;
            float scaleY = height / spriteHeight;

            bg.localScale = new Vector3(scaleX, scaleY, 1);
        }
    }


    // public static class AdCounterManager
    // {
    //     private const string ReturnCountKey = "ReturnToTitleCount";

    //     // ✅ 広告を表示したかどうかを bool で返すように変更
    //     public static bool IncrementAndCheckInterstitial(Action onShowAd)
    //     {
    //         int count = PlayerPrefs.GetInt(ReturnCountKey, 0);
    //         count++;
    //         PlayerPrefs.SetInt(ReturnCountKey, count);

    //         Debug.Log($"📊 現在のインタースティシャルカウント：{count}/3");

    //         if (count >= 3)
    //         {
    //             Debug.Log("📢 インタースティシャル広告を表示（3回目）");
    //             PlayerPrefs.SetInt(ReturnCountKey, 0); // リセット
    //             onShowAd?.Invoke(); // 広告表示処理を呼び出す
    //             return true;
    //         }
    //         else
    //         {
    //             Debug.Log($"🚪 タイトルに戻るカウント: {count}/3");
    //             return false;
    //         }
    //     }
    // }

    public static class AdCounterManager
    {
        private const string ReturnCountKey = "ReturnToTitleCount";
        private const string RetryCountKey = "RetryStageCount";

        public static bool IncrementAndCheckTitleAd(Action onShowAd)
        {
            return IncrementAndCheck(ReturnCountKey, onShowAd, "タイトルに戻る");
        }

        public static bool IncrementAndCheckRetryAd(Action onShowAd)
        {
            return IncrementAndCheck(RetryCountKey, onShowAd, "リトライ");
        }

        private static bool IncrementAndCheck(string key, Action onShowAd, string label)
        {
            int count = PlayerPrefs.GetInt(key, 0);
            count++;
            PlayerPrefs.SetInt(key, count);

            Debug.Log($"📊 現在の{label}インタースティシャルカウント：{count}/3");

            if (count >= 3)
            {
                Debug.Log($"📢 {label}インタースティシャル広告を表示（3回目）");
                PlayerPrefs.SetInt(key, 0);
                onShowAd?.Invoke();
                return true;
            }
            else
            {
                Debug.Log($"🚪 {label}カウント: {count}/3");
                return false;
            }
        }
    }


    // public void OnClickRetryStage()
    // {
    //     Debug.Log("🔁 リトライボタン押下 → 現在のステージを再読み込み");

    //     Time.timeScale = 1f; // 念のため時間を元に戻す
    //     SceneManager.LoadScene(SceneManager.GetActiveScene().name); // 現在のシーンを再読み込み
    // }

    public void OnClickRetryStage()
    {
        Debug.Log("🔁 リトライボタン押下 → 広告処理を判定");

        StartCoroutine(HandleRetryStageCoroutine());
    }

    private IEnumerator HandleRetryStageCoroutine()
    {
        Time.timeScale = 1f;

        bool adClosed = false;
        System.Action onClosed = () => { adClosed = true; };
        AdmobLibrary.OnCloseInterstitial += onClosed;

        bool adPlayed = AdCounterManager.IncrementAndCheckRetryAd(() =>
        {
            AdmobLibrary.PlayInterstitial();
        });

        if (adPlayed)
        {
            float timeout = Time.unscaledTime + 5f;
            yield return new WaitUntil(() => adClosed || Time.unscaledTime >= timeout);
            AdmobLibrary.OnCloseInterstitial -= onClosed;
        }
        else
        {
            AdmobLibrary.OnCloseInterstitial -= onClosed;
        }

        // シーンを再読み込み
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }


    // public void ContinueWithReward()
    // {
    //     AdmobLibrary.OnReward = null;

    //     AdmobLibrary.OnReward = (amount) =>
    //     {
    //         Debug.Log("🎉 リワード視聴完了 → 隙間埋め処理へ");

    //         // ✅ GameManagerの currentStageData を復元する！
    //         GameManager.Instance.currentStageData = GameData.selectedStage;

    //         // パネルを非表示
    //         if (gameOverPanel != null)
    //             gameOverPanel.SetActive(false);

    //         // ブロック隙間埋め
    //         var obj = GameObject.Find("GridManager");
    //         if (obj != null)
    //         {
    //             var gridManager = obj.GetComponent<GridManager>();
    //             // gridManager.DetachAllBlockUnits();  // ← これを追加
    //             gridManager.FillBlockGaps();

    //             if (GameManager.Instance.currentStageData != null)
    //             {
    //                 float topLineY = GameManager.Instance.currentStageData.topLineY;
    //                 // gridManager.ClearBlocksAroundTopLine(topLineY, StageSetup.blockSize);
    //                 gridManager.ClearBlocksAboveTopLine(topLineY);
    //             }
    //             else
    //             {
    //                 Debug.LogWarning("⚠️ currentStageData が null です！");
    //             }
    //         }

    //         isGameOver = false;
    //         isReviving = true;
    //         lastReviveTime = Time.time;

    //         // 🔽 ここをSpawnNewBlock() から差し替え！
    //         StartCoroutine(DelayedSpawnBlock(0.5f));
    //         // SpawnNewBlock(); // ゲーム再開処理（あなたの環境に合わせて）
    //     };

    //     AdmobLibrary.ShowReward();
    // }

    private IEnumerator DelayedSpawnBlock(float delay = 0.5f)
    {
        Debug.Log($"🕒 DelayedSpawnBlock 開始: delay = {delay}");
        yield return new WaitForSeconds(delay);
        Debug.Log("🚀 ブロックSpawnします！");
        SpawnNewBlock();
    }

    void FitSquareToParent(Image img, RectTransform parent, float padding = 8f, float maxPercentOfWidth = 0.18f)
    {
        if (img == null || parent == null) return;

        // 画面回転・端末差で安定させる：親サイズと画面幅の両方で上限をかける
        var canvas = parent.GetComponentInParent<Canvas>();
        var canvasRT = canvas ? canvas.GetComponent<RectTransform>() : null;

        float parentSize = Mathf.Min(parent.rect.width, parent.rect.height) - padding * 2f;
        float screenCap = canvasRT ? canvasRT.rect.width * maxPercentOfWidth : 99999f;

        float size = Mathf.Clamp(parentSize, 0f, screenCap);
        size = Mathf.Max(16f, size); // 最小値

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); // 中央固定
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);

        img.preserveAspect = true; // 等倍で収める
    }


    // 報酬の有無に関わらず「ブロック敷き詰め等の特典」を実行する共通処理
    // private void GrantContinueBenefit()
    // {
    //     // ★ここを追加：一時停止を解除
    //     Time.timeScale = 1f;

    //     // ✅ GameManagerの currentStageData を復元する！
    //     GameManager.Instance.currentStageData = GameData.selectedStage;

    //     // パネルを非表示
    //     if (gameOverPanel != null)
    //         gameOverPanel.SetActive(false);

    //     // ブロック隙間埋め + TopLineより上を掃除
    //     var obj = GameObject.Find("GridManager");
    //     if (obj != null)
    //     {
    //         var gridManager = obj.GetComponent<GridManager>();
    //         gridManager.FillBlockGaps();

    //         if (GameManager.Instance.currentStageData != null)
    //         {
    //             float topLineY = GameManager.Instance.currentStageData.topLineY;
    //             gridManager.ClearBlocksAboveTopLine(topLineY);
    //         }
    //         else
    //         {
    //             Debug.LogWarning("⚠️ currentStageData が null です！");
    //         }
    //     }

    //     isGameOver = false;
    //     isReviving = true;
    //     lastReviveTime = Time.time;

    //     StartCoroutine(DelayedSpawnBlock(0.5f));
    // }

    private void GrantContinueBenefit()
    {
        Debug.Log("🧪[GM] GrantContinueBenefit: FillBlockGaps → ClearBlocksAboveTopLine → DeleteFullRows");

        // 広告後に入力が効かない原因: IsPaused が true のまま残る。
        // timeScale のみを 1 に戻しても、各所の IsPaused ガードで入力が無効化されるため、
        // 一元管理の SetPaused(false) で確実に復帰させる。
        SetPaused(false);

        currentStageData = GameData.selectedStage;
        if (currentStageData != null)
            gameOverYThreshold = currentStageData.topLineY;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        var obj = GameObject.Find("GridManager");
        if (obj != null)
        {
            var gridManager = obj.GetComponent<GridManager>();

            // ★ 既存
            gridManager.FillBlockGaps();

            if (currentStageData != null)
                gridManager.ClearBlocksAboveTopLine(currentStageData.topLineY);

            // ★ 念のため: 全ブロックをセル中心に再スナップ（アニメ後の端数潰し）
            for (int y = 0; y < GridManager.heightTotal; y++)
            {
                for (int x = 0; x < GridManager.width; x++)
                {
                    var t = GridManager.grid[x, y];
                    if (t != null) t.position = GridManager.GridMath.SnapWorld(t.position);
                }
            }

            // ★ 二次チェック：落下で新たに埋まった行があれば消す
            StartCoroutine(GridManager.DeleteFullRows());
        }

        isGameOver = false;
        isReviving = true;
        lastReviveTime = Time.time;

        // StartCoroutine(DelayedSpawnBlock(0.5f));
        // 新: コンパクション終了を待ってからスポーン
        StartCoroutine(WaitCompactionThenSpawn());
    }

    private IEnumerator ShowLuckyPopupThenBenefit(string message, float showSeconds = 2f)
    {
        if (luckyPopupPanel != null)
        {
            luckyPopupPanel.SetActive(true);
            if (luckyPopupText != null) luckyPopupText.text = message;
            yield return new WaitForSecondsRealtime(showSeconds);
            luckyPopupPanel.SetActive(false);
        }
        // 最後に特典を実行
        GrantContinueBenefit();
    }

    // public void ContinueWithReward()
    // {
    //     // ★テスト：失敗シミュレーション　デバッグ用
    //     if (simulateRewardAdFail)
    //     {
    //         StartCoroutine(ShowLuckyPopupThenBenefit(
    //             "通信エラー！\n広告なしで\n特典が利用\nできます！！\nやったねラッキー！！",
    //             2f
    //         ));
    //         return;
    //     }

    //     // まずフラグ初期化
    //     rewardGranted = false;

    //     // 念のためポップを閉じる
    //     if (luckyPopupPanel != null) luckyPopupPanel.SetActive(false);

    //     // 報酬コールバック：来たら特典実行
    //     AdmobLibrary.OnReward = null; // 多重登録防止
    //     AdmobLibrary.OnReward = (amount) =>
    //     {
    //         if (rewardGranted) return;   // 二重実行防止
    //         rewardGranted = true;
    //         Debug.Log("🎉 リワード視聴完了 → 特典実行");
    //         GrantContinueBenefit();
    //     };

    //     // いつもの表示（ここで出ればOK、出なくても次のコルーチンが救済）
    //     AdmobLibrary.ShowReward();

    //     // 2秒待っても OnReward が来なければ「広告が出なかった」とみなして救済
    //     StartCoroutine(FallbackIfNoAdStarted(2f));
    // }

    // private IEnumerator FallbackIfNoAdStarted(float waitSeconds)
    // {
    //     float t = 0f;
    //     while (t < waitSeconds && !rewardGranted)
    //     {
    //         t += Time.unscaledDeltaTime;
    //         yield return null;
    //     }

    //     if (!rewardGranted)
    //     {
    //         Debug.LogWarning("⚠️ リワード広告が開始/完了しないためフェイルセーフ発動");
    //         // ラッキーポップ → 特典
    //         yield return StartCoroutine(
    //             ShowLuckyPopupThenBenefit("通信エラー！\n広告なしで\n特典が利用\nできます！！\nやったねラッキー！！", 1f)
    //         );
    //         rewardGranted = true;
    //     }
    // }

    public void ContinueWithReward()
    {
        // ★デバッグ用：広告なし救済
        if (simulateRewardAdFail)
        {
            StartCoroutine(ShowLuckyPopupThenBenefit(
                "通信エラー！\n広告なしで\n特典が利用\nできます！！\nやったねラッキー！！", 2f));
            return;
        }

        rewardGranted = false;
        adStarted = false;
        if (luckyPopupPanel != null) luckyPopupPanel.SetActive(false);

        // ① 広告が「開いた」らフラグON
        AdmobLibrary.OnRewardOpened = null;
        AdmobLibrary.OnRewardOpened = () =>
        {
            adStarted = true;
            Debug.Log("📢 Reward Opened");
            // フルスクリーン広告中は明示的にポーズ
            SetPaused(true);
        };

        // ② 視聴完了は「権利OK」扱いにしておくだけ（付与は Close 後にまとめて）
        AdmobLibrary.OnReward = null;
        AdmobLibrary.OnReward = (amount) =>
        {
            Debug.Log("🎉 Reward Earned");
            // ここでは付与しない（Close後に実行するため）
        };

        // ③ 閉じたら 0.2 秒待って特典実行（視聴未完了でも実行）
        AdmobLibrary.OnRewardClosed = null;
        AdmobLibrary.OnRewardClosed = () =>
        {
            Debug.Log("📕 Reward Closed → 0.2s後に特典");
            // 念のため一度再開して物理・入力を復帰
            SetPaused(false);
            StartCoroutine(DelayAndGrant(0.2f));
        };

        // 表示要求
        AdmobLibrary.ShowReward();

        // ④ 2秒以内に「開いた」通知が来なければ → 広告が出なかったとみなして救済
        StartCoroutine(FallbackIfNoAdOpened(2f));
    }

    private IEnumerator FallbackIfNoAdOpened(float waitSeconds)
    {
        float t = 0f;
        while (t < waitSeconds && !adStarted)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!adStarted && !rewardGranted)
        {
            Debug.LogWarning("⚠️ 広告が開かない → ラッキーポップ救済");
            yield return StartCoroutine(
                ShowLuckyPopupThenBenefit("通信エラー！\n広告なしで\n特典が利用\nできます！！\nやったねラッキー！！", 2f)
            );
            rewardGranted = true;
        }
    }


    private IEnumerator DelayAndGrant(float delaySec = 0.2f)
    {
        // 停止の影響を受けないようにリアルタイム待機
        yield return new WaitForSecondsRealtime(delaySec);
        if (!rewardGranted)
        {
            rewardGranted = true;
            GrantContinueBenefit();
        }
    }

    // private IEnumerator WaitCompactionThenSpawn()
    // {
    //     // 念のため一度だけ起動
    //     float safetyTimeout = 5f;                 // 上限
    //     float t = 0f;

    //     while (GridManager.isCompacting && t < safetyTimeout)
    //     {
    //         t += Time.unscaledDeltaTime;          // ポーズ中でも進む
    //         yield return null;
    //     }
    //     // 念のため 0.1s マージン
    //     yield return new WaitForSecondsRealtime(0.1f);
    //     SpawnNewBlock();
    // }
    private IEnumerator WaitCompactionThenSpawn()
    {
        // 1) FillBlockGaps(=CompactAllUntilStable) の完了待ち
        float timeout = 5f, t = 0f;
        while (GridManager.isCompacting && t < timeout)
        { t += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(0.05f);

        // 2) 参照掃除 → 上部6列削除（grid版）
        GridManager.PurgeDeadRefs();
        if (currentStageData != null)
            GridManager.Instance.ClearBlocksAboveTopLine(currentStageData.topLineY);

        // 3) 行消去はここで “1回だけ”
        yield return StartCoroutine(GridManager.DeleteFullRows());

        // 4) 最終スナップ → 次ピース
        GridManager.SnapAllOccupiedToGrid();
        SpawnNewBlock();
    }

    private void RefillPieceBag()
    {
        int kindCount = GameData.selectedStage.blockKindCount;
        if (kindCount <= 0)
        {
            Debug.LogWarning("kindCount <= 0。StageDataのblockKindCountを確認してください。");
            kindCount = 1; // フェイルセーフ
        }

        // 0..kindCount-1 を配列化
        var list = new System.Collections.Generic.List<int>(kindCount);
        for (int i = 0; i < kindCount; i++) list.Add(i);

        // Fisher–Yates シャッフル
        for (int n = list.Count - 1; n > 0; n--)
        {
            int r = Random.Range(0, n + 1);
            (list[n], list[r]) = (list[r], list[n]);
        }

        // キューへ補充
        foreach (var v in list) pieceBag.Enqueue(v);
    }

    // ブロック名から I ピースのインデックスを推定（最初の一回だけ）
    private void DetectIPieceIndexOnce()
    {
        if (iPieceIndex >= 0) return;
        for (int i = 0; i < blockPrefabs.Length; i++)
        {
            string nm = blockPrefabs[i].name.ToLower();
            // 例: "I", "IBlock", "Tetromino_I" などをゆるく拾う
            if (nm == "i" || nm.Contains("i_") || nm.Contains("_i") || nm.Contains("tetrominoi") || nm.Contains("i-block") || nm.Contains("iblock") || nm.EndsWith(" i"))
            {
                iPieceIndex = i;
                break;
            }
        }
        if (iPieceIndex < 0)
        {
            // 見つからなければ 0 と仮定（従来通り）
            iPieceIndex = 0;
        }
    }

    // ▼ 追加：一時停止の一元管理
    public static void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        IsPaused = paused;

        // 物理やコルーチンの挙動も揃える
        Time.timeScale = paused ? 0f : 1f;

        // 必要なら各所に通知（BlockGroup を enable/disable など）
        OnPauseChanged?.Invoke(paused);
    }
    // // ステージクリアの記録を一元化
    // private void RecordStageClear()
    // {
    //     if (stageClearRecorded) return;

    //     // 現在のステージ（1始まり） → 次のステージ番号
    //     int targetNext = currentStage + 1;
    //     int unlocked = PlayerPrefs.GetInt("UnlockedStageCount", 1);

    //     if (targetNext > unlocked)
    //     {
    //         PlayerPrefs.SetInt("UnlockedStageCount", targetNext);
    //         PlayerPrefs.SetInt("JustUnlocked", targetNext); // タイトルでフェード演出に使用
    //         PlayerPrefs.Save();
    //         Debug.Log($"🔓 記録: UnlockedStageCount={targetNext}, JustUnlocked={targetNext}");
    //     }
    //     else
    //     {
    //         // 既に解放済みなら JustUnlocked は上書きしない（演出ループ防止）
    //         Debug.Log($"ℹ️ 既に解放済み: unlocked={unlocked}, targetNext={targetNext}");
    //     }

    //     stageClearRecorded = true;
    // }
    // ★ GameManager 内に追加
    private void RecordStageClearIfNeeded()
    {
        if (stageClearRecorded) return; // 二重防止

        int current = currentStage;                 // 1始まり
        int next = Mathf.Clamp(current + 1, 1, 999);
        int unlocked = PlayerPrefs.GetInt("UnlockedStageCount", 1);

        if (next > unlocked)
        {
            PlayerPrefs.SetInt("UnlockedStageCount", next);
            PlayerPrefs.SetInt("JustUnlocked", next); // タイトル側の演出用
            PlayerPrefs.Save();
            Debug.Log($"🔓 記録: UnlockedStageCount={next}, JustUnlocked={next}");
        }
        else
        {
            Debug.Log($"ℹ️ 既に開放済み: unlocked={unlocked}, targetNext={next}");
        }

        stageClearRecorded = true; // フラグ確定
    }

    // 2) ポーズボタンから呼ぶ用のメソッド
    public void OpenPausePanel()
    {
        // クリア処理は一切しない！
        if (pausePanel != null) pausePanel.SetActive(true);
        SetPaused(true);
    }

    public void ClosePausePanel()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        SetPaused(false);
    }
}
