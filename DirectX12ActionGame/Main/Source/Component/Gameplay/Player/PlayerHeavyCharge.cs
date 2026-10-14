namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強攻撃1回分の溜めの経過と満タン判定を管理するPure C#部品。
/// </summary>
internal sealed class PlayerHeavyCharge {

    /// <summary>
    /// 満タンの瞬間を通知済みかを保持する。
    /// </summary>
    private bool _fullAnnounced;

    /// <summary>
    /// 溜めの段階を取得する。
    /// </summary>
    internal HeavyChargePhase Phase { get; private set; }
    /// <summary>
    /// 押し始めからの経過秒数を取得する。
    /// </summary>
    internal float Elapsed { get; private set; }

    /// <summary>
    /// 溜めを始める。ボタンを押していなければ溜めずに通常の強攻撃にする。
    /// </summary>
    /// <param name = "held">開始時にボタンを押しているか</param>
    internal void Begin(bool held) {

        Phase = held ? HeavyChargePhase.WindUp : HeavyChargePhase.Idle;
        Elapsed = 0.0f;
        _fullAnnounced = false;

    }
    /// <summary>
    /// 溜めの経過秒数を進める。
    /// </summary>
    /// <param name = "deltaSeconds">行動の経過秒数</param>
    internal void Advance(float deltaSeconds) {

        if (Phase != HeavyChargePhase.Idle) {

            Elapsed += deltaSeconds;

        }

    }
    /// <summary>
    /// 構えの姿勢で止まって溜める段階へ移る。
    /// </summary>
    internal void EnterHold() {

        Phase = HeavyChargePhase.Hold;

    }
    /// <summary>
    /// 溜めを終える。
    /// </summary>
    internal void End() {

        Phase = HeavyChargePhase.Idle;

    }
    /// <summary>
    /// 満タンになった最初の1回だけtrueを返す。溜めている最中だけ判定する。
    /// </summary>
    /// <param name = "fullSeconds">満タンになる秒数</param>
    /// <returns>この呼び出しで満タンになったことを通知する場合はtrue</returns>
    internal bool TryAnnounceFull(float fullSeconds) {

        if (Phase != HeavyChargePhase.Hold || _fullAnnounced || Elapsed < fullSeconds) {

            return false;

        }

        _fullAnnounced = true;
        return true;

    }
    /// <summary>
    /// 満タンかを判定する。
    /// </summary>
    /// <param name = "fullSeconds">満タンになる秒数</param>
    /// <returns>満タンならtrue</returns>
    internal bool IsFull(float fullSeconds) => Elapsed >= fullSeconds;

}
