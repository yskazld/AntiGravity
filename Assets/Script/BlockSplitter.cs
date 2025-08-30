using UnityEngine;

public class BlockSplitter : MonoBehaviour
{
    public GameObject leftPartPrefab;
    public GameObject rightPartPrefab;

    /// <summary>
    /// ブロックを左右に分割して吹き飛ばす演出（物理）
    /// </summary>
    public void SplitAndDestroy(GameObject originalBlock)
    {
        Vector3 pos = originalBlock.transform.position;

        // 左右パーツを生成
        GameObject left = Instantiate(leftPartPrefab, pos, Quaternion.identity);
        GameObject right = Instantiate(rightPartPrefab, pos, Quaternion.identity);

        // Rigidbody2D にランダムな力を加える（自然なバラけ）
        Rigidbody2D rbLeft = left.GetComponent<Rigidbody2D>();
        if (rbLeft != null) rbLeft.AddForce(new Vector2(-1, 1) * 100f);

        Rigidbody2D rbRight = right.GetComponent<Rigidbody2D>();
        if (rbRight != null) rbRight.AddForce(new Vector2(1, 1) * 100f);

        // オリジナルブロックを削除
        Destroy(originalBlock);

        // パーツも少し後で削除
        Destroy(left, 1.5f);
        Destroy(right, 1.5f);
    }
}
