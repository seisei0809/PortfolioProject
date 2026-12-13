namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾を受けた結果、ボスに起きる反応。
/// </summary>
internal enum BossDamageOutcome {

    /// <summary>
    /// 反応しない（スーパーアーマーで耐える）。
    /// </summary>
    None,
    /// <summary>
    /// 小さく怯む。
    /// </summary>
    Flinch,
    /// <summary>
    /// Breakゲージが満タンになり、崩れる。
    /// </summary>
    Break

}

/// <summary>
/// 怯み（ダメージの累積がしきい値を超えると怯む）とBreakゲージ（満タンで崩れる）を管理する。
/// HPやStateには触れず、被弾を受けた結果だけを返す。
/// </summary>
internal sealed class BossDefense {

    /// <summary>
    /// 怯みとBreakの設定を保持する。
    /// </summary>
    private readonly BossDefenseSettings _settings;
    /// <summary>
    /// 最後に被弾してからの秒数を保持する。Breakゲージが減り始めるまでの待ちに使う。
    /// </summary>
    private float _sinceDamage;

    /// <summary>
    /// 怯みのためのダメージ累積量を取得する。
    /// </summary>
    internal float Armor { get; private set; }
    /// <summary>
    /// Breakゲージの現在値を取得する。
    /// </summary>
    internal float BreakGauge { get; private set; }
    /// <summary>
    /// Breakゲージの最大値に対する割合を取得する。
    /// </summary>
    internal float BreakRatio => BreakGauge / _settings.BreakMaximum;
    /// <summary>
    /// 崩れている最中かを取得する。この間は動かなくなるだけで、受けるダメージは変えない。ゲージも溜めない。
    /// </summary>
    internal bool IsBroken { get; private set; }
    /// <summary>
    /// 設定を受け取って初期化する。
    /// </summary>
    /// <param name="settings">怯みとBreakの設定</param>
    internal BossDefense(BossDefenseSettings settings) {

        _settings = settings;

    }
    /// <summary>
    /// 被弾を累積し、怯むかBreakするかを返す。崩れている間は何も起きない。
    /// </summary>
    /// <param name="damage">受けたダメージ</param>
    /// <param name="breakMultiplier">攻撃ごとのBreak量の倍率（強攻撃の溜め切りなど）</param>
    /// <param name="fixedGain">補正を受けない固定ゲージ量。nullなら通常の計算</param>
    /// <returns>ボスに起きる反応</returns>
    internal BossDamageOutcome Receive(float damage, float breakMultiplier = 1.0f, float? fixedGain = null) {

        _sinceDamage = 0.0f;
        if (IsBroken) {

            return BossDamageOutcome.None;

        }

        float gain = fixedGain ?? damage * _settings.BreakPerDamage * breakMultiplier;
        BreakGauge = Math.Min(_settings.BreakMaximum, BreakGauge + gain);
        if (BreakGauge >= _settings.BreakMaximum) {

            return BossDamageOutcome.Break;

        }

        Armor += damage;
        if (Armor >= _settings.ArmorThreshold) {

            Armor = 0.0f;
            return BossDamageOutcome.Flinch;

        }

        return BossDamageOutcome.None;

    }
    /// <summary>
    /// 時間で怯みの累積とBreakゲージを減らす。Breakゲージは最後に攻撃を受けてからbreakDecayDelay秒たつと、一定の速さで減り始める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void Update(float deltaSeconds) {

        _sinceDamage += deltaSeconds;
        Armor = Math.Max(0.0f, Armor - _settings.ArmorDecayPerSecond * deltaSeconds);
        if (!IsBroken && _sinceDamage > _settings.BreakDecayDelay) {

            BreakGauge = Math.Max(0.0f, BreakGauge - _settings.BreakDecayPerSecond * deltaSeconds);

        }

    }
    /// <summary>
    /// 崩れた状態に入る。ゲージは満タンに保つ。
    /// </summary>
    internal void BeginBreak() {

        IsBroken = true;
        BreakGauge = _settings.BreakMaximum;

    }
    /// <summary>
    /// 崩れた状態を一度だけ解除する。解除後に溜め直したゲージは重ねて消さない。
    /// </summary>
    internal void EndBreak() {

        // 立ち上がり開始とState終了の両方から呼ばれても、新しく受けた命中をリセットしない。
        if (!IsBroken) {

            return;

        }
        IsBroken = false;
        BreakGauge = 0.0f;
        Armor = 0.0f;

    }
    /// <summary>
    /// 再戦のために全ての値を初期状態へ戻す。
    /// </summary>
    internal void Reset() {

        IsBroken = false;
        BreakGauge = 0.0f;
        Armor = 0.0f;
        _sinceDamage = 0.0f;

    }

}
