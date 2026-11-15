using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 予告で確定した進路と残り距離を、走行・転倒の段階へ引き渡す。
/// </summary>
internal sealed class DragonChargeContext {

    /// <summary>
    /// この突進を生成したドラゴン。攻撃の途中で対象は変わらない。
    /// </summary>
    internal DragonBossController Owner { get; }
    /// <summary>
    /// 読み込んだ突進の時間・速度・Clip・判定。攻撃中は変更しない。
    /// </summary>
    internal DragonChargeSettings Motion { get; }
    /// <summary>
    /// 溜めの途中で固定する水平方向。走行と転倒の滑りで共有する。
    /// </summary>
    internal Vector3 Direction { get; set; } = Vector3.UnitZ;
    /// <summary>
    /// 固定進路上を走れる残り距離（m）。予告を作った距離から走行分だけ減らす。
    /// </summary>
    internal float Remaining { get; set; }

    /// <summary>
    /// 所有者と読み込み済みの突進設定を固定する。
    /// </summary>
    /// <param name="owner">攻撃を行うドラゴン</param>
    /// <param name="motion">読み込み済みの突進設定</param>
    internal DragonChargeContext(DragonBossController owner, DragonChargeSettings motion) {

        Owner = owner;
        Motion = motion;

    }
    /// <summary>
    /// 指定した倍率でClipを最初から再生する。
    /// </summary>
    /// <param name="clip">Clip名</param>
    /// <param name="loop">繰り返すならtrue</param>
    /// <param name="speed">Clipの再生倍率</param>
    internal void Play(string clip, bool loop, float speed) => Owner.Animator.Play(new AnimationPlayback() {
        Clip = clip, Restart = true, Loop = loop, Speed = speed
    });

}
