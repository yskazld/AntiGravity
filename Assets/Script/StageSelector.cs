using UnityEngine;
using UnityEngine.SceneManagement;
using GoogleMobileAds.Api;

public class StageSelector : MonoBehaviour
{
    public GameObject stagePanel;  // ← インスペクターでStagePanelをアサイン
    public StageData miniStage;
    public StageData normalStage;
    public StageData giantStage;
    public StageData squareStage;
    public StageData largeSquareStage;

    void Start()
    {
        AdmobLibrary.FirstSetting();

        // バナー広告を画面上部に表示（AdPosition.Top）
        AdmobLibrary.RequestBanner(AdSize.Banner, AdPosition.Top, false);

        AdmobLibrary.InitInterstitial();

        // 他の初期化処理...
    }

    public void SelectMiniStage()
    {
        // SetStage(6, 12);
        SelectStage(miniStage);
    }

    public void SelectNormalStage()
    {
        // SetStage(10, 20);
        SelectStage(normalStage);
    }

    public void SelectGiantStage()
    {
        // SetStage(20, 40);
        SelectStage(giantStage);
    }

    public void SelectSquareStage()
    {
        // SetStage(10, 10);
        SelectStage(squareStage);
    }

    public void LargeSelectSquareStage()
    {
        // SetStage(20, 20);
        SelectStage(largeSquareStage);
    }
    void SelectStage(StageData stage)
    {
        GameData.selectedStage = stage;
        SceneManager.LoadScene("GameScene");
    }
    
    void SetStage(int width, int height)
    {
        PlayerPrefs.SetInt("StageWidth", width);
        PlayerPrefs.SetInt("StageHeight", height);

        // GameScene に遷移
        SceneManager.LoadScene("GameScene");
    }

    public void OpenStagePanel()
    {
        stagePanel.SetActive(true);

        // ✅ バナー広告を非表示にする
        AdmobLibrary.HideBanner();

    }

    public void CloseStagePanel()
    {
        stagePanel.SetActive(false);
        AdmobLibrary.ShowBanner();
    }

}
