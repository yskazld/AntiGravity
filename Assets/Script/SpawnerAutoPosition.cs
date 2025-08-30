using UnityEngine;

public class SpawnerAutoPosition : MonoBehaviour
{
    [Header("各ステージサイズごとの座標")]
    public Vector2 normalPos = new Vector2(7.1f, 25.4f); // ノーマル
    public Vector2 squareSmallPos = new Vector2(7.1f, 20.55f); // スクエア(小)
    public Vector2 squareLargePos = new Vector2(7.1f, 25.4f);   // スクエア(大)
    public Vector2 hugePos = new Vector2(7.1f, 36.0f);   // ヒュージ（※必要なら調整）

    void Start()
    {
        // 念のため1フレーム待つと、他の初期化（StageSetup等）後に確実に適用されます
        StartCoroutine(ApplyNextFrame());
    }

    System.Collections.IEnumerator ApplyNextFrame()
    {
        yield return null;
        Apply();
    }

    public void Apply()
    {
        Vector2 pos;

        switch (StageSetup.stageSizeType)
        {
            case StageSetup.StageSizeType.Normal:
                pos = normalPos; break;
            case StageSetup.StageSizeType.SquareSmall:
                pos = squareSmallPos; break;
            case StageSetup.StageSizeType.SquareLarge:
                pos = squareLargePos; break;
            case StageSetup.StageSizeType.Huge:
                pos = hugePos; break;
            default:
                pos = normalPos; break;
        }

        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
    }
}
