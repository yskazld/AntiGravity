using UnityEngine;
using System.Collections.Generic;
using System.Collections; // ← これが必要です！

public class GridManager : MonoBehaviour
{
    // クラス先頭にデバッグ用フラグ（InspectorでON/OFF可）
    [SerializeField] private bool debugEmitInCompaction = true; // ← 後の修正でも使用

    // 追加：インスペクタ調整用
    private static int compactionSession = 0;
    [SerializeField] private bool verboseCompaction = true;   // インスペクタでON/OFF

    private int fillBlockCallCount = 0;
    public static System.Action OnCompactionFinished;
    public static bool isCompacting = false;
    public float lineClearEffectSeconds = 1.0f; // 実際の演出長に合わせて

    // GridManager フィールド（置換）
    public static int offsetX;
    public static int offsetY;
    public static int width;
    public static int heightPlayable;      // 見える/プレイする高さ
    public static int bufferRows = 20;     // 上側バッファ
    public static int heightTotal;         // = heightPlayable + bufferRows
    public static Transform[,] grid;

    //広告見て、ブロックが落ちた時に、ライン消去＋ラインカウントよう）
    public static GridManager Instance;
    public AudioClip blockDropSE; // ← ブロック落下音

    //SE+エフェクト用
    public GameObject lineClearEffectPrefab;
    public AudioClip lineClearSE; // ← 🎵 効果音用
    private AudioSource audioSource; // ← AudioSourceをキャッシュ


    // public static int offsetX;
    // public static int offsetY;
    // public static int width = 10;
    public static int height = 20;
    // public static Transform[,] grid = new Transform[width, height];
    // public static Transform[,] grid;

    /// <summary>
    /// Vector2 のXとYを四捨五入して、グリッド座標に変換するユーティリティ関数。
    //子ブロックの位置をグリッドに登録する際に使う。
    /// </summary>
    // public static Vector2 RoundVec2(Vector2 v)
    // {
    //     return new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));
    // }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }


    // void Start()
    // {

    //     int w = GameData.selectedStage.gridWidth;
    //     int h = GameData.selectedStage.gridHeight;

    //     width = w;
    //     height = h + 20;
    //     grid = new Transform[width, height]; // ← ここで正しいサイズのgridを再定義


    //     // ステージごとに手動でオフセット設定
    //     if (w == 6 && h == 12)
    //     {
    //         offsetX = 4;
    //         offsetY = 9;
    //     }
    //     else if (w == 10 && h == 20) // ノーマル
    //     {
    //         offsetX = 2;
    //         offsetY = 5;
    //     }
    //     else if (w == 10 && h == 10) // スクエア小
    //     {
    //         offsetX = 2;
    //         offsetY = 10;
    //     }
    //     else if (w == 20 && h == 20) // スクエア大
    //     {
    //         offsetX = -3;
    //         offsetY = 5;
    //     }
    //     else if (w == 20 && h == 40) // ヒュージ
    //     {
    //         offsetX = -3;
    //         offsetY = -5;
    //     }
    //     else
    //     {
    //         Debug.LogWarning("⚠️ 未定義のステージサイズです。オフセットの手動設定を確認してください。");
    //     }

    //     // Debug.Log($"🧱 グリッド初期化: {width}x{height}, offsetX={offsetX}, offsetY={offsetY}");

    //     grid = new Transform[width, height];
    //     // ✅ ここで ResizeGrid を呼ぶことで、今後の拡張にも強くなる
    //     ResizeGrid(w, h);

    //     audioSource = GetComponent<AudioSource>(); // ← AudioSourceを取得
    // }

    void Start()
    {
        int w = GameData.selectedStage.gridWidth;
        int h = GameData.selectedStage.gridHeight;

        width = w;
        heightPlayable = h;
        heightTotal = h + bufferRows;
        grid = new Transform[width, heightTotal];

        // オフセット決定（そのまま流用可）
        if (w == 6 && h == 12) { offsetX = 4; offsetY = 9; }
        else if (w == 10 && h == 20) { offsetX = 2; offsetY = 5; }
        else if (w == 10 && h == 10) { offsetX = 2; offsetY = 10; }
        else if (w == 20 && h == 20) { offsetX = -3; offsetY = 5; }
        else if (w == 20 && h == 40) { offsetX = -3; offsetY = -5; }
        else { Debug.LogWarning("⚠️ 未定義ステージ。オフセット要確認"); }

        audioSource = GetComponent<AudioSource>();
    }


    // public static void ResizeGrid(int w, int h)
    // {
    //     width = w;
    //     height = h;
    //     grid = new Transform[width, height];
    //     // Debug.Log($"🧱 グリッド初期化: {width} x {height}");
    // }
    // 既存の ResizeGrid は使わない or 下記に変更
    public static void ResizeGrid(int w, int h)
    {
        width = w;
        heightPlayable = h;
        heightTotal = h + bufferRows;
        grid = new Transform[width, heightTotal];
    }

    public static Vector2 RoundVec2(Vector2 v)
    {
        // 0.5単位で丸める（例：5.47 → 5.5、5.76 → 6.0）
        float roundedX = Mathf.Round(v.x * 2f) / 2f;
        float roundedY = Mathf.Round(v.y * 2f) / 2f;

        Vector2 result = new Vector2(roundedX, roundedY);

        // デバッグログ表示
        //Debug.Log($"🧮 RoundVec2: 入力 = ({v.x:F3}, {v.y:F3}) → 出力 = ({result.x:F1}, {result.y:F1})");

        return result;
    }



    //指定した pos がグリッドの範囲内かをチェック。
    //範囲外にブロックが出ないようにするための判定に使える。
    public static bool InsideBorder(Vector2 pos)
    {
        return ((int)pos.x >= 0 && (int)pos.x < width && (int)pos.y >= 0);
    }

    //y行目のすべてのマスにあるブロック（Transform）を削除する。
    //grid[x, y] を null に戻す。
    public static void DeleteRow(int y)
    {
        Debug.Log($"🧹 DeleteRow: 行 {y} の削除開始");


        // ✅ エフェクト再生
        GameObject obj = GameObject.Find("GridManager");
        if (obj != null)
        {
            GridManager instance = obj.GetComponent<GridManager>();
            instance.ShowLineClearEffectAtRow(y);
        }

        // Debug.Log($"🧨 DeleteRow {y} 開始");
        for (int x = 0; x < width; ++x)
        {
            if (grid[x, y] != null)
            {
                // Debug.Log($"🔥 grid[{x},{y}] = {grid[x, y].name} に対して演出開始");

                // ✅ Collider をオフにする（物理的な干渉を防止）
                Collider2D col = grid[x, y].GetComponent<Collider2D>();
                if (col != null)
                {
                    col.enabled = false;
                }

                // ✅ SpriteRenderer の Order を上げて前面に出す
                SpriteRenderer sr = grid[x, y].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder += 10;
                }

                //BlockBreaker
                // ✅ ここで演出を呼び出す（コルーチン）
                MonoBehaviour runner = GameObject.FindObjectOfType<GridManager>(); // MonoBehaviour から実行
                if (runner != null)
                {
                    runner.StartCoroutine(BlockBreaker.BreakAndDestroy(grid[x, y].gameObject));
                }

                // // ✅ Splitterで破壊演出！
                // BlockSplitter splitter = GameObject.FindObjectOfType<BlockSplitter>();
                // if (splitter != null)
                // {
                //     splitter.SplitAndDestroy(grid[x, y].gameObject);
                // }

                // ✅ グリッドの参照を解除（Destroyはコルーチン内）
                grid[x, y] = null;
            }
            else
            {
                Debug.Log($"⬜ grid[{x},{y}] は null（すでに空）");
            }
        }
    }


    //y行目の各ブロックを1段下に移動し、grid 上でも1段下に再配置。
    //grid[x, y - 1] = grid[x, y] として位置とデータの両方を移動。

    // public static void MoveRowDown(int y)
    // {
    //     // Debug.Log($"⬇ MoveRowDown {y}");
    //     for (int x = 0; x < width; ++x)
    //     {
    //         if (grid[x, y] != null)
    //         {
    //             // Debug.Log($"⬇ grid[{x},{y}] → [{x},{y - 1}] へ移動");
    //             grid[x, y - 1] = grid[x, y];
    //             grid[x, y] = null;

    //             grid[x, y - 1].position += new Vector3(0, -1, 0);
    //         }
    //     }
    // }
    public static void MoveRowDown(int y)
    {
        for (int x = 0; x < width; ++x)
        {
            var t = grid[x, y];
            if (t == null) continue;                // ★ 破棄済みも null 判定で弾ける
            grid[x, y - 1] = t;
            grid[x, y] = null;

            // ★ セル中心へ直接スナップ（blockSizeに依存しない）
            Vector3 toW = GridMath.GridToWorld(new Vector2Int(x, y - 1));
            if (t != null) t.position = toW;
        }
    }




    //fromY 以上のすべての行を1段ずつ下に移動する。
    // //上の行が詰めて落ちるように。
    // public static void MoveAllRowsDown(int fromY)
    // {
    //     for (int y = fromY; y < height; ++y)
    //     {
    //         MoveRowDown(y);
    //     }
    // }
    public static void MoveAllRowsDown(int fromY)
    {
        for (int y = fromY + 1; y < heightTotal; ++y) MoveRowDown(y);
    }



    //y行目がすべて埋まっているかチェック（null が1つもないか）。
    //消去対象かを判定するために使用。
    // public static bool IsRowFull(int y)
    // {
    //     for (int x = 0; x < width; ++x)
    //     {
    //         if (grid[x, y] == null)
    //         {
    //             // Debug.Log($"⬜ Row {y} is not full: grid[{x},{y}] == null");
    //             return false;
    //         }
    //         else
    //         {
    //             // Debug.Log($"✅ grid[{x},{y}] = {grid[x, y].name}");
    //         }
    //     }
    //     // Debug.Log($"✅ Row {y} is FULL!");
    //     return true;
    // }
    public static bool IsRowFull(int y)
    {
        // プレイ可能範囲のみ判定
        if (y < 0 || y >= heightPlayable) return false;
        for (int x = 0; x < width; ++x) if (grid[x, y] == null) return false;
        return true;
    }

    //全行をチェックし、IsRowFull なら DeleteRow → MoveAllRowsDown。
    //1行消すたびに y-- するのは、「詰めた後に同じ行を再チェックする」ため。
    // public static IEnumerator DeleteFullRows()
    // {
    //     List<int> fullRows = new List<int>();

    //     // ステップ1：満タンの行番号を記録しておく（前もって）
    //     for (int y = 0; y < height; ++y)
    //     {
    //         if (IsRowFull(y))
    //         {
    //             fullRows.Add(y);
    //         }
    //     }

    //     Debug.Log($"🧩 フルライン数: {fullRows.Count}");


    //     // ステップ2：高い行から順に処理（下からやると順番が崩れるため）
    //     fullRows.Sort((a, b) => b.CompareTo(a)); // 降順ソート

    //     foreach (int y in fullRows)
    //     {
    //         Debug.Log($"🧨 行 {y} を削除します");
    //         DeleteRow(y);
    //     }

    //     foreach (int y in fullRows)
    //     {
    //         MoveAllRowsDown(y);
    //     }

    //     if (fullRows.Count > 0)
    //     {
    //         yield return new WaitUntil(() => BlockBreaker.runningCount == 0);
    //         yield return new WaitForSeconds(0.5f); // マージン

    //         Debug.Log($"✅ 全ブロック消去完了。スコアに加算＆Clearチェック実行");

    //         ScoreManager.Instance.AddLinesScore(fullRows.Count);
    //         GameManager.Instance.OnLineCleared();
    //     }
    // }
    public static IEnumerator DeleteFullRows()
    {
        List<int> fullRows = new();
        for (int y = 0; y < heightPlayable; ++y) if (IsRowFull(y)) fullRows.Add(y);

        Debug.Log($"🧪[DFR] pre-scan rows={string.Join(",", fullRows)} (count={fullRows.Count}) stage={StageSelectManager.selectedStageIndex}");


        fullRows.Sort((a, b) => b.CompareTo(a));
        foreach (var y in fullRows) DeleteRow(y);
        foreach (var y in fullRows) MoveAllRowsDown(y);

        // if (fullRows.Count > 0)
        // {
        //     yield return new WaitUntil(() => BlockBreaker.runningCount == 0);
        //     yield return new WaitForSeconds(0.5f);
        //     ScoreManager.Instance.AddLinesScore(fullRows.Count);
        //     GameManager.Instance.OnLineCleared();
        // }

        if (fullRows.Count > 0)
        {
            yield return new WaitUntil(() => BlockBreaker.runningCount == 0);
            yield return new WaitForSeconds(0.5f);

            // スコアはまとめて加算
            Debug.Log($"🧪[DFR] effects done. add score +{fullRows.Count} & notify {fullRows.Count}x OnLineCleared");
            ScoreManager.Instance.AddLinesScore(fullRows.Count);

            // ← ← 行数ぶんだけ “1行消去イベント” を繰り返し通知
            for (int i = 0; i < fullRows.Count; i++)
            {
                GameManager.Instance.OnLineCleared();
            }
        }
        else
        {
            Debug.Log("🧪[DFR] no full rows → no scoring/no notify");
        }
    }




    // public void ShowLineClearEffectAtRow(int y)
    // {
    //     if (lineClearEffectPrefab == null) return;

    //     // for (int x = 0; x < width; ++x)
    //     // {
    //     //     Vector3 spawnPos = new Vector3(x, y, 0);
    //     //     GameObject effect = Instantiate(lineClearEffectPrefab, spawnPos, Quaternion.identity);
    //     //     Destroy(effect, 2f); // エフェクトは2秒後に消す
    //     // }
    //     // ✅ 効果音の再生（複数行同時消去でも1回だけ鳴らしたいなら上のループの外でOK）
    //     if (audioSource != null && lineClearSE != null)
    //     {
    //         audioSource.PlayOneShot(lineClearSE);
    //     }

    // }

    // public void ShowLineClearEffectAtRow(int y)
    // {
    //     Debug.Log("🧨 ShowLineClearEffectAtRow() 呼ばれた！");

    //     if (lineClearEffectPrefab == null) Debug.LogWarning("⚠️ lineClearEffectPrefab が未設定です");
    //     if (audioSource == null) Debug.LogWarning("⚠️ audioSource が null です");
    //     if (lineClearSE == null) Debug.LogWarning("⚠️ lineClearSE が null です");

    //     if (lineClearEffectPrefab == null) return;

    //     if (audioSource != null && lineClearSE != null)
    //     {
    //         Debug.Log("🔊 効果音を再生します！");
    //         audioSource.PlayOneShot(lineClearSE);
    //     }
    // }


    public void ShowLineClearEffectAtRow(int y)
    {
        Debug.Log("🧨 ShowLineClearEffectAtRow() 呼ばれた！");

        // ✅ 効果音だけ鳴らす（エフェクトは無視）
        if (audioSource != null && lineClearSE != null)
        {
            Debug.Log("🔊 ライン消去SE再生！");
            audioSource.PlayOneShot(lineClearSE);
        }
        else
        {
            if (audioSource == null)
                Debug.LogWarning("⚠️ audioSource が null です！");
            if (lineClearSE == null)
                Debug.LogWarning("⚠️ lineClearSE が null です！");
        }
    }


    // public void FillBlockGaps()
    // {
    //     int width = GridManager.width;
    //     int height = GridManager.height;
    //     Transform[,] grid = GridManager.grid;

    //     float blockSize = StageSetup.blockSize;
    //     float offsetY = GridManager.offsetY;
    //     float groundY = StageSetup.groundY;

    //     // ✅ groundY + 0.5 を下限とする
    //     float minY = groundY + 0.0f;

    //     for (int x = 0; x < width; x++)
    //     {
    //         for (int y = 1; y < height; y++)
    //         {
    //             if (grid[x, y] != null)
    //             {
    //                 int dropY = y;
    //                 float targetY;

    //                 while (dropY > 0)
    //                 {
    //                     targetY = (dropY - 1) * blockSize + offsetY;

    //                     // 下にブロックがあれば止める
    //                     if (grid[x, dropY - 1] != null) break;

    //                     // Ground+0.5fより下なら止める
    //                     if (targetY < minY) break;

    //                     dropY--;
    //                 }

    //                 if (dropY != y)
    //                 {
    //                     // グリッド更新
    //                     grid[x, dropY] = grid[x, y];
    //                     grid[x, y] = null;

    //                     // // 座標更新（ワールド座標へ変換）
    //                     // Vector3 pos = grid[x, dropY].position;
    //                     // pos.y = dropY * blockSize + offsetY + 0.5f;
    //                     // grid[x, dropY].position = pos;

    //                     //広告見た後に、１秒かけて、ブロックが落ちる処理
    //                     Vector3 startPos = grid[x, dropY].position;
    //                     Vector3 endPos = new Vector3(startPos.x, dropY * blockSize + offsetY + 0.5f, startPos.z);
    //                     StartCoroutine(AnimateBlockFall(grid[x, dropY], startPos, endPos, 1.0f));

    //                 }
    //                 // ✅ 1秒待ってから行削除
    //                 StartCoroutine(DelayedLineClear(1f));
    //             }
    //         }
    //     }
    // }

    public IEnumerator CompactAllUntilStable(float fallDuration = 0.15f, float margin = 0.05f)
    {
        if (isCompacting) yield break;     // 二重起動防止
        isCompacting = true;
        // 「落とす or 消す」が何も起きなくなるまで回す
        int session = ++compactionSession;
        int iter = 0;
        if (verboseCompaction) Debug.Log($"🧩 [CMP#{session}] START");


        while (true)
        {
            iter++;

            // A) 下詰め（1パス）
            bool moved = CompactOnePass(fallDuration);
            if (verboseCompaction) Debug.Log($"🧩 [CMP#{session}] iter={iter} moved={moved}");
            if (moved) yield return new WaitForSeconds(fallDuration + margin);

            // B) 行消し（プレイ可能範囲）
            // プレイ可能範囲だけ判定して消す（上部バッファは対象外）
            List<int> fullRows = new List<int>();
            for (int y = 0; y < heightPlayable; ++y)
            {
                if (IsRowFull(y)) fullRows.Add(y);
            }

            if (fullRows.Count > 0)
            {
                Debug.Log($"🧪[CMP#{session}] iter={iter} will clear rows={string.Join(",", fullRows)} (count={fullRows.Count}) stage={StageSelectManager.selectedStageIndex}");

                fullRows.Sort((a, b) => b.CompareTo(a));   // 高い行から
                if (verboseCompaction) Debug.Log($"🧨 [CMP#{session}] iter={iter} clear rows: [{string.Join(",", fullRows)}]");

                foreach (var y in fullRows) DeleteRow(y);
                foreach (var y in fullRows) MoveAllRowsDown(y);

                // ★ ここが肝：演出が終わるまで待つ
                // 1) Breakerがカウントを管理しているならそれを待つ
                // 破壊演出が終わるのを待つ（あなたの環境に合わせる）
                float waitStart = Time.unscaledTime;
                yield return new WaitUntil(() => BlockBreaker.runningCount == 0);
                // yield return new WaitForSeconds(0.2f);
                // 2) さらに保険で固定時間も待つ（エフェクト長）
                yield return new WaitForSeconds(lineClearEffectSeconds);

                if (verboseCompaction)
                    Debug.Log($"⏱️ [CMP#{session}] effects done in {Time.unscaledTime - waitStart:F2}s");


                // 🔎 デバッグ：ここで通知してるか・してないかを識別
                if (!debugEmitInCompaction)
                    Debug.Log($"🧪[CMP#{session}] cleared {fullRows.Count} rows (NO EMIT) → later DFR will (or won't) see rows");
                else
                    Debug.Log($"🧪[CMP#{session}] cleared {fullRows.Count} rows AND EMIT");

                // ★ 再ループ → さらに隙間があれば moved=true になって詰めが続く
                continue;

            }

            // どちらも変化なし → 収束
            if (!moved)
            {
                if (verboseCompaction) Debug.Log($"✅ [CMP#{session}] STABLE at iter={iter}");
                break;
            }
        }

        // ★最終確定スナップ（見た目の半マス浮きをゼロにする）
        SnapAllOccupiedToGrid();
        
        isCompacting = false;
        if (verboseCompaction) Debug.Log($"🏁 [CMP#{session}] FINISH");
        // OnCompactionFinished?.Invoke();    // ★ 完了イベント

    }
    

    /// <summary>
    /// 1パス分、全列を下詰めする。何か動いたら true を返す。
    /// </summary>
    // private bool CompactOnePass(float fallDuration)
    // {
    //     bool movedAny = false;
    //     int moveCount = 0;
    //     var moves = new List<(Transform t, Vector3 fromW, Vector3 toW)>();

    //     for (int x = 0; x < width; x++)
    //     {
    //         int writeY = 0; // 次に「置ける」最下段インデックス
    //         for (int y = 0; y < heightTotal; y++)
    //         {
    //             if (grid[x, y] == null) continue;

    //             if (writeY != y)
    //             {
    //                 // グリッド更新（先に配列を書き換える）
    //                 grid[x, writeY] = grid[x, y];
    //                 grid[x, y] = null;

    //                 // ワールド移動先を記録（セル中心に置く）
    //                 Vector3 fromW = grid[x, writeY].position;
    //                 Vector3 toW = GridMath.GridToWorld(new Vector2Int(x, writeY));
    //                 moves.Add((grid[x, writeY], fromW, toW));

    //                 movedAny = true;
    //             }
    //             writeY++;
    //         }
    //     }

    //     // まとめてアニメーション
    //     if (movedAny)
    //     {
    //         foreach (var m in moves)
    //         {
    //             // 既存の Lerp コルーチンを使う（音も鳴る）
    //             Instance.StartCoroutine(Instance.AnimateBlockFall(m.t, m.fromW, m.toW, fallDuration));
    //         }
    //     }

    //     return movedAny;
    // }
    private bool CompactOnePass(float fallDuration)
    {
        bool movedAny = false;
        int moveCount = 0;
        var moves = new List<(Transform t, Vector3 fromW, Vector3 toW)>();

        for (int x = 0; x < width; x++)
        {
            int writeY = 0;
            for (int y = 0; y < heightTotal; y++)
            {
                var cur = grid[x, y];
                if (cur == null) continue;                 // ★ Destroy済みも null 扱い

                if (writeY != y)
                {
                    // 先に配列を更新
                    grid[x, writeY] = cur;
                    grid[x, y] = null;

                    // ★ Destroyされたら Lerpしない（直前でもう一度チェック）
                    if (grid[x, writeY] != null)
                    {
                        Vector3 fromW = grid[x, writeY].position;
                        Vector3 toW = GridMath.GridToWorld(new Vector2Int(x, writeY));
                        moves.Add((grid[x, writeY], fromW, toW));
                        movedAny = true;
                        moveCount++;
                    }
                }
                writeY++;
            }
        }

        if (verboseCompaction) Debug.Log($"[COMPACT] one-pass moved={moveCount}");

        if (movedAny)
        {
            foreach (var m in moves)
            {
                if (m.t != null)                             // ★ 最後の保険
                    Instance.StartCoroutine(Instance.AnimateBlockFall(m.t, m.fromW, m.toW, fallDuration));
            }
        }

        return movedAny;
    }


    // 既存の FillBlockGaps を「安定までやる版」に差し替え
    public void FillBlockGaps()
    {
        fillBlockCallCount++;
        Debug.Log($"🧩 FillBlock呼び出し回数: {fillBlockCallCount} 回目");

        // 広告救済などから呼ぶ想定：ここから連続圧縮を開始
        // Instance.StartCoroutine(Instance.CompactAllUntilStable(0.15f));
        // 新: 安定するまで自動反復
        if (isCompacting) return; // 二重起動防止
        StartCoroutine(CompactAllUntilStable(0.15f));
    }


    /// <summary>
    /// ゲームオーバー時に、上から指定行数（default:6）のブロックをすべて削除する
    /// </summary>
    public void ClearBlocksAboveTopLine(float topLineY)
    {
        // "Block"タグがついた全ブロックを取得
        GameObject[] allBlocks = GameObject.FindGameObjectsWithTag("Block");

        int count = 0;
        foreach (var block in allBlocks)
        {
            if (block.transform.position.y > topLineY - 1)
            {
                Destroy(block);
                count++;
            }
        }

        Debug.Log($"🧹 TopLine={topLineY} より上のブロック {count} 個を削除しました");
    }
    // public void ClearBlocksAboveTopLine(float topLineY)
    // {
    //     int removed = 0;
    //     float cutoff = topLineY - 6f; // 既存仕様

    //     for (int y = 0; y < heightTotal; y++)
    //     {
    //         for (int x = 0; x < width; x++)
    //         {
    //             var t = grid[x, y];

    //             // Destroy済み(=Unityの偽null)なら参照を掃除
    //             if (!t) { grid[x, y] = null; continue; }

    //             if (t.position.y > cutoff)
    //             {
    //                 var go = t.gameObject;
    //                 if (go) Destroy(go);   // 実体破棄
    //                 grid[x, y] = null;     // ★ 必ず配列も空に！
    //                 removed++;
    //             }
    //         }
    //     }
    //     Debug.Log($"🧹 TopLine={topLineY} グリッド基準で {removed} 個を削除しました");
    // }
    public static void PurgeDeadRefs()
    {
        int purged = 0;
        for (int y = 0; y < heightTotal; y++)
            for (int x = 0; x < width; x++)
                if (grid[x, y] && !grid[x, y].gameObject) { grid[x, y] = null; purged++; }
        if (purged > 0) Debug.Log($"🧽 PurgeDeadRefs: {purged} 件掃除");
    }

    private IEnumerator AnimateBlockFall(Transform block, Vector3 startPos, Vector3 endPos, float duration)
    {
        // ★ 破棄済み（Unityの特殊nullも含む）なら即終了
        if (block == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (block == null) yield break;
            block.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (block == null) yield break;
        block.position = endPos;

        // ✅ 落下完了時にSE再生
        if (audioSource != null && blockDropSE != null)
        {
            audioSource.PlayOneShot(blockDropSE, 0.3f);
        }

    }

    private IEnumerator DelayedLineClear(float wait)
    {
        yield return new WaitForSeconds(wait);
        // ✅ DeleteFullRows() 自体が ScoreManager.AddLine(cleared) を内部で実行する
        yield return StartCoroutine(DeleteFullRows());

        // // ✅ ライン消去後に生じた空白を埋める
        // FillBlockGaps();


        // // ✅ もう一度チェック（2回目のライン消去）
        // yield return StartCoroutine(DeleteFullRows());
    }

    // GridManager 内のどこでもOK（クラス直下）
    public static class GridMath
    {
        // 盤面の原点(左下セルの左下)とセルサイズ
        public static float cell => StageSetup.blockSize; // 1f想定でも可変OK
        // public static Vector2 origin => new Vector2(offsetX, offsetY);
        // ここを offsetY でなく groundY に
        // public static Vector2 origin => new Vector2(GridManager.offsetX, StageSetup.groundY);
        public static Vector2 origin => new Vector2(StageSetup.leftLimitX, StageSetup.groundY);

        const float EPS = 1e-4f;

        // 世界座標 → グリッド整数（左下基準 / 上端誤差吸収）
        public static Vector2Int WorldToGrid(Vector2 world)
        {
            float gx = (world.x - origin.x) / cell;
            float gy = (world.y - origin.y) / cell;
            int ix = Mathf.FloorToInt(gx + EPS);
            int iy = Mathf.FloorToInt(gy + EPS);
            return new Vector2Int(ix, iy);
        }

        // グリッド→世界（セル中心）
        public static Vector2 GridToWorld(Vector2Int g)
        {
            return new Vector2(
                origin.x + (g.x + 0.5f) * cell,
                origin.y + (g.y + 0.5f) * cell
            );
        }

        // 世界座標をセル中心へスナップ
        public static Vector2 SnapWorld(Vector2 world)
        {
            return GridToWorld(WorldToGrid(world));
        }
    }

    // ★ 全ての占有セルを必ずセル中心にスナップ（アニメ無し・即時）
    public static void SnapAllOccupiedToGrid()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < heightTotal; y++)
            {
                var t = grid[x, y];
                if (t == null) continue;
                // 破棄済みも Unity の null 比較で弾ける
                Vector3 toW = GridMath.GridToWorld(new Vector2Int(x, y));
                if (t != null) t.position = toW;
            }
        }
    }


}
