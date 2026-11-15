using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 咆哮の指定時刻に一度だけ中央の隕石を呼ぶ。
/// </summary>
internal sealed class DragonCalderaRoarStep : DragonCalderaStep {

    /// <summary>
    /// 今回の咆哮から場へ発動を渡したか。咆哮一回で一度だけ発動する。
    /// </summary>
    private bool _released;

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    /// <summary>
    /// 咆哮は溜め位置で行い、発動まで短いので止めない。止めると1回だけのClipが先に終わり、姿勢が固まる。
    /// </summary>
    internal override bool PausesWhenHeld => false;

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    internal DragonCalderaRoarStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 発動済み状態を解除して、空中の咆哮Clipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _released = false;
        Context.Play(Motion.AirCastClip, false);

    }

    /// <summary>
    /// 咆哮の山で隕石と残留する場を発動し、Clipの終端で帰還へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>発動後の咆哮を終えたか</returns>
    protected override bool Advance(float deltaSeconds) {

        if (!_released && Elapsed >= Motion.RoarLeadSeconds) {

            _released = true;
            Context.StopCharge();
            Owner.Effects.Spawn(Motion.ReleaseEffect, Owner.AimPoint);
            Owner.CameraRig?.Play(new CameraTimelineEvent { Type = "camera", Duration = Motion.ReleaseShakeSeconds, Shake = Motion.ReleaseShake });
            Context.Field.Begin();

        }
        return _released && Owner.Animator.IsFinished;

    }

}
