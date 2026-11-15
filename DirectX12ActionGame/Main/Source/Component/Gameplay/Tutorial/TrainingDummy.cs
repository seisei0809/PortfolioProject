using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 対人操作の練習で上から現れる、倒れないCube。落下と接地を動かし、攻撃周期は別Componentへ任せる。
/// </summary>
[SceneComponent("TrainingDummy")]
public sealed class TrainingDummy : Character, IEnemyHudSource {

    /// <summary>
    /// 読み込み済みのProfile（名前・行動名・共通設定）を保持する。
    /// </summary>
    private TrainingDummyProfile _profile = new();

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
    /// ProfileのstateNameを行動名として取得する。Cubeの移動状態は切り替えない。
    /// </summary>
    public override string StateName => _profile.StateName;

    /// <summary>
    /// 通常の命中を受け付け、命中後の振動やスキルの付与を動かす。
    /// </summary>
    protected override bool IsInvulnerable => false;
    /// <summary>
    /// Profileの名前、分割しないHP、実際のデバフを共通HUDへ渡す。
    /// </summary>
    /// <returns>練習相手の表示用の状態</returns>
    BossStatusSnapshot IEnemyHudSource.GetHudStatus() => new(_profile.DisplayName, IsEffectivelyActive,
        Health.Current / Health.Maximum, false, 0, false, null, Debuffs.Snapshot()) { StageCount = 1 };
    /// <summary>
    /// 練習相手のProfileを読み込み、共通の調整値を返す。
    /// </summary>
    /// <param name="profilePath">ProfileのPath</param>
    /// <returns>共通Character設定</returns>
    protected override CharacterSettings LoadSettings(string profilePath) {

        _profile = TrainingDummyProfile.Load(Assets, profilePath);
        return _profile.Character;

    }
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
