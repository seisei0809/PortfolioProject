namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの攻撃1種類の振る舞い。BossAttackStateが開始・更新・終了を呼ぶ。
/// Timelineだけで表せる攻撃はTimelineBossAttackをJSONで使い、独自の動きが必要な攻撃だけこの基底を継承して登録する。
/// </summary>
internal abstract class BossAttack {

    /// <summary>
    /// 攻撃を行うボスを取得する。
    /// </summary>
    protected BossController Owner { get; }

    /// <summary>
    /// 攻撃のProfile上の設定を取得する。
    /// </summary>
    internal BossAttackSettings Settings { get; }
    /// <summary>
    /// 被弾の累積でも中断されない状態かを取得する。空中にいる間などに使う。
    /// </summary>
    internal virtual bool IsUninterruptible => false;
    /// <summary>
    /// 重力と接地吸着を働かせてよいかを取得する。放物線で位置を決める間はfalse。
    /// </summary>
    internal virtual bool UsesGravity => true;
    /// <summary>
    /// 終わった後に、続けて別の攻撃（追撃や連続）を選び直すかを取得する。跳躍のように、着地後に畳みかける攻撃がtrueにする。
    /// </summary>
    internal virtual bool ChainsToFollowUp => false;
    /// <summary>
    /// 自由な移動が前提の攻撃かを取得する。Profileの requiresFreeMovement で決まる。
    /// </summary>
    internal bool RequiresFreeMovement => Settings.RequiresFreeMovement;
    /// <summary>
    /// 移動を制限された今の段階で、攻撃を中断すべきかを取得する。既定では、移動が前提の攻撃は全体を中断する。
    /// </summary>
    internal virtual bool CancelsWhenRestricted => RequiresFreeMovement;
    /// <summary>
    /// 移動を制限された今の段階で、攻撃の進行（時計・予兆・移動）を止めるかを取得する。
    /// 決まった位置へ着いてから次へ進む攻撃が使い、制限が解けたらResumeAfterHoldで今の位置から続ける。
    /// </summary>
    internal virtual bool PausesWhenRestricted => false;

    /// <summary>
    /// 攻撃を行うボスと設定を受け取る。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    protected BossAttack(BossController owner, BossAttackSettings settings) {

        Owner = owner;
        Settings = settings;

    }

    /// <summary>
    /// 攻撃を開始する。
    /// </summary>
    internal abstract void Enter();
    /// <summary>
    /// 攻撃を1Frame進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <returns>攻撃が終わった場合はtrue</returns>
    internal abstract bool Tick(float deltaSeconds);
    /// <summary>
    /// 攻撃を終える。中断された場合も呼ばれる。
    /// </summary>
    internal virtual void Exit() {

    }
    /// <summary>
    /// 移動の制限で止めていた進行を再開する。制限の間に動かされた今の位置から、残りの移動を続けられるよう経路を合わせる。
    /// </summary>
    internal virtual void ResumeAfterHold() {

    }

}
