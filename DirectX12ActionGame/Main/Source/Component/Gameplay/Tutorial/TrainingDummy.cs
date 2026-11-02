using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 対人操作の練習で上から現れる、倒れないCube。落下と接地を動かし、攻撃周期は別Componentへ任せる。
/// </summary>
[SceneComponent("TrainingDummy")]
public sealed class TrainingDummy : Character, IEnemyHudSource {

    /// <summary>
    /// 共通HUDへ状態を渡せるかを取得する。
    /// </summary>
    bool IEnemyHudSource.IsHudReady => IsRuntimeReady;
    /// <summary>
    /// 召喚前も、分割しないHPであることを共通HUDへ渡す。
    /// </summary>
    int IEnemyHudSource.HealthStageCount => 1;
    /// <summary>
    /// 練習相手自身はシネマティック表示へ切り替えない。
    /// </summary>
    bool IEnemyHudSource.Cinematic => false;
    /// <summary>
    /// 行動名を取得する。Cubeの移動状態は切り替えない。
    /// </summary>
    public override string StateName => "Training";

    /// <summary>
    /// 通常の命中を受け付け、命中後の振動やスキルの付与を動かす。
    /// </summary>
    protected override bool IsInvulnerable => false;
    /// <summary>
    /// 分割しないHPと実際のデバフを共通HUDへ渡す。
    /// </summary>
    /// <returns>練習相手の表示用の状態</returns>
    BossStatusSnapshot IEnemyHudSource.GetHudStatus() => new("練習相手", IsEffectivelyActive, 0,
        Health.Current / Health.Maximum, false, 0, false, null, Debuffs.Snapshot()) { StageCount = 1 };
    /// <summary>
    /// 練習用Cube自身の共通設定を読み込む。
    /// </summary>
    /// <param name="profilePath">共通設定のPath</param>
    /// <returns>共通Character設定</returns>
    protected override CharacterSettings LoadSettings(string profilePath) => DataSerializer.Load<CharacterSettings>(Assets, profilePath);
    /// <summary>
    /// 命中でHPを減らし、削り切られた場合は同じ被弾処理内で全回復する。
    /// </summary>
    /// <param name="damage">受け付けたDamage量</param>
    /// <returns>即時回復する前に実際に減ったHP量</returns>
    protected override float ApplyHealthDamage(float damage) {

        float applied = Health.ApplyDamage(damage);
        if (!Health.IsAlive) {

            Health.Reset();

        }
        return applied;

    }
    /// <summary>
    /// 命中を受けても移動や攻撃の反応へ遷移しない。
    /// </summary>
    /// <param name="damage">ダメージ情報</param>
    protected override void OnDamaged(DamageInfo damage) {

    }
    /// <summary>
    /// 復元時も攻撃状態を作らない。
    /// </summary>
    protected override void OnReset() {

    }
    /// <summary>
    /// 上から落下し、Cubeの底面を地面へ接地させる。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの秒数</param>
    public override void Update(float deltaSeconds) {

        Motor.StepVertical(deltaSeconds * TimeScale);

    }

}
