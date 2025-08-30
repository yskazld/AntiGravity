using UnityEngine;
using UnityEngine.UI;

public class StagePositionManager : MonoBehaviour
{
    [System.Serializable]
    public class StageUI
    {
        public RectTransform stageButton;
        public RectTransform darkOverlay;

        // StageButton 用
        public Vector2 iPhonePosition;
        public Vector2 iPhoneSize;
        public Vector2 iPadPosition;
        public Vector2 iPadSize;

        // DarkOverlay 用
        public Vector2 iPhoneOverlayPosition;
        public Vector2 iPhoneOverlaySize;
        public Vector2 iPadOverlayPosition;
        public Vector2 iPadOverlaySize;
    }

    public StageUI[] stages;

    void Start()
    {
        // // アスペクト比でiPad or iPhone 判定
        // float aspect = (float)Screen.width / Screen.height;
        // bool isIpad = aspect < 1.5f;

        bool isPortrait = Screen.height > Screen.width;
        float aspect = isPortrait ? (float)Screen.height / Screen.width
                                   : (float)Screen.width / Screen.height;

        bool isIpad = aspect < 1.5f;

        // Debug.Log($"Screen: {Screen.width}x{Screen.height}, aspect: {aspect}, isIpad: {isIpad}");
        foreach (var stage in stages)
        {
            // StageButton の位置・サイズ
            if (stage.stageButton != null)
            {
                Vector2 pos = isIpad ? stage.iPadPosition : stage.iPhonePosition;
                Vector2 size = isIpad ? stage.iPadSize : stage.iPhoneSize;

                stage.stageButton.anchoredPosition = pos;
                stage.stageButton.sizeDelta = size;

                // 🔍 Stage2の確認ログ（ここが追加部分）
                if (stage.stageButton.name.Contains("Stage2"))
                {
                    // Debug.Log($"【{(isIpad ? "iPad" : "iPhone")}】Stage2位置 記録: {pos}, 実際: {stage.stageButton.anchoredPosition}");
                    // Debug.Log($"【{(isIpad ? "iPad" : "iPhone")}】Stage2サイズ 記録: {size}, 実際: {stage.stageButton.sizeDelta}");
                }
            }

            // darkOverlay の位置・サイズ
            if (stage.darkOverlay != null)
            {
                Vector2 pos = isIpad ? stage.iPadOverlayPosition : stage.iPhoneOverlayPosition;
                Vector2 size = isIpad ? stage.iPadOverlaySize : stage.iPhoneOverlaySize;

                stage.darkOverlay.anchoredPosition = pos;
                stage.darkOverlay.sizeDelta = size;
            }
        }
    }
}

