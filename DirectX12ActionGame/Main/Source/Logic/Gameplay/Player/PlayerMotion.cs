using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Characterの位置とMotorだけを行動へ公開する。
/// </summary>
internal sealed class PlayerMotion {

    // 地面を探す時に現在位置から下へ伸ばす距離（m）。
    private const float GroundProbeHeight = 100.0f;
    /// <summary>
    /// 共通Characterを保持する。
    /// </summary>
    private readonly Character _actor;
    /// <summary>
    /// 行動とスキルで共有する、所有元ごとの速度補正を保持する。
    /// </summary>
    private readonly PlayerSpeedModifiers _speedModifiers = new();

    /// <summary>
    /// 移動操作を取得する。
    /// </summary>
    public CharacterMotor Motor => _actor.Motor;
    /// <summary>
    /// 踏み切りと空中回避から落下へ引き継ぐ水平速度（m/s）を取得または設定する。
    /// </summary>
    internal Vector3 HorizontalVelocity { get; set; }
    /// <summary>
    /// 入力による移動速度へ掛ける補正を取得する。
    /// </summary>
    public float MovementSpeedScale => _speedModifiers.Movement;
    /// <summary>
    /// 論理位置を取得する。
    /// </summary>
    public Vector3 Position => _actor.Position;
    /// <summary>
    /// 前方を取得する。
    /// </summary>
    public Vector3 Forward => _actor.Forward;
    /// <summary>
    /// 足元の真下にある地面の高さを取得する。見つからなければ足元の高さを返す。
    /// </summary>
    public float GroundHeight => _actor.Motor.ProbeGroundHeight(GroundProbeHeight) ?? _actor.Position.Y;
    /// <summary>
    /// 照準中心を取得する。
    /// </summary>
    public Vector3 AimPoint => _actor.AimPoint;
    /// <summary>
    /// 地形用のRaycastを取得する。なければnull。
    /// </summary>
    internal Raycast? TerrainRaycast => _actor.TerrainRaycast;

    /// <summary>
    /// 攻撃と移動で共有する速度補正の管理を取得する。
    /// </summary>
    internal PlayerSpeedModifiers SpeedModifiers => _speedModifiers;
    /// <summary>
    /// 位置の取得元を保持する。
    /// </summary>
    /// <param name="actor">共通Character</param>
    internal PlayerMotion(Character actor) {

        _actor = actor;

    }
    /// <summary>
    /// 対象がいれば、その位置へ即座に向く。対象がいなければ向きを変えない。
    /// </summary>
    /// <param name="target">向く相手。nullなら何もしない</param>
    internal void FaceToward(Character? target) {

        if (target is not null) {

            Motor.FaceImmediately(target.Position - Position);

        }

    }

}

