using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 再生中のEffectと、追従・時間倍率の状態。
/// </summary>
internal sealed class ActiveEffekseerEffect {

    /// <summary>
    /// 再生中のInstanceを取得する。
    /// </summary>
    public required EffekseerInstance Instance { get; init; }
    /// <summary>
    /// Effectを出したCharacterを取得する。いなければnull。
    /// </summary>
    public Character? Owner { get; init; }
    /// <summary>
    /// 所有者の時間グループを上書きするグループを取得する。
    /// </summary>
    public string? TimeGroup { get; init; }
    /// <summary>
    /// 所有者へ追従するかを取得する。
    /// </summary>
    public bool Attach { get; init; }
    /// <summary>
    /// 追従時の所有者基準Offset（右・上・前）を取得する。
    /// </summary>
    public Vector3 LocalOffset { get; init; }
    /// <summary>
    /// 生成時に指定されたEuler角、度を取得する。
    /// </summary>
    public Vector3 Rotation { get; init; }
    /// <summary>
    /// 生成時の所有者のY軸角、度を取得する。
    /// </summary>
    public float SpawnYaw { get; init; }
    /// <summary>
    /// 時間倍率を掛ける前の再生速度を取得する。
    /// </summary>
    public float BaseSpeed { get; init; }
    /// <summary>
    /// Effectへ設定済みの再生速度を取得または設定する。
    /// </summary>
    public float AppliedSpeed { get; set; }
    /// <summary>
    /// 追従する骨の名前を取得または設定する。空なら骨には追従しない。
    /// </summary>
    public string Bone { get; set; } = string.Empty;
    /// <summary>
    /// 止めるまでの所有者の残り行動秒数を取得または設定する。0以下なら寿命を設けない。
    /// </summary>
    public float LifetimeRemaining { get; set; }

}
