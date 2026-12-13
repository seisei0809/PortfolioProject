using Seisei3DActionGame.Data;
using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最遠の端へ跳び、斧を溜めて一発の斬撃を放つ。飛行終了までこの攻撃が表示の寿命を所有する。
/// </summary>
internal sealed class FlyingSlashBossAttack : BossAttack {

    /// <summary>
    /// 跳躍と斬撃の設定を保持する。
    /// </summary>
    private readonly BossFlyingSlashSettings _settings;
    /// <summary>
    /// 踏み切りのTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _windup;
    /// <summary>
    /// 着地後の溜めと発射のTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _cast;
    /// <summary>
    /// 発射時刻と移動範囲の唯一の定義を保持する。
    /// </summary>
    private readonly StrikeTimelineEvent _wave;
    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private FlightPhase _phase;
    /// <summary>
    /// 飛ぶ斬撃の表示を保持する。
    /// </summary>
    private readonly FlyingSlashWave _slash;
    /// <summary>
    /// 放物線の跳躍を保持する。跳ぶ前は存在しない。
    /// </summary>
    private ParabolicHop? _hop;

    /// <summary>
    /// 跳躍と斬撃飛行中の怯みによる中断を防ぐ。
    /// </summary>
    internal override bool IsUninterruptible => _phase is FlightPhase.Airborne or FlightPhase.Released;
    /// <summary>
    /// 跳躍中は放物線が位置を決めるため、重力を働かせない。
    /// </summary>
    internal override bool UsesGravity => _phase != FlightPhase.Airborne;
    /// <summary>
    /// 着地後は拘束されても斧を振れる。
    /// </summary>
    internal override bool CancelsWhenRestricted => (_phase is FlightPhase.Windup or FlightPhase.Airborne) && RequiresFreeMovement;
    /// <summary>
    /// Timelineを読み込み、斬撃の設定を取り出す。発射するwaveの検証は読み込み時にBossProfileが行う。
    /// </summary>
    /// <param name="owner">所有者</param>
    /// <param name="settings">技の定義</param>
    internal FlyingSlashBossAttack(BossController owner, BossAttackSettings settings) : base(owner, settings) {

        _settings = DataValidation.Required(settings.FlyingSlash, "FlyingSlashBossAttackにはflyingSlashの設定が必要です。");
        _windup = ActionTimeline.Load(owner.AssetManager, _settings.WindupTimeline);
        _cast = ActionTimeline.Load(owner.AssetManager, settings.Timeline);
        _wave = FlyingSlashWave.FindWave(_cast);
        _slash = new FlyingSlashWave(owner, _settings, _wave);
        SettingsValidation.Require(_settings.EdgeMargin < owner.Stage.PlacementRadius, settings.Id + ".edgeMargin",
            "ボス戦の領域の半径内に収めてください。");

    }
    /// <summary>
    /// この攻撃だけの必須設定を検証する。
    /// </summary>
    /// <param name="settings">技の定義</param>
    /// <param name="path">設定元</param>
    internal static void Validate(BossAttackSettings settings,
        string path) => SettingsValidation.Require(settings.FlyingSlash is not null && settings.Leap is null && settings.RequiresFreeMovement,
        path, "flyingSlashとrequiresFreeMovementを指定してください。leapは使えません。");
    /// <summary>
    /// 読み込んだTimelineに発射するwaveが1つだけあることを検証する。攻撃の開始ごとには確認しない。
    /// </summary>
    /// <param name="settings">技の定義</param>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">設定元</param>
    internal static void ValidateTimeline(BossAttackSettings settings, AssetManager assets, string path) {

        ActionTimeline cast = ActionTimeline.Load(assets, settings.Timeline);
        StrikeTimelineEvent[] waves = cast.Events.OfType<StrikeTimelineEvent>().Where(e => string.Equals(e.Shape,
            "wave", StringComparison.OrdinalIgnoreCase)).ToArray();
        SettingsValidation.Require(waves.Length == 1, settings.Timeline, "flyingSlashには波の攻撃判定を一つだけ指定してください。");

    }
    /// <summary>
    /// プレイヤーから最も遠い円周上の点を決め、踏み切る。
    /// </summary>
    internal override void Enter() {

        Vector3 from = Owner.Position;
        Vector3 center = Owner.Stage.CenterPosition;
        Vector3 away = GameMath.Flat(center - Owner.Target.Position);
        if (away.LengthSquared() < float.Epsilon) {

            away = -Owner.Forward;

        }
        float radius = Owner.Stage.PlacementRadius - _settings.EdgeMargin;
        Vector3 landing = center + Vector3.Normalize(away) * radius;
        landing.Y = Owner.Motor.ProbeGroundHeight(ParabolicHop.GroundProbeDistance) ?? from.Y;
        _hop = new ParabolicHop(from, landing, _settings.ApexHeight, _settings.FlightSeconds);
        Owner.Timeline.Start(_windup, _settings.AnimationSpeed);

    }
    /// <summary>
    /// 踏み切り・空中・溜めと振り抜き・飛ぶ斬撃を進める。
    /// </summary>
    /// <param name="deltaSeconds">ボスの行動時間</param>
    /// <returns>斬撃が消えたか</returns>
    internal override bool Tick(float deltaSeconds) {

        switch (_phase) {

            case FlightPhase.Windup:
                TickWindup(deltaSeconds);
                return false;
            case FlightPhase.Airborne:
                TickAirborne(deltaSeconds);
                return false;
            default:
                return TickCast(deltaSeconds);

        }

    }
    /// <summary>
    /// 飛行中の表示を止める。空中の位置を拘束の所有者へ引き継ぎ、それ以外の中断では地面へ戻す。
    /// </summary>
    internal override void Exit() {

        _slash.Stop();
        if (_phase == FlightPhase.Airborne && !Owner.IsMovementRestricted && _hop is { } hop) {

            Vector3 foot = Owner.Position;
            foot.Y = Owner.Motor.ProbeGroundHeight(ParabolicHop.GroundProbeDistance) ?? hop.From.Y;
            Owner.Motor.Teleport(foot + Vector3.UnitY * Owner.FootOffset);

        }

    }

    /// <summary>
    /// 踏み切りのTimelineを進め、終わったら空中へ移る。
    /// </summary>
    /// <param name="deltaSeconds">ボスの行動時間</param>
    private void TickWindup(float deltaSeconds) {

        if (Owner.Timeline.Tick(deltaSeconds)) {

            _phase = FlightPhase.Airborne;
            Owner.Timeline.Stop();
            Owner.Animator.Play(new AnimationPlayback() { Clip = Owner.Profile.Model.LeapAirClip, Loop = true,
                Restart = true, Speed = 1.0f });

        }

    }
    /// <summary>
    /// 放物線に沿って位置と向きを決め、着地したら溜めと振り抜きへ移る。
    /// </summary>
    /// <param name="deltaSeconds">ボスの行動時間</param>
    private void TickAirborne(float deltaSeconds) {

        // 跳躍は飛行開始時に作られるため、無い場合は処理しない。
        if (_hop is not { } hop) {

            return;

        }

        hop.Advance(deltaSeconds);
        Vector3 foot = hop.Foot;
        Owner.Motor.Teleport(foot + Vector3.UnitY * Owner.FootOffset);
        Owner.FaceTarget(Owner.Profile.Movement.AttackTurnSpeed * deltaSeconds);
        if (hop.IsLanded) {

            _phase = FlightPhase.Casting;
            Owner.FaceTarget(180.0f);
            Owner.Timeline.Start(_cast, _settings.AnimationSpeed);

        }

    }
    /// <summary>
    /// 着地後の溜めと振り抜きを進め、発射時刻で斬撃を出し、飛行が終わったら消えたと返す。
    /// </summary>
    /// <param name="deltaSeconds">ボスの行動時間</param>
    /// <returns>斬撃が消えたか</returns>
    private bool TickCast(float deltaSeconds) {

        Owner.Timeline.Tick(deltaSeconds);
        if (_phase == FlightPhase.Casting && Owner.Timeline.Time >= _wave.Time) {

            _phase = FlightPhase.Released;
            StrikeVolume volume = Owner.Areas.Resolve(_wave);
            _slash.Release(volume.Origin, volume.Forward);

        }
        return _phase == FlightPhase.Released && _slash.Advance(deltaSeconds);

    }
    /// <summary>
    /// 跳躍の進行段階。
    /// </summary>
    private enum FlightPhase {

        /// <summary>
        /// 踏み切りの溜めを行う。
        /// </summary>
        Windup,
        /// <summary>
        /// 最遠の端へ放物線で跳ぶ。
        /// </summary>
        Airborne,
        /// <summary>
        /// 着地後に溜めて振り抜く。斬撃はまだ放っていない。
        /// </summary>
        Casting,
        /// <summary>
        /// 斬撃を放ち、飛ぶ斬撃の表示を進めている。
        /// </summary>
        Released

    }

}
