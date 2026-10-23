namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 完了した通常の攻撃回数から、次に必ず行う技を予約する。抽選・命中・中断は数えない。
/// </summary>
internal sealed class BossAttackCycle {

    /// <summary>
    /// 現在数えている段階を保持する。
    /// </summary>
    private int _stage = -1;
    /// <summary>
    /// 前の指定技から完了した攻撃回数を保持する。
    /// </summary>
    private int _completed;

    /// <summary>
    /// 完了を記録する。指定技が完了した時だけ予約を消費する。
    /// </summary>
    /// <param name="stage">現在の段階</param>
    /// <param name="cycle">段階の周期設定</param>
    /// <param name="attackId">完了した攻撃</param>
    internal void Complete(int stage, BossAttackCycleSettings? cycle, string attackId) {

        ObserveStage(stage);
        if (cycle is not null) {

            _completed = attackId == cycle.AttackId ? 0 : Math.Min(cycle.Every, _completed + 1);

        }

    }
    /// <summary>
    /// 規定回数に達した指定技を取得する。取得だけでは消費しない。
    /// </summary>
    /// <param name="stage">現在の段階</param>
    /// <param name="cycle">段階の周期設定</param>
    /// <returns>予約された攻撃ID。未到達ならnull</returns>
    internal string? Pending(int stage, BossAttackCycleSettings? cycle) {

        ObserveStage(stage);
        return cycle is not null && _completed >= cycle.Every ? cycle.AttackId : null;

    }
    /// <summary>
    /// 再戦時に回数と段階を初期化する。
    /// </summary>
    internal void Reset() {

        _stage = -1;
        _completed = 0;

    }

    /// <summary>
    /// 別の段階の回数を持ち越さない。
    /// </summary>
    /// <param name="stage">現在の段階</param>
    private void ObserveStage(int stage) {

        if (_stage != stage) {

            _stage = stage;
            _completed = 0;

        }

    }

}
