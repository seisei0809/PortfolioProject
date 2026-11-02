namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// strikeイベントのshapeから判定範囲の形を生成する登録表。新しい形は継承したクラスと登録1行で足す。
/// </summary>
internal static class HitShapeRegistry {

    /// <summary>
    /// shapeの名前ごとの生成関数を保持する。生成時に必要な項目を検証する。
    /// </summary>
    private static readonly Dictionary<string, Func<StrikeTimelineEvent, HitShape>> s_factories = new(StringComparer.OrdinalIgnoreCase) {

        ["circle"] = e => new CircleHitShape(Positive(e.Radius, e, nameof(e.Radius))),
        ["fan"] = e => new FanHitShape(Positive(e.Radius, e, nameof(e.Radius)), Range(e.Angle, 1.0f, 360.0f, e, nameof(e.Angle))),
        ["line"] = e => new LineHitShape(Positive(e.Length, e, nameof(e.Length)), Positive(e.Width, e, nameof(e.Width)), e.Grow),
        ["rush"] = RushLineHitShape.Create,
        ["wave"] = e => new WaveHitShape(e),
        ["ring"] = e => new RingHitShape(Range(e.StartRadius, 0.0f, float.MaxValue, e, nameof(e.StartRadius)),
            Positive(e.Radius, e, nameof(e.Radius)), Positive(e.Thickness, e, nameof(e.Thickness)))

    };

    /// <summary>
    /// 新しい判定範囲の形を登録する。
    /// </summary>
    /// <param name="shape">shapeの名前</param>
    /// <param name="factory">strikeイベントから形を作る関数</param>
    internal static void Register(string shape, Func<StrikeTimelineEvent, HitShape> factory) => s_factories.Add(shape, factory);
    /// <summary>
    /// strikeイベントの設定から判定範囲の形を作る。未登録の名前や不正な値は例外にする。
    /// </summary>
    /// <param name="value">strikeイベント</param>
    /// <returns>判定範囲の形</returns>
    internal static HitShape Create(StrikeTimelineEvent value) => s_factories.TryGetValue(value.Shape,
        out Func<StrikeTimelineEvent, HitShape>? factory) ? factory(value) : throw new InvalidDataException($"未登録の攻撃形状です: {value.Shape}。指定できる値: {string.Join(", ", s_factories.Keys)}");

    /// <summary>
    /// 0より大きい有限値であることを確かめる。
    /// </summary>
    /// <param name="value">検証する値</param>
    /// <param name="owner">検証対象のstrikeイベント</param>
    /// <param name="name">項目名</param>
    /// <returns>検証済みの値</returns>
    private static float Positive(float value, StrikeTimelineEvent owner,
        string name) => float.IsFinite(value) && value > 0.0f ? value : throw new InvalidDataException($"攻撃形状'{owner.Shape}'の{name}には正の値を指定してください。");
    /// <summary>
    /// 範囲内の有限値であることを確かめる。
    /// </summary>
    /// <param name="value">検証する値</param>
    /// <param name="minimum">下限</param>
    /// <param name="maximum">上限</param>
    /// <param name="owner">検証対象のstrikeイベント</param>
    /// <param name="name">項目名</param>
    /// <returns>検証済みの値</returns>
    private static float Range(float value, float minimum, float maximum, StrikeTimelineEvent owner,
        string name) => float.IsFinite(value) && value >= minimum && value <= maximum ? value : throw new InvalidDataException($"攻撃形状'{owner.Shape}'の{name}は{minimum}から{maximum}の範囲で指定してください。");

}
