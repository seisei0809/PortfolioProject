namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 回避に使うスタミナ。消費すると少し待ってから最大値に対する割合で回復する。
/// 属性で最大値が変わった時は、残りの割合を保って最大値だけを差し替える。
/// </summary>
internal sealed class PlayerStamina {

    /// <summary>
    /// 消費量と回復の設定を保持する。
    /// </summary>
    private readonly PlayerStaminaSettings _settings;
    /// <summary>
    /// 回復が始まるまでの残り秒数を保持する。
    /// </summary>
    private float _regenDelayRemaining;

    /// <summary>
    /// 現在の量を取得する。
    /// </summary>
    internal float Current { get; private set; }
    /// <summary>
    /// 最大値を取得する。
    /// </summary>
    internal float Maximum { get; private set; }
    /// <summary>
    /// 回避の消費判定とHUDで共有する、現在の回避1回分の必要量を取得する。
    /// </summary>
    internal float DodgeCost => _settings.DodgeCost;
    /// <summary>
    /// PlayerStaminaを設定と最大値で初期化する。
    /// </summary>
    /// <param name = "settings">消費量と回復の設定</param>
    /// <param name = "maximum">最大値</param>
    internal PlayerStamina(PlayerStaminaSettings settings, float maximum) {

        _settings = settings ?? throw new ArgumentNullException(nameof(settings), "参照にはnullを指定できません。");
        Maximum = maximum;
        Current = maximum;

    }
    /// <summary>
    /// 回避1回分を消費する。足りなければ消費せずfalseを返す。
    /// </summary>
    /// <returns>消費できた場合はtrue</returns>
    internal bool TryConsumeDodge() {

        if (Current < DodgeCost) {

            return false;

        }

        Current -= DodgeCost;
        _regenDelayRemaining = _settings.RegenDelay;
        return true;

    }
    /// <summary>
    /// 続けて使う行動の分を消費し、回復を待たせる。使い切った時はfalseを返す。
    /// </summary>
    /// <param name = "amount">このFrameで消費する量</param>
    /// <returns>まだ残っている場合はtrue</returns>
    internal bool ConsumeContinuous(float amount) {

        Current = MathF.Max(0.0f, Current - amount);
        _regenDelayRemaining = _settings.RegenDelay;
        return Current > 0.0f;

    }
    /// <summary>
    /// 回復の待ち時間を進め、待ち終わっていれば回復させる。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    internal void Update(float deltaSeconds) {

        if (_regenDelayRemaining > 0.0f) {

            _regenDelayRemaining = MathF.Max(0.0f, _regenDelayRemaining - deltaSeconds);
            return;

        }

        // 共通の回復割合へ現在の最大値を掛け、属性ごとの回復量へ換算する。
        Current = MathF.Min(Maximum, Current + Maximum * _settings.RegenRatioPerSecond * deltaSeconds);

    }
    /// <summary>
    /// 最大値を差し替える。残りの割合は保つ。
    /// </summary>
    /// <param name = "maximum">新しい最大値</param>
    internal void SetMaximum(float maximum) {

        float ratio = Maximum > 0.0f ? Current / Maximum : 1.0f;
        Maximum = maximum;
        Current = maximum * ratio;

    }
    /// <summary>
    /// 満タンへ戻す。再戦時に使う。
    /// </summary>
    internal void Refill() {

        Current = Maximum;
        _regenDelayRemaining = 0.0f;

    }

}
