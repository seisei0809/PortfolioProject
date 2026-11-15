namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出のショットの中で、始点から終点へどんな速さの変化で動かすかを表す。
/// </summary>
public enum CinematicEase {

    // 始めと終わりをゆっくり、中を速く動かす
    Smooth,
    // 一定の速さで動かす
    Linear,
    // ゆっくり始めて、終わりに向けて加速する（溜めてから一気に寄るなど）
    EaseIn,
    // 速く始めて、終わりに向けて減速する（勢いよく振ってから止まるなど）
    EaseOut,
    // 始めの一瞬でほぼ動き切り、残りはわずかに寄せる（素早いカメラの振り）
    Snap

}
