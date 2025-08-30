using UnityEngine;
using TMPro;
using System.Collections;

public class CameraController : MonoBehaviour
{
    //ステージ開始時には、回転のメッセージが表示しないためのフラグ
    private bool isInitialSetup = true;

    public TextMeshProUGUI rotationMessageText; // ← Inspectorで割り当て
    //重力の向きを表す
    public enum GravityDirection { Down, Left, Up, Right }
    public GravityDirection currentDirection = GravityDirection.Down;


    //回転させてたいカメラのトランスフォーム
    public Transform cameraTransform;
    //矢印など、向きを変えたいUI
    public RectTransform arrowUI; // 矢印UIがあるなら

    public bool allowRotation = false; // ← ★ステージに応じて切り替える

    void Start()
    {
        UpdateCameraRotation();
        UpdateArrowUI();
    }

    void Update()
    {
        if (!allowRotation) return;

        if (Input.GetKeyDown(KeyCode.Q))
        {
            RotateCounterClockwise(); // 左回転
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            RotateClockwise(); // 右回転
        }
    }


    //右回転＋90度　時計周り
    public void RotateClockwise()
    {
        currentDirection = (GravityDirection)(((int)currentDirection + 1) % 4);
        UpdateCameraRotation();
        UpdateArrowUI();
        ShowDirectionMessage();
    }

    //左回転　ー９０度　反時計回り
    public void RotateCounterClockwise()
    {
        currentDirection = (GravityDirection)(((int)currentDirection + 3) % 4);
        UpdateCameraRotation();
        UpdateArrowUI();
        ShowDirectionMessage();
    }

    //現在の重力方向に応じて、Z軸回転を設定（２Dゲームの回転）
    void UpdateCameraRotation()
    {
        float angle = 0f;

        switch (currentDirection)
        {
            case GravityDirection.Down: angle = 0f; break;
            case GravityDirection.Left: angle = 90f; break;
            case GravityDirection.Up: angle = 180f; break;
            case GravityDirection.Right: angle = 270f; break;
        }
        //メラの向きを調整
        cameraTransform.rotation = Quaternion.Euler(0, 0, angle);

        // Debug.Log($"📷 Camera rotated to {angle}°");
    }

    void UpdateArrowUI()
    {
        if (arrowUI == null) return;

        // 例：矢印UIをカメラと逆に回転（UIは正面維持）
        arrowUI.localRotation = Quaternion.Euler(0, 0, -cameraTransform.eulerAngles.z);
    }

    // 入力方向変換
    public Vector2 TransformInput(Vector2 input)
    {
        switch (currentDirection)
        {
            case GravityDirection.Down: return input;
            case GravityDirection.Left: return new Vector2(-input.y, input.x);
            case GravityDirection.Up: return -input;
            case GravityDirection.Right: return new Vector2(input.y, -input.x);
            default: return input;
        }
    }

    public void SetDirection(int angle)
    {
        switch (angle)
        {
            case 0: currentDirection = GravityDirection.Down; break;
            case 90: currentDirection = GravityDirection.Left; break;
            case 180: currentDirection = GravityDirection.Up; break;
            case 270: currentDirection = GravityDirection.Right; break;
            default: currentDirection = GravityDirection.Down; break;
        }

        UpdateCameraRotation();
        UpdateArrowUI();
        // ✅ 初期セットアップ中はメッセージ表示しない
        if (!isInitialSetup)
        {
            ShowDirectionMessage();
        }

        // 一度実行されたら false にする
        isInitialSetup = false;

        // Debug.Log($"🧭 カメラ初期方向 = {currentDirection}（{angle}°）");
    }

    void ShowDirectionMessage()
    {
        if (rotationMessageText == null) return;

        string message = "重力回転！！";

        switch (currentDirection)
        {
            case GravityDirection.Down:
                message += "\n~下向きに~\n落としてね！";
                break;
            case GravityDirection.Left:
                message += "\n~左向きに~\n落としてね！";
                break;
            case GravityDirection.Up:
                message += "\n~上向きに~\n落としてね！";
                break;
            case GravityDirection.Right:
                message += "\n~右向きに~\n落としてね！";
                break;
        }

        rotationMessageText.text = message;
        rotationMessageText.gameObject.SetActive(true);

        StopAllCoroutines();
        StartCoroutine(HideMessageAfterSeconds(2f));
    }

    IEnumerator HideMessageAfterSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        rotationMessageText.gameObject.SetActive(false);
    }

}
