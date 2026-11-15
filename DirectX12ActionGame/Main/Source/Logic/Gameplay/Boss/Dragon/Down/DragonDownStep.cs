using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃墜の各段階の時計と、段階をまたぐClipの接地補間を提供する。
/// </summary>
internal abstract class DragonDownStep : SequenceStep {

    /// <summary>
    /// この段階へ入る直前の、床からModel原点までの高さ（m）。
    /// </summary>
    private float _contactFromHeight;

    /// <summary>
    /// 撃墜の終了まで同じ所有者と設定を使う。
    /// </summary>
    protected DragonDownContext Context { get; }
    /// <summary>
    /// Clipと論理位置を更新するドラゴン。
    /// </summary>
    protected DragonBossController Owner => Context.Owner;
    /// <summary>
    /// 接地と各段階の設定。
    /// </summary>
    protected DragonDownSettings Motion => Context.Motion;
    /// <summary>
    /// 通常移動と共有する床の窓口。
    /// </summary>
    protected DragonFooting Footing => Owner.Footing;
    /// <summary>
    /// 空中拘束を解除した時、現在位置から落下をやり直す段階か。
    /// </summary>
    internal virtual bool FallsAfterHold => false;
    /// <summary>
    /// Nativeの接地曲線で、床上の高さを揃える段階か。
    /// </summary>
    protected virtual bool AlignsContact => false;

    /// <summary>
    /// 撃墜一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    protected DragonDownStep(DragonDownContext context) => Context = context;
    /// <summary>
    /// 時計を0へ戻し、Clipを切り替える前の床上の高さを保存する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _contactFromHeight = Owner.Position.Y - Context.Floor.Height;

    }
    /// <summary>
    /// 倒れ姿勢と起き上がりの支持面を、NativeのClip内時刻に合う接地曲線へ揃える。
    /// </summary>
    public override void Sync() {

        if (!AlignsContact) {

            return;

        }
        RiggedModelRenderer? model = Owner.GameObject.GetComponent<RiggedModelRenderer>();
        if (model is null || !Motion.ContactCurves.TryGetValue(model.CurrentAnimation, out DragonContactCurve? curve)) {

            return;

        }

        float seconds = (float)model.GetAnimationClock().TimeSeconds;
        float scale = Owner.GameObject.Transform.Scale[1];
        float height = curve.Sample(seconds) * scale;
        if (Elapsed < Motion.ContactBlendSeconds && seconds < Motion.ContactBlendSeconds
            && Motion.BlendContactCurves.TryGetValue(model.CurrentAnimation, out DragonContactCurve? transition)) {

            // 関節の回転補間中の最下点は、前後の最下点を直線補間した値にはならない。
            float blend = GameMath.SmoothStep(seconds / Motion.ContactBlendSeconds);
            float startDifference = _contactFromHeight - transition.Heights[0] * scale;
            height = transition.Sample(seconds) * scale + startDifference * (1.0f - blend);

        }
        Vector3 position = Owner.Position;
        position.Y = Context.Floor.Height + height;
        Owner.Motor.Teleport(position + Vector3.UnitY * Owner.FootOffset);

    }

}
