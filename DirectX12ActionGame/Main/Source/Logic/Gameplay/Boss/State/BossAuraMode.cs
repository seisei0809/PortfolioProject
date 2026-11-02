namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 怒りのオーラを状態ごとにどう扱うかの種類。
/// </summary>
internal enum BossAuraMode {

    /// <summary>
    /// 強化の段階が有効な間、オーラを出してボスへ追従させる。
    /// </summary>
    Follow,
    /// <summary>
    /// 既存のオーラの再生を保ち、出し直さず止めもしない（せめぎあい中）。
    /// </summary>
    Hold,
    /// <summary>
    /// オーラを出さず、出ていれば止める（登場・撃破・強化の放出前）。
    /// </summary>
    Hidden

}
