using GoogleMobileAds.Api;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// adMobを使用するためのクラス
/// </summary>
public class AdmobLibrary
{

    private static bool _isInitialized = false;

    // 先頭のフィールド群に追加
    public static Action OnRewardOpened;   // リワードがフルスクリーンで開いた
    public static Action OnRewardClosed;   // リワードを閉じた


    private static BannerView _bannerView;
    private static InterstitialAd _interstitialAd;
    private static RewardedAd _rewardedAd;

    public static Action<double> OnReward;

    public static Action OnLoadedInterstitial;

    public static Action OnCloseInterstitial;

    /// <summary>
    /// ゲーム起動　初回に一度だけ呼ぶ
    /// </summary>
    public static void FirstSetting()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;

        //13歳以下を対象と「する」場合はtrue
        RequestConfiguration request = new RequestConfiguration
        {
            TagForChildDirectedTreatment = TagForChildDirectedTreatment.False,
            TestDeviceIds = new List<string> { "あなたのテスト端末ID" } // ★ここ追加！
        };

        MobileAds.SetRequestConfiguration(request);

        MobileAds.Initialize((InitializationStatus initStatus) =>
        {
            // This callback is called once the MobileAds SDK is initialized.
            InitInterstitial();
        });
    }


    /// <summary>
    /// バナー広告を生成
    /// </summary>
    /// <param name="size"></param>
    /// <param name="position"></param>
    /// <summary>
    /// バナー広告を生成して表示する（重複防止・エラーハンドリング付き）
    /// </summary>
    /// <param name="size">AdSize（使用しない場合もあり）</param>
    /// <param name="position">バナーの表示位置（基本はBottom）</param>
    /// <param name="collapsible">折りたたみバナーとして表示するか</param>
//     public static void RequestBanner(AdSize size, AdPosition position, bool collapsible)
//     // public static void RequestBanner()
//     {
// #if UNITY_ANDROID
//         //自分のID
//         //string adUnitId = "ca-app-pub-6073747809973329/3647624987"; // ← ご自身のユニットID

//         //テストプレイ用ID
//         string adUnitId = "ca-app-pub-3940256099942544/6300978111";
// #elif UNITY_IPHONE
//         //自分のID
//         //string adUnitId = "ca-app-pub-6073747809973329/1021461642"; 
//         // ← テストID
//         string adUnitId = "ca-app-pub-3940256099942544/2934735716";
// #else
//         string adUnitId = "unexpected_platform";
// #endif

//         // 既存のバナーを破棄してから新規生成
//         if (_bannerView != null)
//         {
//             _bannerView.Destroy();
//             _bannerView = null;
//             Debug.Log("既存のバナー広告を破棄しました");
//         }

//         try
//         {
//             // // アダプティブサイズを使用
//             // AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
//             // _bannerView = new BannerView(adUnitId, adaptiveSize, position);
          
//             // デバイス幅（dp単位）でアダプティブサイズ取得
//             int adWidth = (int)(Screen.width / (Screen.dpi / 160f));
//             AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(adWidth);

//             // バナー広告生成（常に画面下部に表示）
//             _bannerView = new BannerView(adUnitId, adaptiveSize, AdPosition.Top);

//             // 広告リクエスト作成
//             AdRequest adRequest = new AdRequest();
//             // if (collapsible)
//             // {
//             //     adRequest.Extras.Add("collapsible", "bottom");
//             // }

//             // ロードイベント設定（成功・失敗）
//             _bannerView.OnBannerAdLoaded += () =>
//             {
//                 // Debug.Log("バナー広告の読み込みが完了しました");
//             };

//             _bannerView.OnBannerAdLoadFailed += (LoadAdError error) =>
//             {
//                 Debug.LogError("バナー広告の読み込みに失敗しました: " + error.GetMessage());
//             };

//             // 広告ロード
//             _bannerView.LoadAd(adRequest);
//             // Debug.Log("バナー広告の読み込みリクエストを送信しました");

//         }
//         catch (Exception e)
//         {
//             Debug.LogError("バナー広告の初期化中にエラーが発生しました: " + e.Message);
//         }
//     }

    public static void RequestBanner(AdSize size, AdPosition position, bool collapsible)
    {
#if UNITY_ANDROID
    //自分のID
    string adUnitId = "ca-app-pub-6073747809973329/3782890733"; // ← ご自身のユニットID

    //テストプレイ用ID
    //string adUnitId = "ca-app-pub-3940256099942544/6300978111"; // テストID: Banner (Android)
#elif UNITY_IPHONE
        //自分のID
        string adUnitId = "ca-app-pub-6073747809973329/3838746963"; 
        // ← テストID
        //string adUnitId = "ca-app-pub-3940256099942544/2934735716"; // テストID: Banner (iOS)
#else
    string adUnitId = "unexpected_platform";
#endif

        if (_bannerView != null) { _bannerView.Destroy(); _bannerView = null; }

        try
        {
            // 1) まずは FullWidth のアダプティブを使う（最も頑丈）
            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _bannerView = new BannerView(adUnitId, adaptiveSize, AdPosition.Top);

            // 2) リクエスト作成
            AdRequest adRequest = new AdRequest();
            // collapsible を使いたい時は Extras を設定（任意）
            // if (collapsible) adRequest.Extras.Add("collapsible", "top");

            // 3) ロードイベント
            _bannerView.OnBannerAdLoaded += () =>
            {
                Debug.Log("[AdMob] Banner Loaded");

                // ─ iOSで「本当に最上端」にしたい時だけ（SafeArea無視）
#if UNITY_IOS
                // ※推奨は Safe Area 内表示。どうしてもなら下を有効化。
                // _bannerView.SetPosition(0, 0);
#endif
            };

            _bannerView.OnBannerAdLoadFailed += (LoadAdError error) =>
            {
                Debug.LogError("[AdMob] Banner Load Failed: " + error.GetMessage());

                // dpi起因や幅計算が怪しい端末用のフォールバック（任意）
                // dpiが0の時は160で割る想定
                float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
                int adWidthDp = Mathf.Max(320, Mathf.RoundToInt(Screen.safeArea.width / (dpi / 160f)));
                var fallbackSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(adWidthDp);

                _bannerView = new BannerView(adUnitId, fallbackSize, AdPosition.Top);
                _bannerView.LoadAd(new AdRequest());
            };

            _bannerView.LoadAd(adRequest);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[AdMob] Banner init error: " + e.Message);
        }
    }


    /// <summary>
    /// バナー広告を削除（破棄）
    /// </summary>
    public static void DestroyBanner()
    {
        if (_bannerView != null)
        {
            _bannerView.Destroy();
            _bannerView = null;
            Debug.Log("バナー広告を破棄しました");
        }
        else
        {
            Debug.Log("バナー広告は既に存在していません");
        }
    }

    public static void HideBanner()
    {
        if (_bannerView != null)
        {
            _bannerView.Hide();
            Debug.Log("📵 バナー広告を非表示にしました");
        }
    }

    public static void ShowBanner()
    {
        if (_bannerView != null)
        {
            _bannerView.Show();
            Debug.Log("📢 バナー広告を再表示しました");
        }
        else
        {
            Debug.LogWarning("⚠️ バナー広告を再表示できません。バナーが存在しません。");
        }
    }


    /// <summary>
    /// インタースティシャル読み込み
    /// </summary>
    public static void InitInterstitial()
    {
#if UNITY_ANDROID
        //自分のID
        string adUnitId = "ca-app-pub-6073747809973329/2469809061";

        //テストプレイ用のID
        //string adUnitId = "ca-app-pub-3940256099942544/1033173712";
#elif UNITY_IPHONE
        //自分のID 
        string adUnitId = "ca-app-pub-6073747809973329/7502643894";
        //テストプレイ用のID
        //string adUnitId = "ca-app-pub-3940256099942544/4411468910";
#else
        string adUnitId = "unexpected_platform";
#endif
        // Initialize an InterstitialAd.

        var adRequest = new AdRequest();
        if (_interstitialAd != null)
        {
            _interstitialAd.Destroy();
            _interstitialAd = null;
        }

        // Debug.Log("InitInterstitial");
        // send the request to load the ad.
        InterstitialAd.Load(adUnitId, adRequest,
            (InterstitialAd ad, LoadAdError error) =>
            {
                // if error is not null, the load request failed.
                if (error != null || ad == null)
                {
                    Debug.LogError("interstitial ad failed to load an ad " +
                                   "with error : " + error);
                    return;
                }

                Debug.Log("Interstitial ad loaded with response : "
                          + ad.GetResponseInfo());

                // Raised when the ad is estimated to have earned money.
                ad.OnAdPaid += (AdValue adValue) =>
                {
                    Debug.Log(String.Format("Interstitial ad paid {0} {1}.",
                        adValue.Value,
                        adValue.CurrencyCode));
                };
                // Raised when an impression is recorded for an ad.
                ad.OnAdImpressionRecorded += () => { Debug.Log("Interstitial ad recorded an impression."); };
                // Raised when a click is recorded for an ad.
                ad.OnAdClicked += () => { Debug.Log("Interstitial ad was clicked."); };
                // Raised when an ad opened full screen content.
                ad.OnAdFullScreenContentOpened += () =>
                {
                    Debug.Log("Interstitial ad full screen content opened.");
                    // BGMを一時停止
                    BGMManager.PauseForAd();
                };
                // Raised when the ad closed full screen content.
                ad.OnAdFullScreenContentClosed += () =>
                {
                    Debug.Log("インタースティシャル広告が閉じられました。次の広告をロードします");
                    _interstitialAd.Destroy();
                    _interstitialAd = null;
                    InitInterstitial(); // ← ここ追加！

                    // BGMを再開
                    BGMManager.ResumeAfterAd();

                    // 🔽追加：広告閉じたら呼ぶ
                    OnCloseInterstitial?.Invoke();
                };
                // Raised when the ad failed to open full screen content.
                ad.OnAdFullScreenContentFailed += (AdError error) =>
                {
                    Debug.LogError("Interstitial ad failed to open full screen content " +
                                   "with error : " + error);
                    // 念のためBGM復帰
                    BGMManager.ResumeAfterAd();
                };
                _interstitialAd = ad;
                OnLoadedInterstitial?.Invoke();
            });
    }

    /// <summary>
    /// インタースティシャルを出す
    /// </summary>
    public static bool PlayInterstitial()
    {
        Debug.Log("PlayInterstitial");
        if (_interstitialAd != null && _interstitialAd.CanShowAd())
        {
            Debug.Log("Showing interstitial ad.");
            _interstitialAd.Show();
            return true;
        }
        else
        {
            Debug.LogError("Interstitial ad is not ready yet.");
            return false;
        }
    }
    public static bool IsInterstitialReady()
    {
        return _interstitialAd != null && _interstitialAd.CanShowAd();
    }

    /// <summary>
    /// インタースティシャル削除
    /// </summary>
    public static void DestroyInterstitial()
    {
        if (_interstitialAd != null)
        {
            Debug.Log("DestroyInterstitial");
            _interstitialAd.Destroy();
            _interstitialAd = null;
        }
    }

    /// <summary>
    /// リワード広告
    /// </summary>
    public static void LoadReward()
    {
        string adUnitId;
#if UNITY_ANDROID
        //自分のID
        adUnitId = "ca-app-pub-6073747809973329/1156727399";

        //テストプレイ用のID
        //adUnitId = "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IPHONE
        //自分のID
        adUnitId = "ca-app-pub-6073747809973329/8843645722";
        //テストプレイ用のID
        //adUnitId = "ca-app-pub-3940256099942544/1712485313";
#else
        adUnitId = "unexpected_platform";
#endif
        var adRequest = new AdRequest();
        if (_rewardedAd != null)
        {
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }
        RewardedAd.Load(adUnitId, adRequest,
            (RewardedAd ad, LoadAdError error) =>
            {
                // if error is not null, the load request failed.
                if (error != null || ad == null)
                {
                    Debug.LogError("rewarded ad failed to load an ad " +
                                   "with error : " + error);
                    return;
                }

                Debug.Log("Rewarded ad loaded with response : "
                          + ad.GetResponseInfo());
                // Raised when the ad is estimated to have earned money.
                ad.OnAdPaid += (AdValue adValue) =>
                {
                    Debug.Log(String.Format("Rewarded ad paid {0} {1}.",
                        adValue.Value,
                        adValue.CurrencyCode));
                };
                // Raised when an impression is recorded for an ad.
                ad.OnAdImpressionRecorded += () => { Debug.Log("Rewarded ad recorded an impression."); };
                // Raised when a click is recorded for an ad.
                ad.OnAdClicked += () => { Debug.Log("Rewarded ad was clicked."); };
                // Raised when an ad opened full screen content.

                // ad.OnAdFullScreenContentOpened += () => { Debug.Log("Rewarded ad full screen content opened."); };

                ad.OnAdFullScreenContentOpened += () =>
                {
                    Debug.Log("Rewarded ad full screen content opened.");
                    // 広告中はBGMを一時停止
                    BGMManager.PauseForAd();
                    OnRewardOpened?.Invoke();   // ← 追加
                };

                // Raised when the ad closed full screen content.
                // ad.OnAdFullScreenContentClosed += () =>
                // {
                //     Debug.Log("Interstitial ad full screen content closed.");

                //     // 表示が終わったら破棄
                //     _interstitialAd.Destroy();
                //     _interstitialAd = null;

                //     // 次の広告を準備しておく
                //     InitInterstitial();
                // };
                ad.OnAdFullScreenContentClosed += () =>
                {
                    Debug.Log("Rewarded ad full screen content closed.");

                    OnRewardClosed?.Invoke();   // ← 追加（閉じた通知）

                    _rewardedAd.Destroy();
                    _rewardedAd = null;

                    LoadReward(); // 次回に備えて再ロード

                    // BGMを再開
                    BGMManager.ResumeAfterAd();
                };


                // Raised when the ad failed to open full screen content.
                ad.OnAdFullScreenContentFailed += (AdError error) =>
                {
                    Debug.LogError("Rewarded ad failed to open full screen content " +
                                   "with error : " + error);
                    // 念のためBGM復帰
                    BGMManager.ResumeAfterAd();
                };
                _rewardedAd = ad;
            });
    }

    /// <summary>
    /// リワード広告を作成
    /// </summary>
    public static void ShowReward()
    {
        if (_rewardedAd != null && _rewardedAd.CanShowAd())
        {
            _rewardedAd.Show((Reward reward) =>
            {
                Debug.Log($"🎥 Reward watched: {reward.Type}, {reward.Amount}");

                // // 順序を変更：先に破棄 → 読み込み → 最後にゲーム処理
                // _rewardedAd.Destroy();
                // LoadReward();

                OnReward?.Invoke(reward.Amount);
            });
        }
    }


    /// <summary>
    /// リワード削除
    /// </summary>
    public static void DestroyReward()
    {
        if (_rewardedAd != null)
        {
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }
    }

    /// <summary>
    /// リワード
    /// </summary>
    /// <returns></returns>
    public static bool IsActiveReward()
    {
        return _rewardedAd != null;
    }
}
