using Seisei3DActionGame.Data;
using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 跳躍攻撃。固定の着地点のうちPlayerに一番近い所を選び、踏み切りのTimeline、放物線の空中、着地の叩きつけTimelineの順に進める。
/// 着地点には判定と同じ円を1つだけ予兆として出し、空中の位置はコードで決める（Clipはその場で動くため）。叩きつけのClipは着地の少し前に始め、衝撃を着地の瞬間に合わせる。
/// </summary>
internal sealed class LeapBossAttack : BossAttack {

    /// <summary>
    /// 踏み切りのTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _windup;
    /// <summary>
    /// 着地の叩きつけのTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _slam;
    /// <summary>
    /// 跳躍の設定を保持する。
    /// </summary>
    private readonly BossLeapSettings _leap;
    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private LeapPhase _phase;
    /// <summary>
    /// 放物線の跳躍と着地前の先行Timelineを保持する。空中に居る間だけ存在する。
    /// </summary>
    private ParabolicHop? _hop;
    /// <summary>
    /// 選んだ着地点（足元）を保持する。
    /// </summary>
    private Vector3 _landing;

    /// <summary>
    /// 空中にいる間は被弾でも中断しない。
    /// </summary>
    internal override bool IsUninterruptible => _phase == LeapPhase.Air;
    /// <summary>
    /// 空中は放物線で位置を決めるため、重力を働かせない。
    /// </summary>
    internal override bool UsesGravity => _phase != LeapPhase.Air;
    /// <summary>
    /// 着地後は段階の設定に従って、追撃や連続の跳躍へ続ける。
    /// </summary>
    internal override bool ChainsToFollowUp => true;
    /// <summary>
    /// 踏み切りと空中は移動が前提のため中断する。着地して叩きつける段階は、その場で攻撃を続ける。
    /// </summary>
    internal override bool CancelsWhenRestricted => RequiresFreeMovement && _phase != LeapPhase.Slam;
    /// <summary>
    /// 踏み切りと着地のTimelineを読み込む。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    internal LeapBossAttack(BossController owner, BossAttackSettings settings) : base(owner, settings) {

        _leap = DataValidation.Required(settings.Leap, "LeapBossAttack requires leap settings.");
        _windup = ActionTimeline.Load(owner.AssetManager, settings.Timeline);
        _slam = ActionTimeline.Load(owner.AssetManager, _leap.SlamTimeline);

    }
    /// <summary>
    /// 着地点を選んで予兆を出し、踏み切りを始める。
    /// </summary>
    internal override void Enter() {

        _phase = LeapPhase.Windup;
        _landing = ChooseLandingPoint();
        ClearLandingAreas();
        foreach (StrikeTimelineEvent strike in _slam.Events.OfType<StrikeTimelineEvent>().Where(e => e.Preview)) {

            BossAreaVisual? visual = Owner.Areas.CreateVisual(strike, _slam);
            if (visual is not null) {

                _landingAreas.Add((strike, visual));

            }

        }

        Owner.Timeline.Start(_windup, Owner.Phase.SpeedScale);
        UpdateLandingAreas();

    }
    /// <summary>
    /// 現在の段階を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <returns>着地の叩きつけが終わった場合はtrue</returns>
    internal override bool Tick(float deltaSeconds) {

        UpdateLandingAreas();
        switch (_phase) {

            case LeapPhase.Windup:
                if (Owner.Timeline.Tick(deltaSeconds)) {

                    BeginAir();

                }

                return false;
            case LeapPhase.Air:
                TickAir(deltaSeconds * Owner.Phase.SpeedScale);
                return false;
            default:
                return Owner.Timeline.Tick(deltaSeconds);

        }

    }
    /// <summary>
    /// 再生と着地点の予兆を止める。
    /// </summary>
    internal override void Exit() {

        Owner.Timeline.Stop();
        ClearLandingAreas();
        // 拘束中はその所有者が空中の位置を引き継ぐ。それ以外の中断では従来どおり地面へ戻す。
        if (_phase == LeapPhase.Air && !Owner.IsMovementRestricted) {

            Vector3 foot = Owner.Position;
            foot.Y = GroundHeight(foot.Y);
            Owner.Motor.Teleport(foot + Vector3.UnitY * Owner.FootOffset);

        }

    }

    /// <summary>
    /// 着地Timelineの判定から生成した予兆の表示を保持する。
    /// </summary>
    private readonly List<(StrikeTimelineEvent Strike, BossAreaVisual Visual)> _landingAreas = [];
    /// <summary>
    /// 着地予定地へ判定と同じ範囲を置き、飛行の時間で内側を溜める。
    /// </summary>
    private void UpdateLandingAreas() {

        // 着地円と波の予兆を判定ごとに選別し、モードを戻した時も非表示になる方だけを消す。
        for (int index = _landingAreas.Count - 1; index >= 0; index--) {

            (StrikeTimelineEvent strike, BossAreaVisual visual) = _landingAreas[index];
            if (!Owner.Areas.IsVisible(_slam, strike)) {

                visual.Dispose();
                _landingAreas.RemoveAt(index);
                continue;

            }

            StrikeVolume volume = Owner.Areas.Resolve(strike);
            volume = volume with { Origin = volume.Origin + _landing - Owner.Position, Progress = 1.0f };
            // 叩きつけのTimelineは着地のSlamLeadSeconds前に始まるため、その中の判定時刻が着地の瞬間にあたる。内側は着地の瞬間にちょうど満ちる。
            float elapsed = _phase == LeapPhase.Windup ? Owner.Timeline.Time : _windup.Duration + (_hop?.Elapsed ?? 0.0f);
            float total = _windup.Duration + _leap.FlightSeconds - _leap.SlamLeadSeconds + strike.Time;
            visual.Update(volume, Math.Clamp(elapsed / total, 0.0f, 1.0f));

        }

    }
    /// <summary>
    /// 着地予兆の所有物を解除する。
    /// </summary>
    private void ClearLandingAreas() {

        foreach ((StrikeTimelineEvent _, BossAreaVisual visual) in _landingAreas) {

            visual.Dispose();

        }

        _landingAreas.Clear();

    }
    /// <summary>
    /// Playerに一番近い固定の着地点を選ぶ。
    /// </summary>
    /// <returns>着地点の足元のWorld位置</returns>
    private Vector3 ChooseLandingPoint() {

        Vector3 player = Owner.Target.Position;
        float groundY = GroundHeight(Owner.Position.Y);
        Vector3 best = Owner.Position;
        float bestDistance = float.MaxValue;
        foreach (float[] point in Owner.Profile.Stage.LeapPoints) {

            Vector3 candidate = new(point[0], groundY, point[1]);
            float distance = Vector3.DistanceSquared(new Vector3(player.X, 0.0f, player.Z), new Vector3(candidate.X, 0.0f, candidate.Z));
            if (distance < bestDistance) {

                bestDistance = distance;
                best = candidate;

            }

        }

        return best;

    }
    /// <summary>
    /// 現在位置の真下にある地面の高さを調べる。空中に居ても着地点の高さを誤らないために使う。
    /// </summary>
    /// <param name="fallback">地面が見つからない時に使う高さ</param>
    /// <returns>地面のWorld高さ</returns>
    private float GroundHeight(float fallback) => Owner.Motor.ProbeGroundHeight(ParabolicHop.GroundProbeDistance) ?? fallback;
    /// <summary>
    /// 踏み切り終わりの位置から空中の飛行を始める。
    /// </summary>
    private void BeginAir() {

        _phase = LeapPhase.Air;
        _hop = new ParabolicHop(Owner.Position, _landing, _leap.ApexHeight, _leap.FlightSeconds);
        Owner.Timeline.Stop();
        Owner.Animator.Play(new AnimationPlayback() { Clip = Owner.Profile.Model.LeapAirClip, Restart = true, Loop = true, Speed = Owner.Phase.SpeedScale });

    }
    /// <summary>
    /// 放物線に沿って位置を決め、着地の少し前に叩きつけを始め、着地したら段階を移す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    private void TickAir(float deltaSeconds) {

        // 跳躍は飛行開始時に作られるため、無い場合は処理しない。
        if (_hop is not { } hop) {

            return;

        }

        hop.Advance(deltaSeconds);
        Vector3 foot = hop.Foot;
        Owner.Motor.Teleport(foot + Vector3.UnitY * Owner.FootOffset);
        Owner.Motor.Face(Owner.Target.Position - foot, _leap.AirTurnSpeed * deltaSeconds);
        // 叩きつけのClipは着地の少し前に始め、Timeline内の衝撃の時刻が着地の瞬間に重なるようにする。
        if (hop.TryBeginLead(_leap.SlamLeadSeconds, out float overshoot)) {

            Owner.Timeline.Start(_slam, Owner.Phase.SpeedScale, Owner.Phase.AttackTailSeconds);
            Owner.Timeline.Tick(overshoot / Owner.Phase.SpeedScale);

        }
        else if (hop.IsLeadStarted) {

            Owner.Timeline.Tick(deltaSeconds / Owner.Phase.SpeedScale);

        }

        if (hop.IsLanded) {

            _phase = LeapPhase.Slam;
            ClearLandingAreas();

        }

    }
    /// <summary>
    /// 跳躍の進行段階。
    /// </summary>
    private enum LeapPhase {

        /// <summary>
        /// 沈み込んで踏み切る。
        /// </summary>
        Windup,
        /// <summary>
        /// 空中を飛ぶ。
        /// </summary>
        Air,
        /// <summary>
        /// 着地して叩きつける。
        /// </summary>
        Slam

    }

}
