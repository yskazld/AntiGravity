using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ControlType
{
    Button,
    Cursor
}

public class ControlSettings
{
    private const string Key = "ControlType";

    public static void Save(ControlType type)
    {
        PlayerPrefs.SetInt(Key, (int)type);
    }

    public static ControlType Load()
    {
        return (ControlType)PlayerPrefs.GetInt(Key, 0); // 0 = Button
    }
}
