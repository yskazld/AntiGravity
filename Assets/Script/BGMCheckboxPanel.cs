using UnityEngine;
using UnityEngine.UI;

public class BGMCheckboxPanel : MonoBehaviour
{
    public ToggleGroup group;     // 親の ToggleGroup
    public Toggle[] toggles;      // 0:BGM1, 1:BGM2, 2:BGM3（この順）

    const string KeyIdx = "BGM_Selected";

    void OnEnable()
    {
        if (group) group.allowSwitchOff = false;

        // リスナー配線＆グループ設定
        for (int i = 0; i < toggles.Length; i++)
        {
            var t = toggles[i];
            if (!t) continue;
            t.group = group;
            int idx = i; // クロージャ対策
            t.onValueChanged.RemoveAllListeners();
            t.onValueChanged.AddListener(on => { if (on) Select(idx); });
        }

        // 初期選択（保存値→現在→0番）
        int saved = PlayerPrefs.GetInt(KeyIdx, -1);
        int cur = BGMManager.Instance ? BGMManager.Instance.GetCurrentIndex() : -1;
        int target = (saved >= 0) ? saved : (cur >= 0 ? cur : 0);

        bool anyOn = false;
        foreach (var t in toggles) if (t && t.isOn) { anyOn = true; break; }

        if (!anyOn && target >= 0 && target < toggles.Length && toggles[target])
            toggles[target].isOn = true;          // これでSelect()が呼ばれて再生
        else if (anyOn)
        {
            // 既に何かONなら、その曲に合わせて再生を同期
            for (int i = 0; i < toggles.Length; i++)
                if (toggles[i] && toggles[i].isOn) { Select(i, false); break; }
        }
    }

    void Select(int index, bool playIfSame = true)
    {
        PlayerPrefs.SetInt(KeyIdx, index);
        PlayerPrefs.Save();

        var m = BGMManager.Instance;
        if (!m) return;

        if (!playIfSame && m.GetCurrentIndex() == index) return;
        m.Play(index, 0.3f); // 0.3秒クロスフェードで切替
    }
}
