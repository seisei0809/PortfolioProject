using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスが闘技場の中央へ跳び、Playerがカメラの外になった最初のFrameで背後の斬撃位置へ瞬間移動する。
/// </summary>
internal sealed class FinishCenterLeapStep : FinishTimedStep {

    /// <summary>
    /// 中央への放物線の跳躍を保持する。跳ぶ前は存在しない。
    /// </summary>
    private ParabolicHop? _hop;
    /// <summary>
    /// 中央の足元を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 中央からPlayerへ向かう水平方向（斬撃を放つ向き）を保持する。
    /// </summary>
    private Vector3 _direction;

    /// <summary>
    /// 中央への跳躍の秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.Settings.Opening.LeapSeconds;

    /// <summary>
    /// 共通の俳優と構図を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishCenterLeapStep(OrcFinisherActors actors, OrcFinisherCamera camera) : base(actors, camera) {

    }
    /// <summary>
    /// 中央の足元と斬撃の向きを決め、配置を中央基準へ組み直してから、ボスを跳ばせる。
    /// </summary>
    public override void Enter() {

        base.Enter();
        OrcBossController boss = Actors.Boss;
        // 中央の地面を探し、見つからなければ今の足元の高さを使う。
        float ground = boss.Motor.ProbeGroundHeightAt(new Vector3(0.0f, boss.Position.Y, 0.0f),
            ParabolicHop.GroundProbeDistance) ?? boss.Position.Y;
        _center = new Vector3(0.0f, ground, 0.0f);
        // Playerが今いる側へ撃つことで、瞬間移動の距離を小さくする。
        _direction = GameMath.FlatDirection(Actors.Player.Position - _center, 1e-4f, boss.Forward);
        // 瞬間移動先は闘技場の内側へ収め、以降の配置を中央基準で計算し直す。
        Vector3 playerStart = Actors.ConstrainFoot(_center, _center + _direction * Actors.Settings.Opening.SlashDistance);
        Actors.Restage(_center, _direction, playerStart);
        boss.Sounds?.Play("orc_jump", boss.Position);
        _hop = new ParabolicHop(boss.Position, _center, Actors.Settings.Opening.LeapApexHeight, Actors.Settings.Opening.LeapSeconds);
        // 跳躍中の空中の構えを繰り返し、待機中のPlayerは構えのまま残す。
        Actors.BossPose(boss.Profile.Model.LeapAirClip, loop: true);
        Actors.PlayerPose(boss.Encounter.Qte.PlayerClip);
        Camera.MoveTo("leap", () => Actors.Boss.AimPoint);

    }
    /// <summary>
    /// 放物線に沿ってボスを中央へ運び、カメラの外のPlayerを移し、着地でボスを斬撃の向きへ揃える。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>ボスが中央へ着いたか</returns>
    public override bool Tick(float deltaSeconds) {

        base.Tick(deltaSeconds);
        if (_hop is not { } hop) {

            return false;

        }

        hop.Advance(deltaSeconds);
        OrcBossController boss = Actors.Boss;
        boss.Motor.Teleport(hop.Foot + Vector3.UnitY * boss.FootOffset);
        boss.Motor.Face(_direction, boss.Profile.Movement.AttackTurnSpeed * deltaSeconds);
        // 映っている間は移さず、足元と顔の両方が視野の外に出た最初のFrameだけ瞬間移動させる。
        if (!Actors.PlayerPlaced && IsPlayerHidden()) {

            Actors.PlacePlayerAtStart();

        }
        if (hop.IsLanded) {

            boss.Sounds?.Play("orc_land", boss.Position);
            boss.Motor.FaceImmediately(_direction);

        }
        Actors.BossAnimationScale = boss.TimeScale;
        return hop.IsLanded;

    }
    /// <summary>
    /// 足元と顔の両方がカメラの視野の外にあるかを判定する。
    /// </summary>
    /// <returns>両方とも視野の外ならtrue</returns>
    private bool IsPlayerHidden() {

        float margin = Actors.Settings.Opening.HiddenMargin;
        return Camera.IsOutOfView(Actors.Player.Position, margin) && Camera.IsOutOfView(Camera.Face(), margin);

    }

}

/// <summary>
/// 中央で飛ぶ斬撃の溜めを既存のTimelineで見せ、顔へカットして放出の時刻まで進める。判定は作らない。
/// </summary>
internal sealed class FinishSlashChargeStep : ISequenceStep {

    /// <summary>
    /// 俳優を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    private readonly OrcFinisherCamera _camera;

    /// <summary>
    /// 俳優と構図を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishSlashChargeStep(OrcFinisherActors actors, OrcFinisherCamera camera) {

        _actors = actors;
        _camera = camera;

    }
    /// <summary>
    /// 斬撃の溜めを始め、顔へカットする。カットと同じFrameでPlayerがまだ移っていなければ移す。
    /// </summary>
    public void Enter() {

        // 溜めの表示は既存のTimelineが出し、判定は俳優側の抑止で作られない。
        _actors.Boss.Timeline.Start(_actors.SlashCast, _actors.SlashSettings.AnimationSpeed);
        // ドアップへ切り替えるため、Playerの移動はカットと同じFrameで行う。
        _actors.PlacePlayerAtStart();
        _camera.CutTo("slashCharge", () => ClashGeometry.BossHead(_actors.Boss));

    }
    /// <summary>
    /// 溜めのTimelineを進め、放出の時刻に届いたら次へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>放出の時刻に届いたか</returns>
    public bool Tick(float deltaSeconds) {

        OrcBossController boss = _actors.Boss;
        boss.Timeline.Tick(deltaSeconds * _actors.BossAnimationScale);
        _actors.BossAnimationScale = boss.TimeScale;
        return boss.Timeline.Time >= _actors.SlashWave.Time;

    }
    /// <summary>
    /// 描画同期は不要。
    /// </summary>
    public void Sync() {

    }
    /// <summary>
    /// 段階固有の解放は持たない。溜めのTimelineは放出の段階で止める。
    /// </summary>
    public void Exit() {

    }

}

/// <summary>
/// 斬撃を放ち、放出の直後は全体を、その後は斬撃の先端を追う構図で見せる。斬撃がPlayerへ届いたら次へ渡す。
/// </summary>
internal sealed class FinishSlashReleaseStep : ISequenceStep {

    /// <summary>
    /// 俳優を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    private readonly OrcFinisherCamera _camera;
    /// <summary>
    /// 放出からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 斬撃を追う構図へ移ったかを保持する。
    /// </summary>
    private bool _followed;

    /// <summary>
    /// 俳優と構図を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishSlashReleaseStep(OrcFinisherActors actors, OrcFinisherCamera camera) {

        _actors = actors;
        _camera = camera;

    }
    /// <summary>
    /// 溜めの表示を止め、斬撃を発射して、放出の全体を見せる構図へ移す。
    /// </summary>
    public void Enter() {

        OrcBossController boss = _actors.Boss;
        _elapsed = 0.0f;
        _followed = false;
        // 発射位置は止める前の姿勢で求める。止めた後は溜めの表示が消える。
        Vector3 origin = boss.Areas.Resolve(_actors.SlashWave).Origin;
        _actors.Slash.Release(origin, _actors.ApproachAxis, _actors.Settings.Opening.WaveSpeedScale);
        boss.Timeline.Stop();
        _camera.MoveTo("slashRelease", () => _actors.Boss.AimPoint);

    }
    /// <summary>
    /// 放出の全体を見せた後、斬撃の先端を追う構図へ移し、斬撃がPlayerへ届くまで進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>斬撃がPlayerへ届いたか、表示の全長を進み終えたか</returns>
    public bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        if (!_followed && _elapsed >= _actors.Settings.Opening.ReleaseHoldSeconds) {

            _followed = true;
            // 斬撃の少し後ろ上から進行方向を見せ、先端の追従を続ける。
            _camera.MoveTo("slashFollow",
                () => _actors.Slash.Head + _actors.ApproachAxis * _actors.Settings.Opening.FollowLookAhead,
                anchor: () => _actors.Slash.Head);

        }
        _actors.BossAnimationScale = _actors.Boss.TimeScale;
        return _actors.Slash.IsFinished || ReachedPlayer();

    }
    /// <summary>
    /// 描画同期は不要。
    /// </summary>
    public void Sync() {

    }
    /// <summary>
    /// 段階固有の解放は持たない。斬撃の表示は俳優が持ち、次の段階でも進め続ける。
    /// </summary>
    public void Exit() {

    }
    /// <summary>
    /// 斬撃の先端が、発射位置からPlayerまでの距離の手前（DodgeLead）に届いたかを判定する。
    /// </summary>
    /// <returns>先端がPlayerの手前へ届いたか</returns>
    private bool ReachedPlayer() {

        Vector3 origin = _actors.Slash.Origin;
        float toPlayer = Vector3.Dot(_actors.Player.Position - origin, _actors.ApproachAxis);
        return _actors.Slash.Advanced >= toPlayer - _actors.Settings.Opening.DodgeLead;

    }

}
