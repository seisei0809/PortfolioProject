using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Break。膝をついて崩れ、息をつき（被ダメージ倍率アップ）、立ち上がって待機へ戻る。
/// </summary>
internal sealed class BossBreakState : IBossState {

    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private BreakStep _step;
    /// <summary>
    /// 息をつく残り秒数を保持する。
    /// </summary>
    private float _loopRemaining;

    /// <summary>
    /// Breakの表示名を取得する。
    /// </summary>
    public string DisplayName => "Break";
    /// <summary>
    /// 被弾の反応を受けない。Break中はさらに崩れない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 崩れ落ちるTimelineを再生し、Breakの被ダメージ倍率を有効にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.Strikes.Clear();
        owner.Defense.BeginBreak();
        _step = BreakStep.Down;
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.BreakDown));

    }
    /// <summary>
    /// 崩れ落ちる、息をつく、立ち上がるの順に進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        switch (_step) {

            case BreakStep.Down:
                if (owner.Timeline.Tick(deltaSeconds)) {

                    BeginLoop(owner);

                }

                break;
            case BreakStep.Loop:
                _loopRemaining -= deltaSeconds;
                if (_loopRemaining <= 0.0f) {

                    owner.Defense.EndBreak();
                    _step = BreakStep.Up;
                    owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.GetUp));

                }

                break;
            default:
                if (owner.Timeline.Tick(deltaSeconds)) {

                    owner.NextRecovery = owner.Phase.RecoverySeconds;
                    owner.ChangeState(owner.IdleState);

                }

                break;

        }

    }
    /// <summary>
    /// Breakを終える。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        owner.Defense.EndBreak();
        owner.Timeline.Stop();

    }

    /// <summary>
    /// 息をつく段階へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginLoop(BossController owner) {

        _step = BreakStep.Loop;
        _loopRemaining = owner.Profile.Defense.BreakSeconds;
        owner.Timeline.Stop();
        owner.Animator.Play(new AnimationPlayback() { Clip = owner.Profile.Model.BreakLoopClip, Restart = true,
            Loop = true, Speed = 1.0f });

    }
    /// <summary>
    /// Breakの進行段階。
    /// </summary>
    private enum BreakStep {

        /// <summary>
        /// 崩れ落ちる。
        /// </summary>
        Down,
        /// <summary>
        /// 崩れたまま息をつく。
        /// </summary>
        Loop,
        /// <summary>
        /// 立ち上がる。
        /// </summary>
        Up

    }

}
