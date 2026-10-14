namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃1段の加点と命中演出の受付を、それぞれ独立して管理する。
/// </summary>
internal sealed class PlayerAttackFeedback {

    /// <summary>
    /// この段で命中演出を再生した相手を保持する。
    /// </summary>
    private readonly HashSet<Character> _presented = [];
    /// <summary>
    /// この段のTimelineの命中イベントを再生した相手を保持する。
    /// </summary>
    private readonly HashSet<Character> _timelinePresented = [];
    /// <summary>
    /// この段でスキルの加点を受け付けたかを保持する。
    /// </summary>
    private bool _counted;

    /// <summary>
    /// 1段につき各相手への演出を1回にまとめるかを取得する。
    /// </summary>
    internal bool OncePerTarget { get; }

    /// <summary>
    /// この段の最初の成功命中だけに、スキルの加点を許可する。
    /// </summary>
    /// <returns>この段で初めて加点する場合はtrue</returns>
    internal bool TryCountHit() {

        if (_counted) {

            return false;

        }

        _counted = true;
        return true;

    }
    /// <summary>
    /// 強攻撃なら同じ相手への妖精の命中演出をまとめる。
    /// </summary>
    /// <param name = "heavy">強攻撃の段ならtrue</param>
    internal PlayerAttackFeedback(bool heavy) {

        OncePerTarget = heavy;

    }
    /// <summary>
    /// Damage受付後に命中演出の再生権を取る。通常攻撃は従来どおり毎回再生する。
    /// </summary>
    /// <param name = "target">実際にDamageを受け付けた相手</param>
    /// <returns>この命中で演出を出す場合はtrue</returns>
    internal bool TryPresent(Character target) {

        return !OncePerTarget || _presented.Add(target);

    }
    /// <summary>
    /// Timelineの命中イベントを1段・敵1体につき最初の妖精命中だけで再生する。
    /// </summary>
    /// <param name = "target">実際にDamageを受け付けた相手</param>
    /// <returns>この段で初めて命中した相手ならtrue</returns>
    internal bool TryPresentTimelineEvents(Character target) {

        return _timelinePresented.Add(target);

    }

}
