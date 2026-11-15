namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1本の回廊の内側・外側の半径と上面の高さ。
/// </summary>
public sealed class DragonLane {

    /// <summary>
    /// 内側の縁の半径（m）を取得または設定する。
    /// </summary>
    public float Inner { get; set; }
    /// <summary>
    /// 外側の縁の半径（m）を取得または設定する。
    /// </summary>
    public float Outer { get; set; }
    /// <summary>
    /// 上面の高さ（m）を取得または設定する。
    /// </summary>
    public float Top { get; set; }
    /// <summary>
    /// この回廊を回すGameObjectの名前を取得または設定する。
    /// </summary>
    public string Platform { get; set; } = "";
    /// <summary>
    /// 回廊の幅の中央の半径（m）を取得する。
    /// </summary>
    internal float Middle => (Inner + Outer) * 0.5f;

}
