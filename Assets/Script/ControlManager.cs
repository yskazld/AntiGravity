using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ControlManager : MonoBehaviour
{
    public GameObject buttonControlPanel;
    public GameObject cursorControlPanel;

    void Start()
    {
        ApplyControlMode();
    }

    public void ApplyControlMode()
    {
        ControlType type = ControlSettings.Load();

        buttonControlPanel.SetActive(type == ControlType.Button);
        cursorControlPanel.SetActive(type == ControlType.Cursor);
    }

    public void OnChangeToButton()
    {
        ControlSettings.Save(ControlType.Button);
        ApplyControlMode();
    }

    public void OnChangeToCursor()
    {
        ControlSettings.Save(ControlType.Cursor);
        ApplyControlMode();
    }
}
