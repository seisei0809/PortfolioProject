using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Effectの攻撃方向と相対OffsetをWorldへ変換する。
/// </summary>
internal static class TimelineEffectPlacement {

    /// <summary>
    /// Effectの角度補正へ攻撃方向のYawを重ねる。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "direction">今回の行動で固定するWorld空間の移動方向</param>
    /// <returns>本体とTrailへ掛けるX・Y・ZのEuler角、度</returns>
    internal static Vector3 Rotation(EffectTimelineEvent timelineEvent, Vector3 direction) {

        Vector3 rotation = new(timelineEvent.Rotation[0], timelineEvent.Rotation[1], timelineEvent.Rotation[2]);
        if (timelineEvent.FaceAttack) {

            rotation.Y += GameMath.YawDegreesOf(direction);

        }

        return rotation;

    }
    /// <summary>
    /// EffectのOffset（右・上・前）を所有者、または対象の位置へ加える。
    /// </summary>
    /// <param name = "owner">効果を出す所有者のCharacter</param>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name="fixedOrigin">着弾時に固定した中心。未指定なら所有者または対象</param>
    /// <returns>再生するWorld位置</returns>
    internal static Vector3 Position(Character owner, EffectTimelineEvent timelineEvent, Character? target, Vector3? fixedOrigin = null) {

        Vector3 forward = owner.Forward;
        Vector3 right = GameMath.RightOf(forward);
        Vector3 origin = fixedOrigin ?? (timelineEvent.AtTarget && target is not null ? target.AimPoint : owner.Position);
        return origin + right * timelineEvent.Offset[0] + Vector3.UnitY * timelineEvent.Offset[1] + forward * timelineEvent.Offset[2];

    }

}
