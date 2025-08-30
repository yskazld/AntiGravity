using UnityEngine;

public class GhostBlock : MonoBehaviour
{
    private Transform targetBlock; // 対象ブロック（本体）
    private Vector3 offset = Vector3.zero;
    private float blockSize = StageSetup.blockSize;

    public LayerMask collisionMask; // Ground, Blockなど

    public void Initialize(Transform target)
    {
        targetBlock = target;
        CloneShape();
    }

    void Update()
    {
        if (targetBlock != null)
        {
            FollowTarget();
        }
    }

    void CloneShape()
    {
        // Ghostの子をすべて消去
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        // 本体の子をクローン
        foreach (Transform child in targetBlock)
        {
            GameObject ghostUnit = Instantiate(child.gameObject, transform);
            SpriteRenderer sr = ghostUnit.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.3f; // 透明度
                sr.color = c;
            }

            // 当たり判定がある場合は無効に
            Collider2D col = ghostUnit.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }
    }

    void FollowTarget()
    {
        transform.position = targetBlock.position;
        transform.rotation = targetBlock.rotation;

        // 下に落とす
        while (!IsBlockedBelow())
        {
            transform.position += Vector3.down * blockSize;
        }
    }

    bool IsBlockedBelow()
    {
        foreach (Transform child in transform)
        {
            Vector2 origin = child.position;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.05f, collisionMask);
            if (hit.collider != null)
                return true;
        }
        return false;
    }
}
