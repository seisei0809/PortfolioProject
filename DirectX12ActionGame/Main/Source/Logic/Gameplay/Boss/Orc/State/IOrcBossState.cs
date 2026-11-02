using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オーク専用の演出状態の契約。問い合わせの意味は共通のIBossStateと同じで、オーク固有の設定を使うためOrcBossControllerを受け取る。
/// 共通のStateMachineへはOrcBossStateAdapterを通して渡す。
/// </summary>
internal interface IOrcBossState : IState<OrcBossController> {

    /// <summary>
    /// 被弾で怯みやBreakなどの反応を受けるかを取得する。falseなら被弾のダメージだけを受け、反応は起こさない。
    /// </summary>
    bool ReactsToDamage => true;
    /// <summary>
    /// Break（崩れ）へ移ることを受け入れるかを取得する。
    /// </summary>
    bool AcceptsBreak => true;
    /// <summary>
    /// 怒りのオーラの扱いを取得する。
    /// </summary>
    BossAuraMode AuraMode => BossAuraMode.Follow;
    /// <summary>
    /// この状態の現在の段階を戦闘時間へ含めるかを返す。通常は操作できる戦闘だけを含める。
    /// </summary>
    /// <param name="owner">演出と操作状態を保持するボス</param>
    /// <returns>計測を進めるならtrue</returns>
    bool CountsBattleTime(OrcBossController owner) => !owner.Cinematic;

    /// <summary>
    /// Native Animationの更新後に、この状態が持つ接点や表示の同期を行う。既定では何もしない。
    /// </summary>
    /// <param name="owner">ボス</param>
    void LateSync(OrcBossController owner) { }
    /// <summary>
    /// 照明に使う接点の位置を取得する。接点の光を出さない状態はnull。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>接点の位置。無ければnull</returns>
    Vector3? LightContact(OrcBossController owner) => null;

}
