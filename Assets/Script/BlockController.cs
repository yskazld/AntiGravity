using UnityEngine;

public class BlockController : MonoBehaviour
{

    //押しっぱで、ブロックが下がるためのパラメータ
    [SerializeField] bool useHoldAutoRepeat = true; // 両方速すぎるなら false 推奨
    [SerializeField] float downInitialDelay = 0.12f; // 押し始め→最初の繰り返しまで
    [SerializeField] float downRepeatMin = 0.05f; // 最速間隔
    [SerializeField] float downRepeatMax = 0.12f; // 最遅間隔

    float nextDownAt = 0f;
    bool downHeld = false;

    // ▼ 連打 → 速度倍率
    public static float SoftDropMultiplier { get; private set; } = 1f;

    [SerializeField] private float downTapWindow = 0.5f;   // この秒数以内に再タップで加速
    [SerializeField] private float addPerTap = 0.75f;    // 1回の連打で増える倍率
    [SerializeField] private float maxMultiplier = 6f;     // 上限
    [SerializeField] private float decayPerSec = 1.5f;     // 連打が止まると毎秒これだけ1へ戻る

    private float lastDownTapTime = -999f;

    private CameraController cameraController;
    private BlockGroup blockGroup;

    public static BlockController current;

    void Awake()
    {
        current = this;
    }

    void Start()
    {
        cameraController = FindObjectOfType<CameraController>();
        blockGroup = GetComponent<BlockGroup>();
    }

    // void Update()
    // {
    //     if (GameManager.IsPaused) return; // ★ ClearPanel中は入力を無視

    //     if (Input.GetKeyDown(KeyCode.LeftArrow)) HandleDirectionalKey(Vector2.left, CameraController.GravityDirection.Left);
    //     if (Input.GetKeyDown(KeyCode.RightArrow)) HandleDirectionalKey(Vector2.right, CameraController.GravityDirection.Right);
    //     if (Input.GetKeyDown(KeyCode.UpArrow)) HandleDirectionalKey(Vector2.up, CameraController.GravityDirection.Up);
    //     if (Input.GetKeyDown(KeyCode.DownArrow)) HandleDirectionalKey(Vector2.down, CameraController.GravityDirection.Down);

    //     if (Input.GetKeyDown(KeyCode.C)) OnPressHold();
    //     if (Input.GetKeyDown(KeyCode.Z)) OnPressRotateLeft();
    //     if (Input.GetKeyDown(KeyCode.X)) OnPressRotateRight();
    // }
    void Update()
    {
        if (GameManager.IsPaused) return; // ★ ポーズ中は無視

        // DownArrow: 押した瞬間
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            HandleDirectionalKey(Vector2.down, CameraController.GravityDirection.Down); // 1ステップ即時
            downHeld = true;
            nextDownAt = Time.time + downInitialDelay;
            // 連打倍率ロジックを使っている場合はここで Bump してもOK（任意）
            // BumpSoftDropOnTap();
        }

        // DownArrow: 押しっぱ中の自動リピート
        if (useHoldAutoRepeat && Input.GetKey(KeyCode.DownArrow))
        {
            // SoftDropMultiplier が大きいほど繰り返し間隔を短くする
            float mul = Mathf.Max(1f, SoftDropMultiplier);
            float interval = Mathf.Lerp(downRepeatMax, downRepeatMin, Mathf.Clamp01((mul - 1f) / 5f));
            // 例: mul=1 → max, mul=6 → min

            if (Time.time >= nextDownAt)
            {
                HandleDirectionalKey(Vector2.down, CameraController.GravityDirection.Down);
                nextDownAt = Time.time + interval;
            }
        }

        if (Input.GetKeyUp(KeyCode.DownArrow))
        {
            downHeld = false;
        }
        
        // ▼ 連打が止まったら徐々に倍率を1へ戻す
        if (SoftDropMultiplier > 1f && (Time.time - lastDownTapTime) > downTapWindow)
        {
            SoftDropMultiplier = Mathf.Max(1f, SoftDropMultiplier - decayPerSec * Time.deltaTime);
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow)) HandleDirectionalKey(Vector2.left, CameraController.GravityDirection.Left);
        if (Input.GetKeyDown(KeyCode.RightArrow)) HandleDirectionalKey(Vector2.right, CameraController.GravityDirection.Right);
        if (Input.GetKeyDown(KeyCode.UpArrow)) HandleDirectionalKey(Vector2.up, CameraController.GravityDirection.Up);

        // if (Input.GetKeyDown(KeyCode.DownArrow))
        // {
        //     HandleDirectionalKey(Vector2.down, CameraController.GravityDirection.Down);
        //     BumpSoftDropOnTap(); // ★ 連打で倍率アップ
        // }

        if (Input.GetKeyDown(KeyCode.C)) OnPressHold();
        if (Input.GetKeyDown(KeyCode.Z)) OnPressRotateLeft();
        if (Input.GetKeyDown(KeyCode.X)) OnPressRotateRight();
    }

    /// <summary>
    /// 押された方向が現在の落下方向の「反対」ならHardDrop
    /// </summary>
    private void HandleDirectionalKey(Vector2 logicalDir, CameraController.GravityDirection keyDir)
    {
        // 現在の重力方向
        var fallDir = cameraController.currentDirection;

        // このキーが反対方向か判定
        bool isOpposite =
            (fallDir == CameraController.GravityDirection.Down && keyDir == CameraController.GravityDirection.Up) ||
            (fallDir == CameraController.GravityDirection.Up && keyDir == CameraController.GravityDirection.Down) ||
            (fallDir == CameraController.GravityDirection.Left && keyDir == CameraController.GravityDirection.Right) ||
            (fallDir == CameraController.GravityDirection.Right && keyDir == CameraController.GravityDirection.Left);

        if (isOpposite)
        {
            blockGroup.HardDrop();
        }
        else
        {
            Vector2 mappedInput = cameraController.TransformInput(logicalDir);
            if (blockGroup.TryMove(mappedInput))
            {
                blockGroup.lastMoveOrRotateTime = Time.time;
            }
        }
    }

    public void OnPressRotateLeft() => blockGroup.TryRotate(90f);
    public void OnPressRotateRight() => blockGroup.TryRotate(-90f);

    public void OnPressHold()
    {
        bool didHold = GameManager.Instance.HoldCurrentBlock();
        if (didHold) blockGroup.DeleteGhost();
    }

    // UIボタン用
    public void OnPressMoveLeft() => HandleDirectionalKey(Vector2.left, CameraController.GravityDirection.Left);
    public void OnPressMoveRight() => HandleDirectionalKey(Vector2.right, CameraController.GravityDirection.Right);
    public void OnPressMoveDown() => HandleDirectionalKey(Vector2.down, CameraController.GravityDirection.Down);
    public void OnPressMoveUp() => HandleDirectionalKey(Vector2.up, CameraController.GravityDirection.Up);

    public static void ResetSoftDrop()
    {
        SoftDropMultiplier = 1f;
    }

    private void BumpSoftDropOnTap()
    {
        float now = Time.time;

        // 連打判定：前回から downTapWindow 以内なら加速を上積み、超えてたらリセット気味に
        if (now - lastDownTapTime <= downTapWindow)
            SoftDropMultiplier = Mathf.Min(maxMultiplier, SoftDropMultiplier + addPerTap);
        else
            SoftDropMultiplier = Mathf.Min(maxMultiplier, 1f + addPerTap);

        lastDownTapTime = now;

        // Debug.Log($"⬇️ SoftDrop x{SoftDropMultiplier:F2}");
    }
}


// using UnityEngine;

// public class BlockController : MonoBehaviour
// {
//     private CameraController cameraController;
//     private BlockGroup blockGroup;

//     public static BlockController current;

//     void Awake()
//     {
//         current = this;
//     }

//     void Start()
//     {
//         cameraController = FindObjectOfType<CameraController>();
//         blockGroup = GetComponent<BlockGroup>();
//     }

//     void Update()
//     {
//         // 方向キーは全部「論理方向」で受ける
//         if (Input.GetKeyDown(KeyCode.LeftArrow)) HandleDirectionalKey(Vector2.left);
//         if (Input.GetKeyDown(KeyCode.RightArrow)) HandleDirectionalKey(Vector2.right);
//         if (Input.GetKeyDown(KeyCode.UpArrow)) HandleDirectionalKey(Vector2.up);
//         if (Input.GetKeyDown(KeyCode.DownArrow)) HandleDirectionalKey(Vector2.down);

//         if (Input.GetKeyDown(KeyCode.C)) OnPressHold();
//         if (Input.GetKeyDown(KeyCode.Z)) OnPressRotateLeft();
//         if (Input.GetKeyDown(KeyCode.X)) OnPressRotateRight();
//     }

//     // ★コア判定：反重力キーならHardDrop、そうでなければ移動
//     private void HandleDirectionalKey(Vector2 logicalDir)
//     {
//         Vector2 fallDirWorld = cameraController.TransformInput(Vector2.down); // 現在の落下方向(ワールド)
//         Vector2 pressedWorld = cameraController.TransformInput(logicalDir);   // 押したキーのワールド方向

//         // ほぼ逆向きならHardDrop（ドット積が -1 に近い）
//         bool isOppositeToFall = Vector2.Dot(pressedWorld.normalized, fallDirWorld.normalized) < -0.99f;

//         if (isOppositeToFall)
//         {
//             blockGroup.HardDrop();
//         }
//         else
//         {
//             if (blockGroup.TryMove(pressedWorld))
//             {
//                 blockGroup.lastMoveOrRotateTime = Time.time;
//             }
//         }
//     }

//     public void OnPressRotateLeft() => blockGroup.TryRotate(90f);
//     public void OnPressRotateRight() => blockGroup.TryRotate(-90f);

//     public void OnPressHold()
//     {
//         bool didHold = GameManager.Instance.HoldCurrentBlock();
//         if (didHold) blockGroup.DeleteGhost();
//     }

//     // UIボタン用：全部同じ判定に通す（重力回転しても挙動が一致）
//     public void OnPressMoveLeft() => HandleDirectionalKey(Vector2.left);
//     public void OnPressMoveRight() => HandleDirectionalKey(Vector2.right);
//     public void OnPressMoveDown() => HandleDirectionalKey(Vector2.down);
//     public void OnPressMoveUp() => HandleDirectionalKey(Vector2.up);
// }


// // using UnityEngine;

// // public class BlockController : MonoBehaviour
// // {
// //     private CameraController cameraController;
// //     private BlockGroup blockGroup;

// //     public static BlockController current; // ← これがポイント！

// //     void Awake()
// //     {
// //         current = this; // 最後に出現したBlockControllerを登録
// //     }

// //     void Start()
// //     {
// //         cameraController = FindObjectOfType<CameraController>();
// //         blockGroup = GetComponent<BlockGroup>();
// //     }

// //     void Update()
// //     {
// //         if (Input.GetKeyDown(KeyCode.LeftArrow)) OnPressMoveLeft();
// //         if (Input.GetKeyDown(KeyCode.RightArrow)) OnPressMoveRight();
// //         if (Input.GetKeyDown(KeyCode.DownArrow)) OnPressMoveDown();
// //         if (Input.GetKeyDown(KeyCode.UpArrow)) OnPressHardDrop();
// //         if (Input.GetKeyDown(KeyCode.C)) OnPressHold();
// //         if (Input.GetKeyDown(KeyCode.Z)) OnPressRotateLeft();
// //         if (Input.GetKeyDown(KeyCode.X)) OnPressRotateRight();
// //     }

// //     public void OnPressMove(Vector2 input)
// //     {
// //         Vector2 mappedInput = cameraController.TransformInput(input);
// //         if (blockGroup.TryMove(mappedInput))
// //         {
// //             blockGroup.lastMoveOrRotateTime = Time.time;
// //         }
// //     }

// //     public void OnPressRotateLeft() => blockGroup.TryRotate(90f);
// //     public void OnPressRotateRight() => blockGroup.TryRotate(-90f);
// //     public void OnPressHardDrop() => blockGroup.HardDrop();

// //     public void OnPressHold()
// //     {
// //         bool didHold = GameManager.Instance.HoldCurrentBlock();
// //         if (didHold) blockGroup.DeleteGhost();
// //     }

// //     // UIボタン用ラッパー
// //     public void OnPressMoveLeft() => OnPressMove(Vector2.left);
// //     public void OnPressMoveRight() => OnPressMove(Vector2.right);
// //     public void OnPressMoveDown() => OnPressMove(Vector2.down);
// // }
