namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精が平行な爪の軌跡を描く横薙ぎの調整値。
/// </summary>
public sealed class FairySweepSettings {

    /// <summary>
    /// 横薙ぎの左右方向の半径をメートルで取得または設定する。
    /// </summary>
    public float Radius { get; set; }
    /// <summary>
    /// 到着位置へ置く箱の全幅・全高・奥行き（m）を取得または設定する。
    /// </summary>
    public float[] HitboxSize { get; set; } = [];
    /// <summary>
    /// 左から右は正、右から左は負の掃引角度を取得または設定する。
    /// </summary>
    public float Degrees { get; set; }
    /// <summary>
    /// 手元から弧の始点へ集まる秒数を取得または設定する。
    /// </summary>
    public float EntrySeconds { get; set; }
    /// <summary>
    /// 弧を描く秒数を取得または設定する。
    /// </summary>
    public float Seconds { get; set; }
    /// <summary>
    /// 隣の爪との高さの間隔をメートルで取得または設定する。
    /// </summary>
    public float Spacing { get; set; }

}
