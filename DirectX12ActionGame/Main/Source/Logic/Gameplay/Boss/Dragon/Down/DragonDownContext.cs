using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 倒れる床と専用設定を、撃墜から起き上がりまで共有する。
/// </summary>
internal sealed class DragonDownContext {

    /// <summary>
    /// この撃墜状態を生成したドラゴン。
    /// </summary>
    internal DragonBossController Owner { get; }
    /// <summary>
    /// 撃墜・もがき・起き上がりと接地の補間の設定。
    /// </summary>
    internal DragonDownSettings Motion { get; }
    /// <summary>
    /// 倒れる床の上面の高さ（m）と、回廊専用姿勢へ戻すか。接地から起き上がりまで共有する。
    /// </summary>
    internal (float Height, bool Perched) Floor { get; set; }

    /// <summary>
    /// 所有者と読み込み済みの撃墜設定を固定する。
    /// </summary>
    /// <param name="owner">状態を所有するドラゴン</param>
    /// <param name="motion">撃墜の設定</param>
    internal DragonDownContext(DragonBossController owner, DragonDownSettings motion) {

        Owner = owner;
        Motion = motion;

    }
    /// <summary>
    /// 接地用の補間時間でClipを切り替え、その後の通常補間の設定を戻す。
    /// </summary>
    /// <param name="clip">再生するClip名</param>
    /// <param name="loop">繰り返すか</param>
    internal void Play(string clip, bool loop) {

        RiggedModelRenderer? model = Owner.GameObject.GetComponent<RiggedModelRenderer>();
        model?.SetAnimationCrossfade(Motion.ContactBlendSeconds);
        Owner.Animator.Play(new AnimationPlayback() { Clip = clip, Restart = true, Loop = loop, Speed = 1.0f });
        model?.SetAnimationCrossfade(Owner.Profile.Model.CrossfadeSeconds);

    }

}
