namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーの登場演出の段階を定義する。
/// </summary>
public enum WarpIntroPhase {

    // 最初のUpdateを待っている。
    Waiting,
    // 魔法陣が広がっている。
    Circle,
    // 地面から光の線が立ち上っている。
    Pillar,
    // 足元から体を形作っている。
    Forming,
    // 魔法陣と光が消えていく。
    Settle,
    // 演出を終えた。
    Finished

}
