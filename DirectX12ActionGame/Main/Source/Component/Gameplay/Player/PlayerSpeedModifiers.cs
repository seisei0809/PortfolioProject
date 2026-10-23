namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 所有元ごとの速度補正を重ね、基準値を書き換えずに解除できるよう管理する。
/// </summary>
internal sealed class PlayerSpeedModifiers {

    /// <summary>
    /// 現在有効な攻撃速度倍率の積を取得する。
    /// </summary>
    internal float Attack => _sources.Values.Aggregate(1.0f, (product, value) => product * value.Attack);
    /// <summary>
    /// 現在有効な移動速度倍率の積を取得する。
    /// </summary>
    internal float Movement => _sources.Values.Aggregate(1.0f, (product, value) => product * value.Movement);
    /// <summary>
    /// 同じ所有元の倍率を置き換える。再発動で二重に重ねない。
    /// </summary>
    /// <param name="source">補正を所有する部品</param>
    /// <param name="attack">攻撃速度倍率</param>
    /// <param name="movement">移動速度倍率</param>
    internal void Set(object source, float attack, float movement) {

        ArgumentNullException.ThrowIfNull(source);
        if (!float.IsFinite(attack) || attack <= 0.0f || !float.IsFinite(movement) || movement <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(attack), "Speed multipliers must be positive and finite.");

        }
        _sources[source] = (attack, movement);

    }
    /// <summary>
    /// 指定した所有元の補正だけを取り除く。
    /// </summary>
    /// <param name="source">解除する補正の所有元</param>
    internal void Remove(object source) => _sources.Remove(source);

    /// <summary>
    /// 所有元と、その所有元が与える攻撃・移動の倍率を保持する。
    /// </summary>
    private readonly Dictionary<object, (float Attack, float Movement)> _sources = new(ReferenceEqualityComparer.Instance);

}
