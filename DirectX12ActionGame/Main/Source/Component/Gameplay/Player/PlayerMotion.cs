using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Characterの位置とMotorだけを行動へ公開する。
/// </summary>
internal sealed class PlayerMotion {

    /// <summary>
    /// 共通Characterを保持する。
    /// </summary>
    private readonly Character _actor;

    /// <summary>
    /// 移動操作を取得する。
    /// </summary>
    public CharacterMotor Motor => _actor.Motor;
    /// <summary>
    /// 論理位置を取得する。
    /// </summary>
    public Vector3 Position => _actor.Position;
    /// <summary>
    /// 前方を取得する。
    /// </summary>
    public Vector3 Forward => _actor.Forward;
    /// <summary>
    /// 照準中心を取得する。
    /// </summary>
    public Vector3 AimPoint => _actor.AimPoint;

    /// <summary>
    /// 位置の取得元を保持する。
    /// </summary>
    /// <param name = "actor">共通Character</param>
    internal PlayerMotion(Character actor) {

        _actor = actor;

    }

}

