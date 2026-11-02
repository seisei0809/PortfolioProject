namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精1体の発射指示。飛び出すまでの待ちと、この妖精が飛ぶ軌跡をまとめた変更不能な値。
/// </summary>
internal readonly record struct FairyStrike {

    /// <summary>
    /// 飛び出すまでの待ち秒数を取得する。
    /// </summary>
    public required float DelaySeconds { get; init; }
    /// <summary>
    /// この妖精が飛ぶ軌跡（直線の突撃・横薙ぎ）を取得する。
    /// </summary>
    public required IFairyFlight Flight { get; init; }

    /// <summary>
    /// 省略可能な項目を既定値のまま発射情報を作る。必須項目はobject initializerで指定する。
    /// </summary>
    public FairyStrike() {

    }

}
