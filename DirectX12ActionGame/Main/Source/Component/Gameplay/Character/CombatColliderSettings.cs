using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘用Triggerの事前確保とFilter設定。
/// </summary>
public sealed class CombatColliderSettings {

    /// <summary>
    /// PhysXのFilter・表示設定を取得または設定する。
    /// </summary>
    public PhysicsTriggerSettings Trigger { get; set; } = new();
    /// <summary>
    /// 形状別の確保数を取得または設定する。
    /// </summary>
    public CombatColliderCapacity[] Pools { get; set; } = [];

    /// <summary>
    /// 形状名と確保数を検証する。
    /// </summary>
    /// <param name="path">設定の所在</param>
    internal void Validate(string path) {

        SettingsValidation.Require(Trigger is not null, path, "trigger settings and pool list required");
        SettingsValidation.NotNull(Pools, path, "trigger settings and pool list required");
        HashSet<PhysicsShape> seen = [];
        foreach (CombatColliderCapacity pool in Pools) {

            SettingsValidation.Require(Enum.TryParse(pool.Shape, true, out PhysicsShape shape) && Enum.IsDefined(shape) && seen.Add(shape) && pool.Capacity > 0, path, "unique supported shape and positive capacity required");

        }

    }

}

/// <summary>
/// 形状ごとの同時利用上限。
/// </summary>
public sealed class CombatColliderCapacity {

    /// <summary>
    /// 基本形状名を取得または設定する。
    /// </summary>
    public string Shape { get; set; } = string.Empty;
    /// <summary>
    /// ロード時に生成する個数を取得または設定する。
    /// </summary>
    public int Capacity { get; set; }

}
