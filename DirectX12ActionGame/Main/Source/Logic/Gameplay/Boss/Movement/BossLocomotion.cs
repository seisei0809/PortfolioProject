using System.Numerics;

﻿namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 待機中の移動と攻撃を始められる姿勢を提供する。攻撃の選択はBossIdleStateへ任せる。
/// </summary>
internal abstract class BossLocomotion {

    /// <summary>
    /// 今の動き方の表示名を取得する。待機の状態の表示名に使う。
    /// </summary>
    internal abstract string DisplayName { get; }
    /// <summary>
    /// 攻撃の位置へ向かって動いた累計の秒数を取得する。上限を超えると、待機の状態が間合いを詰める攻撃へ切り替える。
    /// </summary>
    internal virtual float ApproachSeconds => 0.0f;
    /// <summary>
    /// 今の姿勢の名前（飛ぶボスの地上・空中など）を取得する。攻撃のstanceと比べ、合う攻撃だけを選ばせる。空なら姿勢で絞らない。
    /// </summary>
    internal virtual string Stance => string.Empty;
    /// <summary>
    /// 今の足場や相手の位置で、指定の攻撃を候補にできるかを調べる。
    /// </summary>
    /// <param name="owner">位置を読むボス</param>
    /// <param name="attack">候補の攻撃</param>
    /// <returns>候補に残す場合はtrue</returns>
    internal virtual bool AllowsAttack(BossController owner, BossAttackSettings attack) => true;

    /// <summary>
    /// 待機の状態へ入った時に呼ぶ。動きの表示（Animation）をこの動き方に合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal abstract void Begin(BossController owner);
    /// <summary>
    /// 待機から別の状態へ移る際に、動き方が所有する途中の表示を解除する。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal virtual void End(BossController owner) {

    }
    /// <summary>
    /// 攻撃へ向かわない間（構えの残り・相手が倒れている・拘束中）に呼ぶ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal abstract void Hold(BossController owner, float deltaSeconds);
    /// <summary>
    /// 構えが終わり、攻撃へ向かう間の最初に毎Frame呼ぶ。相手の方への向き直りを行う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal abstract void Face(BossController owner, float deltaSeconds);
    /// <summary>
    /// 今、選んだ攻撃を始めてよい位置と姿勢かを取得する。開始距離と角度は待機の状態が別に調べる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>始めてよければtrue</returns>
    internal abstract bool ReadyToAttack(BossController owner);
    /// <summary>
    /// 攻撃をまだ始めない時に、攻撃の位置へ向かって動く。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <param name="distance">相手との水平距離</param>
    /// <param name="angle">ボスの正面と相手の方向の角度（度）</param>
    internal abstract void Approach(BossController owner, float deltaSeconds, float distance, float angle);
    /// <summary>
    /// 待機の状態が攻撃を始めた時に呼ぶ。攻撃の回数で動きを切り替える動き方が使う。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal virtual void OnAttackStarted(BossController owner) {

    }
    /// <summary>
    /// 毎Frame、状態に関係なく呼ぶ。回る足場にとまっているボスを足場と一緒に運ぶ動き方が使う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    internal virtual void Carry(BossController owner, float deltaSeconds) {

    }
    /// <summary>
    /// 攻撃Timelineの移動を、動き方固有の範囲へ収める。既定では制限しない。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="displacement">このFrameの移動量</param>
    /// <returns>許可された移動量</returns>
    internal virtual Vector3 ConstrainMotion(BossController owner, Vector3 displacement) => displacement;
    /// <summary>
    /// 再戦のために、動き方の途中の状態を最初へ戻す。
    /// </summary>
    internal virtual void Reset() {

    }

}
