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
    /// 最大HPに対する現在HPの比率を取得する。
    /// </summary>
    internal float Ratio => Current / Maximum;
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

            throw new ArgumentOutOfRangeException(nameof(maximum));

        }

        Maximum = maximum;
        Current = maximum;

    }
    /// <summary>
    /// Damageを減算する。HPは0未満にしない。
    /// </summary>
    /// <param name = "damage">0以上のDamage</param>
    internal void ApplyDamage(float damage) {

        if (!float.IsFinite(damage) || damage < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(damage));

        }

        Current = Math.Max(0.0f, Current - damage);

    }
    /// <summary>
    /// HPを最大値へ戻す。
    /// </summary>
    internal void Reset() {

        Current = Maximum;

    }

}
