namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// CharacterのHPをComponentから切り離して計算する。
/// </summary>
internal sealed class CharacterHealth {

    /// <summary>
    /// 最大HPを取得する。
    /// </summary>
    internal float Maximum { get; }
    /// <summary>
    /// 現在のHPを取得する。
    /// </summary>
    internal float Current { get; private set; }
    /// <summary>
    /// HPが残っているかを取得する。
    /// </summary>
    internal bool IsAlive => Current > 0.0f;
    /// <summary>
    /// CharacterHealthを最大HPで初期化する。
    /// </summary>
    /// <param name = "maximum">最大HP</param>
    internal CharacterHealth(float maximum) {

        if (!float.IsFinite(maximum) || maximum <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(maximum), "指定された値が許容範囲外です。");

        }

        Maximum = maximum;
        Current = maximum;

    }
    /// <summary>
    /// Damageを減算する。HPは0未満にしない。
    /// </summary>
    /// <param name = "damage">0以上のDamage</param>
    /// <returns>残りHPを上限として実際に減った量</returns>
    internal float ApplyDamage(float damage) {

        if (!float.IsFinite(damage) || damage < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(damage), "指定された値が許容範囲外です。");

        }

        float before = Current;
        Current = Math.Max(0.0f, Current - damage);
        return before - Current;

    }
    /// <summary>
    /// HPを指定値へ設定する。最大値を超えず、0未満にもしない。
    /// </summary>
    /// <param name="value">設定するHP</param>
    internal void Set(float value) {

        if (!float.IsFinite(value)) {

            throw new ArgumentOutOfRangeException(nameof(value), "指定された値が許容範囲外です。");

        }

        Current = Math.Clamp(value, 0.0f, Maximum);

    }
    /// <summary>
    /// HPを最大値へ戻す。
    /// </summary>
    internal void Reset() {

        Current = Maximum;

    }

}
