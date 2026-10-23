namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// EffekseerTimelineEventの型付きデータ。Effect・Offset・AtTarget・FaceAttack・RotationはEffectイベントと同じ意味で使う。
/// </summary>
public sealed class EffekseerTimelineEvent : EffectTimelineEvent {

    /// <summary>
    /// 全軸へ掛ける拡大率（0より大きい値）を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// 再生速度（0以上、1で通常）を取得または設定する。
    /// </summary>
    public float Speed { get; set; } = 1.0f;
    /// <summary>
    /// 再生中に所有者の位置と向きへ追従させるかを取得または設定する。
    /// </summary>
    public bool Attach { get; set; }
    /// <summary>
    /// 軸ごとの拡大率（X・Y・Z）を取得または設定する。Scaleへさらに掛ける。幅と長さが違う床の範囲表示に使う。
    /// </summary>
    public float[] Stretch { get; set; } = [1.0f, 1.0f, 1.0f];
    /// <summary>
    /// 再生を止めるまでの所有者の行動秒数を取得または設定する。所有者なしでは実時間。0なら自然に終わるまで再生する。
    /// </summary>
    public float Lifetime { get; set; }
    /// <summary>
    /// 追従させる所有者のModelの骨の名前を取得または設定する。空なら骨には追従せず、Offsetを足した位置に出す。
    /// </summary>
    public string Bone { get; set; } = string.Empty;
    /// <summary>
    /// 発生時の骨の水平位置を足元の床の高さへ投影し、その場へ衝撃を置くかを取得または設定する。
    /// </summary>
    public bool Grounded { get; set; }
    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public EffekseerTimelineEvent() {

        Type = "effekseer";

    }

}
