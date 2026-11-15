namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出のエフェクトや音を、何を基準に置くか。
/// </summary>
public enum CinematicCueAnchor {

    // World座標そのもの
    World,
    // 演出の座標系（原点と正面）
    Frame,
    // ステージの中央と、演出の座標系の正面
    Center,
    // ドラゴンの足元と向き
    Dragon,
    // ドラゴンの狙いの位置（胸）と向き
    DragonAim,
    // ドラゴンの骨と向き
    DragonBone,
    // プレイヤーの足元と向き
    Player,
    // プレイヤーの狙いの位置（胸）と向き
    PlayerAim,
    // プレイヤーの骨と向き
    PlayerBone

}
