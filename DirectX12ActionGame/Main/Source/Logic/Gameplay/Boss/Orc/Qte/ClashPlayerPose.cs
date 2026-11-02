namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 押し合いの間のPlayerのポーズと表情。押し合いの開始、入力の正誤に合わせた表情、結果の表情と、終わった時の解除を担当する。
/// </summary>
internal sealed class ClashPlayerPose {

    /// <summary>
    /// Playerへ押し合いのポーズと表情を与えているかを保持する。
    /// </summary>
    private bool _poseActive;
    /// <summary>
    /// 正しい入力や外した直後の表情を保つ残り秒数を保持する。
    /// </summary>
    private float _shoutRemaining;

    /// <summary>
    /// 次の押し合いへ入る前に、ポーズと表情の状態を初期化する。
    /// </summary>
    internal void Reset() {

        _poseActive = false;
        _shoutRemaining = 0.0f;

    }
    /// <summary>
    /// 押し合いの開始時に、Playerに押し合いのポーズと表情を与える。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Start(OrcBossController owner) {

        OrcQteSettings qte = owner.Encounter.Qte;
        owner.Player.PlayPose(qte.PlayerClip);
        owner.Player.SetExpressionOverride(qte.PlayerExpression);
        _poseActive = true;

    }
    /// <summary>
    /// 入力が決まった時の表情を出す。正しい入力は押し返す表情、外した時は押し負けの表情にして、一定の秒数だけ保つ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="correct">正しい入力だったか</param>
    internal void ShowJudge(OrcBossController owner, bool correct) {

        OrcQteSettings qte = owner.Encounter.Qte;
        owner.Player.SetExpressionOverride(correct ? qte.PlayerShoutExpression : qte.PlayerLoseExpression);
        _shoutRemaining = qte.ShoutSeconds;

    }
    /// <summary>
    /// 保っている表情の時間を進め、切れたら押し合いの表情へ戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(OrcBossController owner, float deltaSeconds) {

        if (_shoutRemaining <= 0.0f) {

            return;

        }

        _shoutRemaining -= deltaSeconds;
        if (_shoutRemaining <= 0.0f) {

            owner.Player.SetExpressionOverride(owner.Encounter.Qte.PlayerExpression);

        }

    }
    /// <summary>
    /// 押し勝った時に、Playerの操作を止めたまま勝った表情にする。押し合いのポーズは以後保たない。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void ShowWin(OrcBossController owner) {

        owner.Player.SetControlLocked(true);
        _poseActive = false;
        owner.Player.SetExpressionOverride(owner.Encounter.Qte.PlayerWinExpression);

    }
    /// <summary>
    /// 押し負けた時の表情にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void ShowLose(OrcBossController owner) => owner.Player.SetExpressionOverride(owner.Encounter.Qte.PlayerLoseExpression);
    /// <summary>
    /// 押し合いのポーズと表情を外し、Playerを地上の待機へ戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Release(OrcBossController owner) {

        owner.Player.SetExpressionOverride(null);
        if (!_poseActive) {

            return;

        }

        _poseActive = false;
        if (owner.Player.IsAlive) {

            // 操作の停止をかけ直すと行動が待機へ戻り、押し合いのClipが残らない。
            owner.Player.SetControlLocked(true);

        }

    }

}
