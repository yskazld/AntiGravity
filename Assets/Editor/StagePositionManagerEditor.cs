using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(StagePositionManager))]
public class StagePositionManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(10);
        GUILayout.Label("📲 座標記録ツール", EditorStyles.boldLabel);

        if (GUILayout.Button("📲 iPhone用の位置・サイズを記録"))
        {
            SavePositions(isIpad: false);
        }

        if (GUILayout.Button("💻 iPad用の位置・サイズを記録"))
        {
            SavePositions(isIpad: true);
        }
    }

    void SavePositions(bool isIpad)
    {
        StagePositionManager manager = (StagePositionManager)target;

        foreach (var stage in manager.stages)
        {
            if (stage.stageButton != null)
            {
                if (isIpad)
                {
                    stage.iPadPosition = stage.stageButton.anchoredPosition;
                    stage.iPadSize = stage.stageButton.sizeDelta;
                }
                else
                {
                    stage.iPhonePosition = stage.stageButton.anchoredPosition;
                    stage.iPhoneSize = stage.stageButton.sizeDelta;
                }
            }

            if (stage.darkOverlay != null)
            {
                if (isIpad)
                {
                    stage.iPadOverlayPosition = stage.darkOverlay.anchoredPosition;
                    stage.iPadOverlaySize = stage.darkOverlay.sizeDelta;
                }
                else
                {
                    stage.iPhoneOverlayPosition = stage.darkOverlay.anchoredPosition;
                    stage.iPhoneOverlaySize = stage.darkOverlay.sizeDelta;
                }
            }
        }

        EditorUtility.SetDirty(manager); // 保存を促す
        Debug.Log(isIpad ? "💻 iPad用位置を記録しました！" : "📲 iPhone用位置を記録しました！");
    }
}
