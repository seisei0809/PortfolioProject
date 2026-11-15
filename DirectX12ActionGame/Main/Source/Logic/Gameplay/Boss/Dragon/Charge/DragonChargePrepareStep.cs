using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 進路を一度だけ固定し、発進前に床の帯を表示する。
/// </summary>
internal sealed class DragonChargePrepareStep : DragonChargeStep {

    /// <summary>
    /// 進路を固定済みか。今回の溜めで一度だけ固定する。
    /// </summary>
    private bool _locked;
    /// <summary>
    /// 固定した直線の予告。体当たりの直径と走行距離から作る。
    /// </summary>
    private StrikeTimelineEvent? _path;
    /// <summary>
    /// 固定進路の床上の開始点。相手が動いても移動しない。
    /// </summary>
    private Vector3 _pathOrigin;
    /// <summary>
    /// この溜めだけが所有する予告の表示。終了・中断時に解放する。
    /// </summary>
    private BossAreaVisual? _visual;

    /// <summary>
    /// 予告を表示する段階を共有データへ接続する。
    /// </summary>
    /// <param name="context">突進一回の所有者・設定・固定進路</param>
    internal DragonChargePrepareStep(DragonChargeContext context) : base(context) {

    }
    /// <summary>
    /// 溜めの時計と進路の固定状態を初期化し、開始Clipと音を再生する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _locked = false;
        Context.Play(Motion.StartClip, loop: false, Motion.StartAnimationSpeed);
        if (Motion.StartSound.Length > 0) {

            Owner.Sounds?.Play(Motion.StartSound, Owner.Position);

        }

    }
    /// <summary>
    /// 指定時刻に進路を固定し、発進まで予告を満たす。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        if (!_locked && Elapsed >= Motion.DirectionLockAt) {

            LockPath();

        }
        UpdateTelegraph();
        return Elapsed >= Motion.StartSeconds;

    }
    /// <summary>
    /// 発進時にも中断時にも、この溜めの予告だけを解放する。
    /// </summary>
    public override void Exit() => ClearTelegraph();

    /// <summary>
    /// この突進が所有する床表示だけを解放する。
    /// </summary>
    private void ClearTelegraph() {

        _visual?.Dispose();
        _visual = null;

    }
    /// <summary>
    /// 現在の正面を進路として固定し、床の縁・制限時間までに走れる距離を確定する。
    /// </summary>
    private void LockPath() {

        _locked = true;
        Context.Direction = GameMath.FlatDirection(Owner.Forward, 1.0e-3f, Vector3.UnitZ);
        Context.Remaining = MathF.Min(Motion.Speed * Motion.MaximumRunSeconds,
            GameMath.Flat(Owner.Target.Position - Owner.Position).Length() + Motion.Overshoot);
        DragonFooting footing = Footing;
        Vector3 end = footing.LimitFloorMotion(Owner, Owner.Position, Owner.Position + Context.Direction * Context.Remaining);
        Context.Remaining = GameMath.Flat(end - Owner.Position).Length();
        _pathOrigin = new Vector3(Owner.Position.X, footing.Floor, Owner.Position.Z) + Context.Direction * (Motion.HitForward - Motion.HitRadius);
        _path = new StrikeTimelineEvent() {
            Type = "strike", Shape = "line", Width = Motion.HitRadius * 2.0f,
            Length = Context.Remaining + Motion.HitRadius * 2.0f, MaxHeight = Motion.HitRadius * 2.0f,
            AreaIndicatorId = "path", ShowAreaByDefault = true
        };

    }
    /// <summary>
    /// 発進前の指定区間だけ帯を表示し、進路を動かさず内側を満たす。
    /// </summary>
    private void UpdateTelegraph() {

        if (_path is null || Elapsed < Motion.StartSeconds - Motion.TelegraphSeconds) {

            return;

        }

        if (!Owner.Areas.IsVisible(null, _path)) {

            ClearTelegraph();
            return;

        }

        _visual ??= Owner.Areas.CreateVisual(_path);
        float fill = Math.Clamp((Elapsed - (Motion.StartSeconds - Motion.TelegraphSeconds)) / Motion.TelegraphSeconds, 0.0f, 1.0f);
        _visual?.Update(new StrikeVolume(_pathOrigin, Context.Direction, 1.0f), fill);

    }

}
