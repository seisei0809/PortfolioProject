namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の経路の点を、何を基準に書くか。World以外は基準の右・上・正面で位置を書き、向きも正面からの角度で書く。Dragonは台本の対象のボス（台本のJSONの値なので名前は変えない）。
/// </summary>
public enum CinematicPathAnchor {

    // World座標そのもの
    World,
    // 演出の座標系の原点（呼出側が指定、省略時は開始時のプレイヤーの足元）
    Frame,
    // 開始時のプレイヤーの足元
    Player,
    // 開始時のボスの位置
    Dragon,
    // ステージの中央
    Center,
    // ステージの中央。正面は中央から直前の点への水平の向きで、続くOutwardの点は同じ向きを使う
    Outward

}
