using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Native;

/// <summary>
/// Native Modelの生成条件をまとめた変更不能な値。
/// </summary>
internal readonly record struct ModelCreation {

    /// <summary>
    /// Native Modelの生成条件のConfigAssetPathを取得する。
    /// </summary>
    public required string ConfigAssetPath { get; init; }
    /// <summary>
    /// Native Modelの生成条件のInstanceNameを取得する。
    /// </summary>
    public required string InstanceName { get; init; }
    /// <summary>
    /// 位置・回転・Scaleを持つScene Transformを取得する。
    /// </summary>
    public required Transform Transform { get; init; }
    /// <summary>
    /// 開始時のTake名。未指定ならModelの設定を使うを取得する。
    /// </summary>
    public required string? InitialAnimation { get; init; }
    /// <summary>
    /// Native Modelの生成条件のUseInstancingを取得する。
    /// </summary>
    public required bool UseInstancing { get; init; }
    /// <summary>
    /// Native Modelの生成条件のUseSkinningを取得する。
    /// </summary>
    public required bool UseSkinning { get; init; }
    /// <summary>
    /// Native Modelの生成条件のUseMorphTargetsを取得する。
    /// </summary>
    public required bool UseMorphTargets { get; init; }
    /// <summary>
    /// Native Modelの生成条件のUseSwayを取得する。
    /// </summary>
    public required bool UseSway { get; init; }
    /// <summary>
    /// 0ならAsset設定、正値なら元座標を保持してmへ変換する倍率を取得する。
    /// </summary>
    public float SourceUnitScale { get; init; }

    /// <summary>
    /// 指定を省略した再生・合成項目へ既定値を設定する。
    /// </summary>
    public ModelCreation() {

    }

}

/// <summary>
/// Physics掃引の条件をまとめた変更不能な値。
/// </summary>
internal readonly record struct PhysicsRay {

    /// <summary>
    /// Rayまたは照準検索を始めるWorld位置を取得する。
    /// </summary>
    public required Vector3 Origin { get; init; }
    /// <summary>
    /// 今回の行動で固定するWorld空間の移動方向を取得する。
    /// </summary>
    public required Vector3 Direction { get; init; }
    /// <summary>
    /// 配置または距離判定に使う長さを取得する。
    /// </summary>
    public required float Distance { get; init; }
    /// <summary>
    /// Physics掃引の条件のCollisionLayerを取得する。
    /// </summary>
    public required uint CollisionLayer { get; init; }
    /// <summary>
    /// Physics掃引の条件のCollisionMaskを取得する。
    /// </summary>
    public required uint CollisionMask { get; init; }
    /// <summary>
    /// Physics掃引の条件のCollisionIdを取得する。
    /// </summary>
    public required uint CollisionId { get; init; }
    /// <summary>
    /// Physics掃引の条件のIgnoredCollisionIdsを取得する。
    /// </summary>
    public required uint IgnoredCollisionIds { get; init; }
    /// <summary>
    /// Physics掃引の条件のHitTriggersを取得する。
    /// </summary>
    public required bool HitTriggers { get; init; }
    /// <summary>
    /// Physics掃引の条件のHitStaticを取得する。
    /// </summary>
    public required bool HitStatic { get; init; }
    /// <summary>
    /// Physics掃引の条件のHitDynamicを取得する。
    /// </summary>
    public required bool HitDynamic { get; init; }

    /// <summary>
    /// 指定を省略した再生・合成項目へ既定値を設定する。
    /// </summary>
    public PhysicsRay() {

    }

}


