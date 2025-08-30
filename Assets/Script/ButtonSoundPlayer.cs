using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class ButtonSoundPlayer : MonoBehaviour
{
    [Header("ゲーム操作系効果音")]
    public AudioClip moveClip;     // 移動
    public AudioClip rotateClip;   // 回転
    public AudioClip holdClip;     // Hold

    [Header("タイトル画面系効果音（共通）")]
    public AudioClip uiClickClip;  // スタート・設定・ランキング・終了の共通音

    [Header("その他UI共通効果音")]
    public AudioClip uiCommonClip; // それ以外のUIボタン（カチッ音など）

    [Header("ステージ開始ボタン効果音")]
    public AudioClip startStageClip; // ステージ開始用（ゲームが始まる感のある音）

    [Range(0f, 1f)] public float volume = 1f;

    private AudioSource _src;

    void Awake()
    {
        _src = GetComponent<AudioSource>();
        // フォールバック用のローカルAudioSource設定（パネル配下でも安全寄り設定）
        _src.playOnAwake = false;
        _src.loop = false;
        _src.spatialBlend = 0f;           // 2D
        _src.ignoreListenerPause = true;  // 一時停止中/ロード中でも鳴らす
    }

    // ===== 内部ユーティリティ =====
    void PlaySE(AudioClip clip)
    {
        if (clip == null) return;

        // 1) 常駐SEマネージャがあればそちらで確実に鳴らす
        if (AudioSEManager.Instance != null)
        {
            AudioSEManager.Instance.PlayOneShot(clip, volume);
            return;
        }

        // 2) 無い場合は自分のAudioSourceで鳴らす
        //    （ConfirmPanelがすぐInactiveになるなら、OnCompletedでロードする構成に）
        _src.PlayOneShot(clip, volume);
    }

    // ===== ゲーム操作系 =====
    public void PlayMoveSound() => PlaySE(moveClip);
    public void PlayRotateSound() => PlaySE(rotateClip);
    public void PlayHoldSound() => PlaySE(holdClip);

    // ===== タイトル画面系（共通） =====
    public void PlayUIClickSound() => PlaySE(uiClickClip);

    // ===== その他UI共通 =====
    public void PlayUICommonSound() => PlaySE(uiCommonClip);

    // ===== ステージ開始用 =====
    public void PlayStartStageSound() => PlaySE(startStageClip);
}

// using UnityEngine;

// [DisallowMultipleComponent]
// [RequireComponent(typeof(AudioSource))]
// public class ButtonSoundPlayer : MonoBehaviour
// {
//     [Header("ゲーム操作系効果音")]
//     public AudioClip moveClip;     // 移動
//     public AudioClip rotateClip;   // 回転
//     public AudioClip holdClip;     // Hold

//     [Header("タイトル画面系効果音（共通）")]
//     public AudioClip uiClickClip;  // スタート・設定・ランキング・終了の共通音

//     [Header("その他UI共通効果音")]
//     public AudioClip uiCommonClip; // それ以外のUIボタン（カチッ音など）

//     [Header("ステージ開始ボタン効果音")]
//     public AudioClip startStageClip; // ステージ開始用（ゲームが始まる感のある音）
//     // private AudioSource audioSource;
//     [Range(0f, 1f)] public float volume = 1f;
//     private AudioSource _src;

//     void Awake()
//     {
//         audioSource = GetComponent<AudioSource>();
//     }

//     // ===== ゲーム操作系 =====
//     public void PlayMoveSound()
//     {
//         audioSource.PlayOneShot(moveClip);
//     }

//     public void PlayRotateSound()
//     {
//         audioSource.PlayOneShot(rotateClip);
//     }

//     public void PlayHoldSound()
//     {
//         audioSource.PlayOneShot(holdClip);
//     }

//     // ===== タイトル画面系（共通） =====
//     public void PlayUIClickSound()
//     {
//         audioSource.PlayOneShot(uiClickClip);
//     }

//     // ===== その他UI共通 =====
//     public void PlayUICommonSound() => audioSource.PlayOneShot(uiCommonClip);

//     // ===== ステージ開始用 =====
//     public void PlayStartStageSound() => audioSource.PlayOneShot(startStageClip);
// }
