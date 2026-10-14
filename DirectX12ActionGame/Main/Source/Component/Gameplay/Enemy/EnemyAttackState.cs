using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃Timelineを再生する。予兆・踏み込み・攻撃判定はTimelineの時間窓に従う。
/// </summary>
internal sealed class EnemyAttackState : IState<TrainingEnemyController> {

    /// <summary>
    /// 現在の予兆窓を保持する。
    /// </summary>
    private bool _telegraph;

    /// <summary>
    /// 予兆か攻撃かの表示名を取得する。
    /// </summary>
    public string DisplayName => _telegraph ? "Charging" : "Attack";
    /// <summary>
    /// 状態自身の見た目をデータキーで選ぶ。
    /// </summary>
    public string VisualKey => _telegraph ? "telegraph" : "normal";

    /// <summary>
    /// 攻撃Timelineを先頭から再生する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(TrainingEnemyController owner) {

        _telegraph = true;
        owner.Timeline.Start(owner.AttackTimeline!, timelineEvent => owner.Dispatcher!.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = owner.Target }));

    }
    /// <summary>
    /// Timelineを進め、向き直り・踏み込み・攻撃判定を処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(TrainingEnemyController owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        ActionTimelinePlayer player = owner.Timeline;
        float distance = player.Advance(deltaSeconds, timelineEvent => owner.Dispatcher!.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = owner.Target }));
        Character? target = owner.Target;
        TimelineWindow? face = player.Active(TimelineWindowType.FaceTarget);
        if (face is not null && target is not null) {

            owner.Motor.Face(target.Position - owner.Position, face.TurnSpeed * deltaSeconds);

        }

        // 踏み込みはTargetの手前StopDistanceで止め、Playerにめり込まないようにする。
        TimelineWindow? move = player.ActiveMoveWindow();
        if (distance > 0.0f && move is not null) {

            if (move.TowardTarget && target is not null) {

                Vector3 toTarget = target.Position - owner.Position;
                toTarget.Y = 0.0f;
                distance = MathF.Min(distance, MathF.Max(0.0f, toTarget.Length() - move.StopDistance));

            }

            owner.Motor.MoveHorizontal(owner.Forward * distance);

        }

        _telegraph = owner.IsTelegraphing;
        owner.SetActiveHitWindow(player.Active(TimelineWindowType.Hit));
        if (player.IsFinished) {

            owner.ChangeState(owner.ChaseState);

        }

    }
    /// <summary>
    /// 攻撃判定とTimelineを止める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(TrainingEnemyController owner) {

        owner.SetActiveHitWindow(null);
        owner.Timeline.Stop();

    }

}
