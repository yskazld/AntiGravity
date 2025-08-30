using UnityEngine;

public class StageData
{
    public float topLineY; // 👈 追加！
    
    public int stageNumber;
    public string stageName;

    public string stageSize;            // ←「ノーマル」「ヒュージ」など（string型でOK）
    public int blockKindCount;          // 使用可能なブロックの種類数
    public string gravityType;          // 「下のみ」「上下」「上下左右」など
    public int clearLineCount;          // 必要なクリアライン数

    public int gridWidth;               // ステージの横幅
    public int gridHeight;              // ステージの縦幅

    // ※ Spriteやboolなどはこのクラスでは不要そうなので省略
}
