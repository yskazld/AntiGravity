using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class BlockInputRelay : MonoBehaviour
{
    public void MoveLeft() => BlockController.current?.OnPressMoveLeft();
    public void MoveRight() => BlockController.current?.OnPressMoveRight();
    public void MoveDown() => BlockController.current?.OnPressMoveDown();
    // public void HardDrop() => BlockController.current?.OnPressHardDrop();
    public void MoveUp() => BlockController.current?.OnPressMoveUp(); // ← HardDropしたい場合はこちらを押す
    public void RotateLeft() => BlockController.current?.OnPressRotateLeft();
    public void RotateRight() => BlockController.current?.OnPressRotateRight();
    public void Hold() => BlockController.current?.OnPressHold();
}
