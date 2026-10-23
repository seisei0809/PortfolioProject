namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーの移動入力と向きの判定に使うしきい値を1か所にまとめる。
/// </summary>
internal static class PlayerThresholds {

    // 移動入力を「入力あり」とみなす長さの二乗。攻撃・回避の向き決めと取消窓の移動判定で使う。
    internal const float MoveIntentSquared = 0.01f;
    // 乗るスキル中に進行方向を入力へ回すとみなす移動入力の長さの二乗。
    internal const float RideTurnInputSquared = 0.0025f;
    // ベクトルの向きが定まらないとみなす長さの二乗。正規化の前にゼロ割を避けるために使う。
    internal const float DegenerateDirectionSquared = 0.0001f;

}
