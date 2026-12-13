using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出。闘技場の外から跳んで着地点へ降り、着地の衝撃、咆哮の順に進める。
/// 演出中は専用カメラを使い、Playerの操作とボスの被弾を止め、咆哮と同時にボス名を表示する。
/// </summary>
internal sealed class OrcIntroState : IOrcBossState {

    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private IntroStep _step;
    /// <summary>
    /// 着地点（足元）を保持する。
    /// </summary>
    private Vector3 _landing;
    /// <summary>
    /// 場外から着地点までの放物線の跳躍を保持する。Enterで作る。
    /// </summary>
    private ParabolicHop? _hop;
    /// <summary>
    /// 登場のカメラを保持する。
    /// </summary>
    private OrcIntroCameraShot? _camera;
    /// <summary>
    /// 咆哮で称号と名前を出したかを保持する。
    /// </summary>
    private bool _named;

    /// <summary>
    /// 登場の表示名を取得する。
    /// </summary>
    public string DisplayName => "Intro";
    /// <summary>
    /// 登場の最中は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 登場の最中はオーラを出さない。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;
    /// <summary>
    /// 場外へ移り、無敵とPlayerの操作停止を有効にして、カメラ演出を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(OrcBossController owner) {

        BossIntroSettings intro = owner.Intro;
        owner.ScriptedInvulnerable = true;
        owner.SuspendGravity = true;
        owner.Strikes.Clear();
        owner.Player.SetControlLocked(true);
        owner.Player.ExternallyInvulnerable = true;
        _landing = owner.IntroLandingFoot ?? owner.Position;
        Vector3 start = _landing + new Vector3(intro.StartOffset[0], intro.StartOffset[1], intro.StartOffset[2]);
        _hop = new ParabolicHop(start, _landing, intro.ApexHeight, intro.FlightSeconds);
        _step = IntroStep.Flight;
        _named = false;
        owner.Motor.Teleport(start + Vector3.UnitY * owner.FootOffset);
        owner.Motor.FaceImmediately(owner.Target.Position - _landing);
        owner.Animator.Play(new AnimationPlayback() { Clip = owner.Profile.Model.LeapAirClip, Restart = true, Loop = true, Speed = 1.0f });
        _camera = new OrcIntroCameraShot(owner.CinematicCamera.Intro, _landing, owner.Target.Position, () => owner.Position);
        owner.CameraRig?.SetDirector(_camera);

    }
    /// <summary>
    /// 飛行、着地、咆哮の順に進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(OrcBossController owner, float deltaSeconds) {

        owner.CinematicSkip.Offer();
        BossIntroSettings intro = owner.Intro;
        switch (_step) {

            case IntroStep.Flight:
                if (_hop is not { } hop) {

                    break;

                }

                hop.Advance(deltaSeconds);
                owner.Motor.Teleport(hop.Foot + Vector3.UnitY * owner.FootOffset);
                // 着地Timelineは着地の少し前に始め、Timeline内の衝撃の時刻がちょうど着地の瞬間になるようにする。
                if (hop.TryBeginLead(intro.LandingLeadSeconds, out float overshoot)) {

                    owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, intro.LandingTimeline));
                    owner.Timeline.Tick(overshoot);

                }
                else if (hop.IsLeadStarted) {

                    owner.Timeline.Tick(deltaSeconds);

                }

                if (hop.IsLanded) {

                    owner.SuspendGravity = false;
                    _camera?.MarkLanded();
                    _step = IntroStep.Landing;

                }

                break;
            case IntroStep.Landing:
                if (owner.Timeline.Tick(deltaSeconds)) {

                    _step = IntroStep.Roar;
                    owner.StatusPresenter.ShowHud();
                    owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.Roar));

                }

                break;
            default:
                // 吠える声に合わせて、称号と名前を出す。
                if (!_named && owner.Timeline.Time >= intro.NameDelay) {

                    owner.TitleCardShown = true;
                    _named = true;

                }
                if (owner.Timeline.Tick(deltaSeconds)) {

                    owner.NextRecovery = owner.Phase.RecoverySeconds;
                    owner.ChangeState(owner.IdleState);

                }

                break;

        }

    }
    /// <summary>
    /// 演出を終え、無敵とPlayerの操作停止とカメラ演出を解除し、称号と名前を消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(OrcBossController owner) {

        owner.ScriptedInvulnerable = false;
        owner.SuspendGravity = false;
        owner.Timeline.Stop();
        owner.Player.SetControlLocked(false);
        owner.Player.ExternallyInvulnerable = false;
        owner.ReleaseCameraDirector();
        owner.TitleCardShown = false;
        _camera = null;
        _hop = null;

    }

    /// <summary>
    /// 登場の進行段階。
    /// </summary>
    private enum IntroStep {

        /// <summary>
        /// 場外から着地点へ跳ぶ。
        /// </summary>
        Flight,
        /// <summary>
        /// 着地して叩きつける。
        /// </summary>
        Landing,
        /// <summary>
        /// 咆哮する。
        /// </summary>
        Roar

    }

}
