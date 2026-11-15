namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出のカメラの位置を、何を基準にした座標で書くかを表す。
/// </summary>
public enum CinematicAnchor {

    // World座標そのもの
    World,
    // プレイヤーの足元と水平の向き（右・上・正面）を基準にした座標
    Player,
    // ボスの位置と水平の向き（右・上・正面）を基準にした座標
    Boss,
    // 演出の開始時のプレイヤーの足元と、演出が決めた水平の向き（右・上・正面）を基準にした座標
    Frame,
    // ステージの中央と、演出が決めた水平の向き（右・上・正面）を基準にした座標
    Center,
    // ボスの狙いの位置（胸の骨）とボスの水平の向きを基準にした座標
    BossAim,
    // プレイヤーの狙いの位置（胸）とプレイヤーの水平の向きを基準にした座標
    PlayerAim

}
