using UnityEngine;

public class StageSetup : MonoBehaviour
{

    public static StageSizeType stageSizeType;


    public Transform gameOverLine;  // ← InspectorでTopLineをアサイン

    public Transform leftWall;
    public Transform rightWall;
    public Transform ground;
    public static float groundY;


    public float wallThickness = 1f;  // 壁の太さ
    public float groundHeight = 1f;   // 地面の厚み
    public static float blockSize = 1f;      // 1マスのサイズ

    public int blockWidth = 10;       // 横マス数
    public int blockHeight = 20;      // 縦マス数

    public static float leftLimitX;
    public static float rightLimitX;

    void Start()
    {
        var stage = GameData.selectedStage;

        // GameDataからサイズ反映（これが最初！）
        blockWidth = stage.gridWidth;
        blockHeight = stage.gridHeight;
        GridManager.ResizeGrid(blockWidth, blockHeight);

        // // その他ステージ構築処理
        // GridManager.offsetX = 2;
        // GridManager.offsetY = 5;

        SetupStageBounds();
        AdjustCamera();
        SetUpTopLine();
        SetUpSpawnPoint();

        // 残りの設定はGameManager側に通知
        // BlockFactory.SetBlockKindCount(stage.blockKindCount);
        GravityController.SetGravityType(stage.gravityType);
        // GameManager.Instance.SetClearLineTarget(stage.clearLineCount);
    }
    void SetupStageBounds()
    {
        float halfWidth = Camera.main.orthographicSize * Camera.main.aspect;
        float stageWidth = blockWidth * blockSize;
        float stageHeight = blockHeight * blockSize;

        float xOffset = blockSize / 2f;
        float xShift = blockSize * 7f;
        float yOffset = 15f;

        float stageLeft = -stageWidth / 2f - xOffset + xShift;
        float stageRight = stageWidth / 2f + xOffset + xShift;

        leftWall.position = new Vector3(stageLeft - wallThickness / 2f + 0.5f, yOffset, 0f);
        rightWall.position = new Vector3(stageRight - wallThickness / 2f + 0.5f, yOffset, 0f);

        leftWall.localScale = new Vector3(wallThickness, stageHeight, 1f);
        rightWall.localScale = new Vector3(wallThickness, stageHeight, 1f);

        float groundYLocal = -stageHeight / 2f;
        ground.position = new Vector3(-xOffset + xShift + 0.5f, groundYLocal - groundHeight / 2f + yOffset, 0f);
        ground.localScale = new Vector3(stageWidth + wallThickness * 2f, groundHeight, 1f);

        groundY = ground.position.y + (ground.localScale.y / 2f);

        leftLimitX = leftWall.position.x + wallThickness / 2f;
        rightLimitX = rightWall.position.x - wallThickness / 2f;
    }

    void AdjustCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        float stageWidth = blockWidth * blockSize;
        float stageHeight = blockHeight * blockSize;
        var sizing = ResolveStageCameraSizing(stageHeight);

        // 必要なカメラのサイズ（高さ方向が基準）
        float targetHeight = (stageHeight / 2f) + sizing.padding;
        float targetWidth = (stageWidth / cam.aspect / 2f) + sizing.padding;
        cam.orthographicSize = Mathf.Max(targetHeight, targetWidth, sizing.referenceSize);

        // カメラの位置を中央に（Y方向は上にオフセットを考慮）
        float xOffset = blockSize * 7f; // すでに壁に合わせてステージを右にずらしてる
        float xCenter = xOffset;
        float yOffset = 15f;
        float yCenter = yOffset;

        cam.transform.position = new Vector3(xCenter, yCenter, -10f);
    }

    private struct StageCameraSizing
    {
        public float padding;
        public float referenceSize;
    }

    StageCameraSizing ResolveStageCameraSizing(float stageHeight)
    {
        const float basePadding = 1.5f; // どのステージでも最低限確保する余白
        float referenceSize = GetStageReferenceCameraSize();
        float halfHeight = stageHeight / 2f;

        float padding = Mathf.Max(referenceSize - halfHeight, basePadding);

        return new StageCameraSizing
        {
            padding = padding,
            referenceSize = Mathf.Max(referenceSize, halfHeight + basePadding)
        };
    }

    float GetStageReferenceCameraSize()
    {
        if (blockWidth == 6 && blockHeight == 12)
            return 12.5f;
        if (blockWidth == 10 && blockHeight == 20)
            return 20f;
        if (blockWidth == 20 && blockHeight == 40)
            return 40f;
        if (blockWidth == 10 && blockHeight == 10)
            return 14f;
        if (blockWidth == 20 && blockHeight == 20)
            return 25f;

        return 22f; // ← 保険：中間サイズ（未定義サイズ用）
    }

    void SetUpTopLine()
    {
        float stageTopY = rightWall.position.y + (rightWall.localScale.y / 2f);
        float groundCenterX = ground.position.x;
        float groundWidth = ground.localScale.x;

        gameOverLine.position = new Vector3(groundCenterX, stageTopY, 0f);
        gameOverLine.localScale = new Vector3(groundWidth, 0.1f, 1f);

        // ゲームオーバー判定用YをGameManagerに通知（任意）
        if (GameManager.Instance != null)
        {
            GameManager.Instance.gameOverYThreshold = stageTopY;
        }
    }

    void SetUpSpawnPoint()
    {
        if (GameManager.Instance == null) return;

        // ステージの中央X座標（左右の壁の中心）
        float centerX = (leftWall.position.x + rightWall.position.x) / 2f;

        // ステージの最上部Y座標（壁の上端）
        float wallTopY = rightWall.position.y + (rightWall.localScale.y / 2f);

        // スポーン位置を設定
        GameManager.Instance.spawnPoint.position = new Vector3(centerX + 0.5f, wallTopY, 0f);

        // 初期ブロックを生成（任意：GameManager側で呼びたければ省略OK）
        // GameManager.Instance.SpawnNewBlock();
    }
    public static class GravityController
    {
        public static void SetGravityType(string type)
        {
            // Debug.Log($"重力タイプを {type} に設定しました（仮）");
            // 実際の物理設定などのロジックをここに追加
        }
    }

    public enum StageSizeType
    {
        Mini,
        Normal,
        SquareSmall,
        Huge,
        SquareLarge
    }

    // public static void GetWallLimits(out float leftLimit, out float rightLimit)
    // {
    //     switch (stageSizeType)
    //     {
    //         case StageSizeType.Mini:
    //             leftLimit = 4f;
    //             rightLimit = 10f;
    //             break;
    //         case StageSizeType.Normal:
    //         case StageSizeType.SquareSmall:
    //             leftLimit = 2f;
    //             rightLimit = 12f;
    //             break;
    //         case StageSizeType.Huge:
    //         case StageSizeType.SquareLarge:
    //             leftLimit = -3f;
    //             rightLimit = 17f;
    //             break;
    //         default:
    //             leftLimit = 0f;
    //             rightLimit = 10f;
    //             break;
    //     }
    // }

}
