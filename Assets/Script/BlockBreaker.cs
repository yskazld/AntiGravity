using UnityEngine;
using System.Collections;

public class BlockBreaker : MonoBehaviour
{
    public static int runningCount = 0; // ← これを追加！

    /// <summary>
    /// ブロックが「割れるように」回転しながら縮小して消える演出
    /// </summary>
    public static IEnumerator BreakAndDestroy(GameObject block)
    {
        runningCount++; // ← 開始時にカウントアップ
        // Debug.Log($"🎬 BlockBreaker開始: {block.name}");


        float duration = 1.2f; // 演出の時間（秒）
        float t = 0f;
        Vector3 startScale = block.transform.localScale;
        float rotateSpeed = 270f; // 回転速度（1秒で360°）

        while (t < duration)
        {
            t += Time.deltaTime;
            float normalizedTime = t / duration;

            // 回転させる
            block.transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);

            // 徐々に縮小（線形）
            block.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, normalizedTime);

            yield return null;
        }

        // 最後に破壊
        // Debug.Log($"💥 BlockBreaker終了: {block.name} を破壊");

        Destroy(block);
        runningCount--; // ← 終了時にカウントダウン

    }
}
