using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// EffekseerSpawnerで1つのEffectを再生するための設定。必須の値だけを受け取り、任意の値は既定値のまま使える。
/// </summary>
internal sealed record EffekseerSpawnRequest {

    /// <summary>
    /// 再生するEffect FileのPack内Pathを取得する。
    /// </summary>
    internal required string Effect { get; init; }
    /// <summary>
    /// World空間の発生位置を取得する。骨に追従する時は骨の位置の基準になる。
    /// </summary>
    internal required Vector3 Position { get; init; }
    /// <summary>
    /// X・Y・Z軸のEuler角（度）を取得する。
    /// </summary>
    internal Vector3 RotationDegrees { get; init; } = Vector3.Zero;
    /// <summary>
    /// 全軸へ掛ける拡大率を取得する。
    /// </summary>
    internal float Scale { get; init; } = 1.0f;
    /// <summary>
    /// 再生速度を取得する（1で通常）。
    /// </summary>
    internal float Speed { get; init; } = 1.0f;
    /// <summary>
    /// 行動を所有するCharacterを取得する。いれば時間倍率を再生速度へ反映する。
    /// </summary>
    internal Character? Owner { get; init; }
    /// <summary>
    /// 再生の時間グループを取得する。nullなら所有者のグループを使う。
    /// </summary>
    internal string? TimeGroup { get; init; }
    /// <summary>
    /// 所有者の位置と向きへ追従するかを取得する。
    /// </summary>
    internal bool Attach { get; init; }
    /// <summary>
    /// 軸ごとの拡大率を取得する。nullなら等倍。
    /// </summary>
    internal Vector3? Stretch { get; init; }
    /// <summary>
    /// 止めるまでの所有者の行動秒数を取得する。0なら自然に終わるまで。
    /// </summary>
    internal float Lifetime { get; init; }
    /// <summary>
    /// 追従させる所有者のModelの骨の名前を取得する。空なら骨には追従しない。
    /// </summary>
    internal string Bone { get; init; } = string.Empty;

}
