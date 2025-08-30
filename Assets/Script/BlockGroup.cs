using UnityEngine;
using System.Collections.Generic;

public class BlockGroup : MonoBehaviour
{
    public float holdDropMultiplier = 2.0f; // ⬇︎押しっぱの基礎加速
    public float maxDropMultiplier = 8.0f; // 合算上限（任意）

    float baseGravityScale;      // ★ 追加：基準重力
    int lastClearedLines = -1;   // ★ 追加：基準更新用

    //「TopLine触ってないのにGameOver」の対策
    //トリガー頼みをやめて、最高子Yの監視＋数フレームの猶予に変更
    int framesOverTop = 0;
    const int OVER_FRAMES = 6; // 0.1秒相当(60fps想定)
    int ignoreSpawnFrames = 10000;           // ★スポーン直後の無視フレーム


    // public GameObject ghostPrefab;
    // private GhostBlock ghostInstance;

    //重力回転用　カーソル向き変更する
    private CameraController cameraController;


    //Hold用
    public GameObject originalPrefab; // 自分自身の元Prefabを保持
    //ゴースト用
    public GameObject ghostUnitPrefab;
    private GameObject ghostObject;
    private List<GameObject> ghostUnits = new List<GameObject>();
    public LayerMask collisionMask;

    public int gridWidth = 10;  // グリッドの幅（10マスなど）


    private Transform rotationPivot;
    private bool isSoftDropping = false;
    private float softDropLockDelay = 0.05f;
    float size = StageSetup.blockSize;
    public float fallSpeed = 2f; // 1秒に2ユニット落下

    private bool hasStopped = false;

    private float enterTime = 0f;
    private bool isTouchingGameOverLine = false;

    // GameManagerで設定しておいたラインY座標を利用
    private float gameOverY => GameManager.Instance.gameOverYThreshold;

    private float lockDelay = 0.5f;
    public float lastMoveOrRotateTime;
    private bool isTouchingGround = false;

    Rigidbody2D rb;

    void Start()
    {
        //重力反転用　CameraController
        cameraController = FindObjectOfType<CameraController>();
        //ゴースト用
        CreateGhost();

        rb = GetComponent<Rigidbody2D>();
        // if (rb != null)
        // {
        //     rb.bodyType = RigidbodyType2D.Dynamic;

        //     // ✅ GameManagerから現在のライン数に応じた重力を取得
        //     int clearedLines = GameManager.Instance.clearedLineCount;
        //     rb.gravityScale = GameManager.Instance.GetCurrentGravity(clearedLines);

        //     // rb.gravityScale = 0.1f; // 自然落下に任せる
        //     rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // }

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;

            int clearedLines = GameManager.Instance.clearedLineCount;
            baseGravityScale = GameManager.Instance.GetCurrentGravity(clearedLines); // ★ 基準を保持
            rb.gravityScale = baseGravityScale;

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        // 🔽 localPosition == (0,0) の子を中心ブロックとして取得
        foreach (Transform child in transform)
        {
            if (child.localPosition == Vector3.zero)
            {
                rotationPivot = child;
                break;
            }
        }

        if (rotationPivot == null)
        {
            Debug.LogWarning("⚠ 回転軸が見つかりませんでした（localPosition == (0,0)）");
        }
        lastMoveOrRotateTime = Time.time;

    }
    // void Update()
    // {
    //     //ゴースト用
    //     UpdateGhostPosition();

    //     // HandleInput();
    //     // 自然落下は Rigidbody2D.gravity に任せる

    //     // GameOverLineに接触して2秒経過
    //     if (isTouchingGameOverLine && Time.time - enterTime >= 2f)
    //     {
    //         Debug.Log("💥 2秒以上GameOverLineに触れた → ゲームオーバー");
    //         GameManager.Instance.TriggerGameOver();
    //         isTouchingGameOverLine = false;
    //     }



    //     // 移動や回転を押しっぱなしで更新されないとlock delayがリセットされないため、
    //     // GetKeyを追加（押しっぱなし中にもリセットする）
    //     if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) ||
    //         Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.X))
    //     {
    //         lastMoveOrRotateTime = Time.time;
    //     }

    //     //落下停止判定は、一定時間（例：0.5秒）後に確定する
    //     //その間に プレイヤーが移動 or 回転したら猶予時間をリセットする
    //     // 落下猶予処理（最後に移動処理が終わってから確定）
    //     isSoftDropping = Input.GetKey(KeyCode.DownArrow);
    //     ProcessLockDelay();
    // }
    void Update()
    {
        // ★ クリアライン数が増えたら基準重力をアップデート
        int cl = GameManager.Instance.clearedLineCount;
        if (cl != lastClearedLines)
        {
            lastClearedLines = cl;
            baseGravityScale = GameManager.Instance.GetCurrentGravity(cl);
        }

        // // ★ ここで連打倍率を適用（押しっぱ＆連打の両方に効く）
        // if (rb != null)
        // {
        //     rb.gravityScale = baseGravityScale * BlockController.SoftDropMultiplier;
        // }
        // ★ 連打倍率（BlockController側） × 押しっぱ倍率を合成
        if (rb != null)
        {
            float holdMul = (!GameManager.IsPaused && Input.GetKey(KeyCode.DownArrow)) ? holdDropMultiplier : 1f;
            float totalMul = BlockController.SoftDropMultiplier * holdMul;

            if (totalMul > maxDropMultiplier) totalMul = maxDropMultiplier;

            rb.gravityScale = baseGravityScale * totalMul;
        }

        UpdateGhostPosition();
        isSoftDropping = Input.GetKey(KeyCode.DownArrow);
        ProcessLockDelay();

        if (ignoreSpawnFrames > 0)
        {
            ignoreSpawnFrames--;
            return; // ← TopLine監視をしない
        }

        // TopLine監視（スナップ後値で判定）
        float top = float.NegativeInfinity;
        foreach (Transform c in transform)
        {
            float y = GridManager.GridMath.SnapWorld(c.position).y;
            if (y > top) top = y;
        }
        if (top > GameManager.Instance.gameOverYThreshold + 1e-4f) framesOverTop++;
        else framesOverTop = 0;

        if (framesOverTop >= OVER_FRAMES)
        {
            Debug.Log("💥 TopLine継続超過 → GameOver");
            GameManager.Instance.TriggerGameOver();
        }
    }



    public void HardDrop()
    {
        float shortestDistance = float.MaxValue;
        LayerMask layerMask = LayerMask.GetMask("Ground", "Block");
        bool hitSomething = false;

        foreach (Transform child in transform)
        {
            Collider2D col = child.GetComponent<Collider2D>();
            if (col == null) continue;

            Vector2 origin = (Vector2)child.position + Vector2.down * 0.01f; // わずかに下から出す
            float rayLength = 100f;

            // 子自身を無視する方法として RaycastAll を使い、自分以外の最初のヒットを選択
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, rayLength, layerMask);
            Debug.DrawRay(origin, Vector2.down * rayLength, Color.red, 1f);

            foreach (var hit in hits)
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                {
                    float blockHalfHeight = col.bounds.extents.y;
                    float distance = origin.y - (hit.point.y + blockHalfHeight);
                    //float distance = origin.y - hit.point.y; // ← 修正ポイント！

                    //Debug.Log($"✅ {child.name} がヒット: {hit.collider.name}");

                    if (distance < shortestDistance)
                    {
                        shortestDistance = distance;
                        hitSomething = true;
                    }

                    break; // 最初の有効なヒットだけ使う
                }
            }

            if (!hitSomething)
            {
                Debug.LogWarning($"⚠ {child.name} は有効なヒット先がありませんでした");
            }
        }

        // 実際に落下させる
        if (hitSomething && shortestDistance < float.MaxValue)
        {
            transform.position -= new Vector3(0, shortestDistance, 0);
            // SnapToGrid(); // ← ここで吸着
            transform.position = GridManager.GridMath.SnapWorld(transform.position);
            OnHardDropLanding();
        }
        else
        {
            Debug.LogWarning("⚠ HardDrop: 有効なヒット先が見つかりませんでした");
        }
    }


    void OnHardDropLanding()
    {
        if (hasStopped) return;
        hasStopped = true;

        SnapToGrid();

        // Rigidbody2D を Static に変更
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

        // タグとレイヤーを Block に設定（レイヤーは衝突検出に重要）
        gameObject.tag = "Block";
        gameObject.layer = LayerMask.NameToLayer("Block");

        // 子ブロックにも Collider と Layer を設定（保険）
        foreach (Transform child in transform)
        {
            if (child.GetComponent<Collider2D>() == null)
            {
                child.gameObject.AddComponent<BoxCollider2D>();
            }

            child.gameObject.layer = LayerMask.NameToLayer("Block");
        }

        LockBlock();     // グリッド登録＆行消去チェック
        DeleteGhost();   // ゴースト削除

        // ✅ BlockControllerも停止（入力を無効化）
        BlockController controller = GetComponent<BlockController>();
        if (controller != null) controller.enabled = false;

        enabled = false; // このブロックのUpdateを止める
    }




    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("GameOverLine"))
        {
            enterTime = Time.time;
            isTouchingGameOverLine = true;
        }
    }
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("GameOverLine"))
        {
            isTouchingGameOverLine = false;
        }
    }

    public bool TryRotate(float angle)
    {

        if (rotationPivot == null) return false;

        Vector3 pivotPos = rotationPivot.position;

        // ① まずはその場で回転だけ試す（Kickなし）
        transform.RotateAround(pivotPos, Vector3.forward, angle);
        Physics2D.SyncTransforms();

        if (!IsCollidingWithWallOrBlock())
        {
            // 成功！そのままでOK
            SnapToGrid(); // ← ここで吸着
            ClampInsideStage();
            lastMoveOrRotateTime = Time.time;  // ✅ 成功したときだけ更新
            return true;
        }

        // ② 失敗したら元に戻して、Kick処理を試す
        transform.RotateAround(pivotPos, Vector3.forward, -angle);
        Physics2D.SyncTransforms();

        List<Vector3> kickOffsets = GenerateKickOffsets();

        foreach (var offset in kickOffsets)
        {
            // 試しにオフセット＋回転
            transform.position += offset;
            transform.RotateAround(pivotPos + offset, Vector3.forward, angle);
            Physics2D.SyncTransforms();

            if (!IsCollidingWithWallOrBlock())
            {
                // キック成功！この位置で確定
                SnapToGrid(); // ← ここで吸着
                ClampInsideStage();
                lastMoveOrRotateTime = Time.time;  // ✅ 成功したときだけ更新
                return true;
            }

            // 失敗 → 戻す
            transform.RotateAround(pivotPos + offset, Vector3.forward, -angle);
            transform.position -= offset;
            Physics2D.SyncTransforms();
        }

        // ③ 全て失敗 → 回転しない
        Debug.Log("❌ 回転もキックも失敗（壁 or 他ブロックに衝突）");
        return false;
    }

    bool IsCollidingWithWallOrBlock()
    {
        LayerMask mask = LayerMask.GetMask("Ground", "Block", "Wall");

        foreach (Transform child in transform)
        {
            Collider2D col = child.GetComponent<Collider2D>();
            if (col == null) continue;

            Vector2 center = col.bounds.center;
            // Vector2 size = col.bounds.size * 1.0f;
            Vector2 size = col.bounds.size * 0.9f;  // ← 誤判定を減らすために縮小

            // 子ブロックの位置・サイズを取得して判定
            //Collider2D[] hits = Physics2D.OverlapBoxAll(col.bounds.center, col.bounds.size, 0f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, mask);

            foreach (var hit in hits)
            {
                // Debug.Log($"🟩 Hit: {hit.gameObject.name}, Layer: {LayerMask.LayerToName(hit.gameObject.layer)}");
                if (hit == col) continue; // 自分自身のColliderは無視
                if (hit.transform.IsChildOf(transform)) continue; // 同じBlockGroup内も無視

                // ✅ 追加チェック：Staticなブロックや地面、壁
                Rigidbody2D rb = hit.attachedRigidbody;
                if (hit.CompareTag("Ground") || hit.CompareTag("Wall") || (rb == null || rb.bodyType == RigidbodyType2D.Static))
                {
                    // Debug.Log($"🟥 衝突: {hit.name} による回転ブロックの干渉");
                    return true; // 衝突あり
                }
            }
        }
        return false;
    }

    void ProcessLockDelay()
    {
        HitBelowType hit = GetHitBelow();
        // Debug.Log($"🔍 HitBelow 結果: {hit}");

        // if (hit == HitBelowType.Ground)
        if (hit == HitBelowType.Ground || hit == HitBelowType.StaticBlock)
        {
            //     if (IsGroundJustBelow())
            // {

            if (!isTouchingGround)
            {
                isTouchingGround = true;
                lastMoveOrRotateTime = Time.time;
                //Debug.Log($"🟡 Groundに初接地: {Time.time}");
            }

            // 1秒以上操作されていなければロック
            float delay = isSoftDropping ? softDropLockDelay : lockDelay;
            float elapsed = Time.time - lastMoveOrRotateTime;

            // Debug.Log($"⏱ 経過時間: {elapsed:F2}秒 / 必要: {delay}秒");

            if (elapsed >= delay)
            {
                // Debug.Log("✅ ロック条件満たした → StopFalling()");
                SnapToGrid();          // 👈 ここで吸着
                OnHardDropLanding(); // ← StopFalling() ではなくこっち！
            }
        }
        else
        {
            if (isTouchingGround)
            {
                Debug.Log("🔁 Groundから離れたのでリセット");
            }
            isTouchingGround = false;
        }
    }



    // void SnapToGrid()
    // {
    //     Vector3 pos = transform.position;
    //     float snapX = Mathf.Round(pos.x * 2f) / 2f;
    //     float snapY = Mathf.Round(pos.y * 2f) / 2f;
    //     transform.position = new Vector3(snapX, snapY, pos.z);
    // }
    void SnapToGrid()
    {
        transform.position = GridManager.GridMath.SnapWorld(transform.position);
    }



    enum HitBelowType { None, Ground, StaticBlock }

    HitBelowType GetHitBelow()
    {
        LayerMask mask = LayerMask.GetMask("Ground", "Block");
        float rayLength = 0.6f;

        foreach (Transform child in transform)
        {
            Vector2 origin = child.position;

            // 🔍 Rayの可視化とログ
            Debug.DrawRay(origin, Vector2.down * rayLength, Color.red, 1f);
            // Debug.Log($"🧪 Raycast from {child.name} at {origin}");

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, rayLength, mask);
            // Debug.Log($"🔎 {child.name} → Hit数: {hits.Length}");

            float nearest = float.MaxValue;
            HitBelowType result = HitBelowType.None;

            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    // Debug.Log($"🟥 無視: 自分自身 {hit.collider.name}");
                    continue;
                }

                GameObject hitObj = hit.collider.gameObject;
                float distance = hit.distance;
                string tag = hitObj.tag;
                string layerName = LayerMask.LayerToName(hitObj.layer);

                // Debug.Log($"🎯 Hit! Object={hitObj.name}, Tag={tag}, Layer={layerName}, Distance={distance}");

                if (distance < nearest)
                {
                    nearest = distance;

                    if (tag == "Ground")
                    {
                        result = HitBelowType.Ground;
                        // Debug.Log($"✅ 判定: Ground に接触！");
                    }
                    else if (tag == "Block")
                    {
                        Rigidbody2D rb = hit.collider.attachedRigidbody;
                        if (rb != null && rb.bodyType == RigidbodyType2D.Static)
                        {
                            result = HitBelowType.StaticBlock;
                            // Debug.Log($"🧱 判定: Static Block に接触！");
                        }
                        else
                        {
                            // Debug.Log($"⚠️ Blockだけど Static ではない → 無視");
                        }
                    }
                }
            }

            if (result != HitBelowType.None) return result;
        }

        return HitBelowType.None;
    }

    // void LockBlock()
    // {
    //     // Debug.Log($"🧩 登録開始: {name}");
    //     foreach (Transform child in transform)
    //     {
    //         Vector2 snappedPos = GridManager.RoundVec2(child.position); // ← 0.5単位にスナップ
    //         int x = (int)(snappedPos.x - GridManager.offsetX);
    //         int y = (int)(snappedPos.y - GridManager.offsetY);

    //         // ✅ TopLine（高さ）を超えたかチェック
    //         if (child.position.y > GameManager.Instance.gameOverYThreshold)
    //         {
    //             Debug.LogWarning($"⚠️ TopLine超え → GameOver! worldY: {child.position.y:F2} > Threshold: {GameManager.Instance.gameOverYThreshold:F2}");
    //             GameManager.Instance.TriggerGameOver();
    //             return; // 早期リターンして以降の処理を止める
    //         }

    //         if (x >= 0 && x < GridManager.width && y >= 0 && y < GridManager.height)
    //         {
    //             GridManager.grid[x, y] = child;
    //         }
    //         else
    //         {
    //             Debug.LogWarning($"⚠️ 無効な座標: ({x},{y}) from world({child.position.x},{child.position.y})");

    //             // // ✅ 範囲外 → GameOverとして処理
    //             // GameManager.Instance.TriggerGameOver();
    //         }
    //     }

    //     // Debug.Log("🧩 DeleteFullRows 呼び出し");
    //     // GridManager.DeleteFullRows();
    //     StartCoroutine(GridManager.DeleteFullRows());

    //     GameManager.Instance.SpawnNewBlock();
    //     enabled = false;

    //     for (int y = 0; y < GridManager.height; y++)
    //     {
    //         string row = $"Row {y}: ";
    //         for (int x = 0; x < GridManager.width; x++)
    //         {
    //             row += GridManager.grid[x, y] != null ? "■" : "□";
    //         }
    //         //Debug.Log(row);
    //     }
    //     //GameManager.Instance.hasHeldThisTurn = false; // ← StopFalling や LockBlock 内
    // }

    void LockBlock()
    {
        foreach (Transform child in transform)
        {
            // まずは TopLine（ワールドY）チェックを「スナップ後」に実施
            Vector2 snappedW = GridManager.GridMath.SnapWorld(child.position);
            if (snappedW.y > GameManager.Instance.gameOverYThreshold + 1e-4f)
            {
                Debug.LogWarning($"⚠️ TopLine超え → GameOver  worldY={snappedW.y:F3}  thr={GameManager.Instance.gameOverYThreshold:F3}");
                GameManager.Instance.TriggerGameOver();
                return;
            }

            // グリッド登録
            var g = GridManager.GridMath.WorldToGrid(snappedW);
            if (g.x >= 0 && g.x < GridManager.width && g.y >= 0 && g.y < GridManager.heightTotal)
            {
                GridManager.grid[g.x, g.y] = child;
            }
            else
            {
                Debug.LogWarning($"⚠️ 無効セル: ({g.x},{g.y}) world=({snappedW.x:F2},{snappedW.y:F2})");
                // ここではGameOverにせず無視（はみ出しはClamp/Snapの責務）
            }
        }

        StartCoroutine(GridManager.DeleteFullRows());
        GameManager.Instance.SpawnNewBlock();
        enabled = false;
    }

    private List<Vector3> GenerateKickOffsets()
    {
        List<Vector3> offsets = new List<Vector3>();

        // 優先順位：中心から近い順に±x, ±yを混合
        int[] range = { 0, 1, 2, 3 };
        foreach (int dx in range)
        {
            foreach (int dy in range)
            {
                if (dx == 0 && dy == 0) continue;

                // 上方向を除外（dy > 0 を無視）
                if (dy > 0) continue;

                offsets.Add(new Vector3(dx, dy));    // 右下 or 右
                offsets.Add(new Vector3(-dx, dy));   // 左下 or 左
                offsets.Add(new Vector3(dx, 0));     // 右
                offsets.Add(new Vector3(-dx, 0));    // 左
                offsets.Add(new Vector3(0, -dy));    // 下


            }
        }

        return offsets;
    }

    // void ClampInsideStage()
    // {
    //     float leftLimit = StageSetup.leftLimitX;
    //     float rightLimit = StageSetup.rightLimitX;
    //     float bottomLimit = StageSetup.groundY;

    //     float minX = float.MaxValue;
    //     float maxX = float.MinValue;
    //     float minY = float.MaxValue;

    //     foreach (Transform child in transform)
    //     {
    //         Vector2 pos = child.position;
    //         if (pos.x < minX) minX = pos.x;
    //         if (pos.x > maxX) maxX = pos.x;
    //         if (pos.y < minY) minY = pos.y;
    //     }

    //     float moveX = 0f;
    //     float moveY = 0f;

    //     if (minX < leftLimit)
    //     {
    //         moveX = leftLimit - minX;
    //     }
    //     else if (minX > leftLimit && minX - leftLimit < StageSetup.blockSize)
    //     {
    //         // ← この行が重要！1マスだけ左に空いてる場合、吸着補正
    //         moveX = leftLimit - minX;
    //     }

    //     if (maxX > rightLimit)
    //     {
    //         moveX = rightLimit - maxX;
    //     }

    //     if (minY < bottomLimit)
    //     {
    //         moveY = bottomLimit - minY;
    //     }

    //     if (moveX != 0f || moveY != 0f)
    //     {
    //         transform.position += new Vector3(moveX, moveY, 0);
    //         // Debug.Log($"🛠 ClampInsideStage: 調整移動 x={moveX:F2}, y={moveY:F2}");
    //     }

    //     SnapToGrid();
    // }
    void ClampInsideStage()
    {
        float left = StageSetup.leftLimitX;
        float right = StageSetup.rightLimitX;
        float bottom = StageSetup.groundY;
        const float EPS = 1e-4f;

        float minBx = float.MaxValue;
        float maxBx = float.MinValue;
        float minBy = float.MaxValue;

        foreach (Transform child in transform)
        {
            var col = child.GetComponent<Collider2D>();
            Bounds b = col ? col.bounds : new Bounds(child.position, Vector3.zero);

            if (b.min.x < minBx) minBx = b.min.x;
            if (b.max.x > maxBx) maxBx = b.max.x;
            if (b.min.y < minBy) minBy = b.min.y;
        }

        // 左右・下の制約を同時に満たす量を解く
        float shiftX = 0f;
        if (minBx < left - EPS) shiftX += (left - minBx);
        if (maxBx + shiftX > right + EPS) shiftX += (right - (maxBx + shiftX));

        float shiftY = 0f;
        if (minBy < bottom - EPS) shiftY += (bottom - minBy);

        if (shiftX != 0f || shiftY != 0f)
        {
            transform.position += new Vector3(shiftX, shiftY, 0f);
            Physics2D.SyncTransforms();

            // 最後にセル中心へ吸着（基準は↑①で統一済み）
            transform.position = GridManager.GridMath.SnapWorld(transform.position);
            Physics2D.SyncTransforms();
        }
    }


    void CreateGhost()
    {
        if (ghostObject != null)
        {
            Destroy(ghostObject); // 前回のを消す
            ghostUnits.Clear();   // リストもクリア
        }

        ghostObject = new GameObject("GhostBlock");
        ghostObject.layer = LayerMask.NameToLayer("Ghost"); // レイヤー設定（任意）

        foreach (Transform child in transform)
        {
            GameObject ghostUnit = Instantiate(ghostUnitPrefab, ghostObject.transform);
            // 位置を一致させる
            ghostUnit.transform.localPosition = child.localPosition;

            // ✅ 回転も一致させる
            ghostUnit.transform.localRotation = child.localRotation;

            // Ghost用に色のAlphaを強制設定（保険）
            var sr = ghostUnit.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.3f;
                sr.color = c;
            }

            ghostUnits.Add(ghostUnit);
        }
    }

    void UpdateGhostPosition()
    {
        if (ghostObject == null) return;

        float dropDistance = CalculateGhostDropDistance();
        ghostObject.transform.position = transform.position - new Vector3(0, dropDistance, 0);
        ghostObject.transform.rotation = transform.rotation;
    }

    float CalculateGhostDropDistance()
    {
        float shortestDistance = float.MaxValue;
        LayerMask layerMask = LayerMask.GetMask("Ground", "Block");

        foreach (Transform child in transform)
        {
            Collider2D col = child.GetComponent<Collider2D>();
            if (col == null) continue;

            Vector2 origin = (Vector2)child.position + Vector2.down * 0.01f;
            float rayLength = 100f;

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, rayLength, layerMask);

            foreach (var hit in hits)
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                {
                    float blockHalfHeight = col.bounds.extents.y;
                    float distance = origin.y - (hit.point.y + blockHalfHeight);

                    if (distance < shortestDistance)
                    {
                        shortestDistance = distance;
                    }

                    break;
                }
            }
        }

        return shortestDistance;
    }
    public void DeleteGhost()
    {
        if (ghostObject != null)
        {
            Destroy(ghostObject);
            ghostObject = null;
            ghostUnits.Clear(); // リストもクリア
        }
    }

    // public bool TryMove(Vector2 direction)
    // {
    //     Vector3 originalPosition = transform.position;
    //     transform.position += (Vector3)direction;

    //     Physics2D.SyncTransforms(); // ← コリジョン更新

    //     bool isBlocked = IsCollidingWithWallOrBlock();

    //     if (isBlocked)
    //     {
    //         transform.position = originalPosition; // 元に戻す
    //         return false;
    //     }

    //     SnapToGrid();        // ← 位置を吸着（必須）
    //     ClampInsideStage();  // ← ステージ内に収める（任意）
    //     return true;
    // }
    public bool TryMove(Vector2 direction)
    {
        Vector3 original = transform.position;
        transform.position += (Vector3)direction;
        transform.position = GridManager.GridMath.SnapWorld(transform.position);

        Physics2D.SyncTransforms();
        if (IsCollidingWithWallOrBlock())
        {
            transform.position = original;
            return false;
        }
        ClampInsideStage();
        return true;
    }

}