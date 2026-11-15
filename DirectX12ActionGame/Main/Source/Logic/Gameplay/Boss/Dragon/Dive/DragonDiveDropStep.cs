using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 予告した着地点へ加速して降り、体当たりと着地の衝撃を照合する。
/// </summary>
internal sealed class DragonDiveDropStep : DragonDiveStep {

    /// <summary>
    /// 降下の両端。動く床の位置は毎Frame終点へ反映する。
    /// </summary>
    private ResumableSegment _drop;
    /// <summary>
    /// 今回の経路を降り切る秒数。
    /// </summary>
    private float _dropSeconds;
    /// <summary>
    /// 今の着地点のWorld位置。予告と着地判定で同じ点を使う。
    /// </summary>
    private Vector3 _target;
    /// <summary>
    /// 降下開始時に固定した水平方向。
    /// </summary>
    private Vector3 _direction;
    /// <summary>
    /// この降下で体当たりを当てたか。
    /// </summary>
    private bool _hit;
    /// <summary>
    /// 降下中に所有する円の予告。
    /// </summary>
    private BossAreaVisual? _visual;
    /// <summary>
    /// 降下中に体へ追従させる効果。終了・中断で解放する。
    /// </summary>
    private EffekseerInstance? _aura;

    /// <summary>
    /// 降下の経路を確定してからは小さな被弾で中断しない。
    /// </summary>
    internal override bool IsUninterruptible => true;

    /// <summary>
    /// 降下と命中の段階を急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">急降下一回の所有者・設定・着地点</param>
    internal DragonDiveDropStep(DragonDiveContext context) : base(context) {

    }
    /// <summary>
    /// 着地点へ向かう経路と秒数を確定し、予告と体の効果を始める。
    /// </summary>
    public override void Enter() {

        _target = (Context.FloorPoint ?? throw new InvalidOperationException("急降下の着地点が確定していません。")).Position;
        Vector3 from = Owner.Position;
        Vector3 to = _target + Vector3.UnitY * Footing.StandOffset;
        _direction = GameMath.FlatDirection(to - from, 1.0e-3f, Owner.Forward);
        _drop.Begin(from, to);
        _dropSeconds = MathF.Max(Vector3.Distance(from, to) / Motion.DiveSpeed, Motion.MinimumDropSeconds);
        base.Enter();
        _hit = false;
        Context.Play(Motion.DiveClip, loop: true);
        if (Owner.Areas.Mode != BossAreaMode.Hidden) {

            _visual = BossAreaRegistry.Create(Owner, Context.Impact, Owner.Areas.Style(Context.Impact));
            _visual?.Update(new StrikeVolume(_target, _direction, 1.0f), 0.0f);

        }

        if (Motion.Aura.Length > 0) {

            _aura = Owner.Effects.Spawn(Motion.Aura, Owner.AimPoint, Vector3.Zero, Motion.AuraScale);

        }

    }
    /// <summary>
    /// 動く床へ終点を合わせて降下し、到着時に着地の判定と効果を通知する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        float progress = AdvanceFlight(deltaSeconds);
        if (progress < 1.0f) {

            return false;

        }
        ReleaseEffects();
        ApplyImpact();
        return true;

    }
    /// <summary>
    /// 降下中の予告と体の効果を解放する。
    /// </summary>
    public override void Exit() => ReleaseEffects();
    /// <summary>
    /// 拘束で動かされた今の位置から、残りの時間で着弾点へ降りる。
    /// </summary>
    internal override void ResumeAfterHold() {

        float t = Math.Clamp(Elapsed / _dropSeconds, 0.0f, 1.0f);
        _drop.ResumeFrom(Owner.Position, t * t);

    }

    /// <summary>
    /// 動く床へ終点を合わせて経路を進め、途中の体当たりを一度だけ照合する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>今回の降下の進行度（0〜1）</returns>
    private float AdvanceFlight(float deltaSeconds) {

        if (Context.FloorPoint is { } point) {

            _target = point.Position;
            _drop.To = _target + Vector3.UnitY * Footing.StandOffset;

        }
        Owner.Motor.Face(_direction, Motion.TurnSpeed * deltaSeconds);
        float t = Math.Clamp(Elapsed / _dropSeconds, 0.0f, 1.0f);
        Owner.Motor.Teleport(_drop.At(t * t) + Vector3.UnitY * Owner.FootOffset);
        Owner.Effects.Move(_aura, Owner.AimPoint);
        _visual?.Update(new StrikeVolume(_target, _direction, 1.0f), t);
        if (!_hit) {

            _hit = DragonContact.TryHit(Owner, Owner.AimPoint, Motion.HitRadius, Motion.DamageKey, _direction * Motion.Knockback, Motion.HitStop);

        }

        return t;

    }
    /// <summary>
    /// 到着した床で衝撃の判定・音・効果を通知し、着地点を通常移動の床へ結び付ける。
    /// </summary>
    private void ApplyImpact() {

        Owner.Strikes.BeginAt(Context.Impact, _target, _direction);
        if (Motion.ImpactEffect.Length > 0) {

            Owner.Effects.Spawn(Motion.ImpactEffect, _target, Vector3.Zero);

        }

        if (Motion.ImpactSound.Length > 0) {

            Owner.Sounds?.Play(Motion.ImpactSound, _target);

        }

        if (Motion.ImpactShake > 0.0f) {

            Owner.Dispatcher.Dispatch(new TimelineDispatch() {
                TimelineEvent = new CameraTimelineEvent() { Type = "camera", Duration = 0.5f, Shake = Motion.ImpactShake }, Target = null });

        }

        if (Context.FloorPoint is { } landed) {

            Footing.BindFloor(landed);

        }
    }
    /// <summary>
    /// この降下が所有する予告と体の効果を解放し、接地後や中断後に残さない。
    /// </summary>
    private void ReleaseEffects() {

        _visual?.Dispose();
        _visual = null;
        Owner.Effects.Stop(_aura);
        _aura = null;

    }

}
