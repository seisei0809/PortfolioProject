using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 構図を決めるときに読む、せめぎあいの現在の位置関係。
/// </summary>
/// <param name="Contact">斧と妖精がぶつかる接点のWorld位置</param>
/// <param name="BossHead">ボスの顔のWorld位置</param>
/// <param name="PlayerHead">Playerの顔のWorld位置</param>
/// <param name="Axis">ボスからPlayerへ向かう水平な単位ベクトル</param>
/// <param name="Side">Axisに直交する水平な単位ベクトル。Playerが画面の左に見える側</param>
/// <param name="Time">せめぎあいの開始からの実時間（秒）</param>
internal readonly record struct ClashShotContext(Vector3 Contact, Vector3 BossHead, Vector3 PlayerHead, Vector3 Axis,
    Vector3 Side, float Time);
