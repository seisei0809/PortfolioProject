using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 生きている他のCharacterと身体の高さと半径が重なった時に、水平に離して重なりを解く。
/// </summary>
internal static class CharacterBodySeparation {

    /// <summary>
    /// 同じ位置とみなせる水平距離（m）を保持する。この距離より近い時は後ろ向きへ離す。
    /// </summary>
    private const float CoincidentDistance = 0.001f;

    /// <summary>
    /// 指定したCharacterを、生きている他のCharacterとの重なり分だけ水平に離す。両方のCharacterが同じ処理をする。
    /// </summary>
    /// <param name = "self">押し出されるCharacter</param>
    internal static void Separate(Character self) {

        if (!self.BodySeparationEnabled || self.PhasedOut || self.Settings.BodyRadius <= 0.0f || !self.IsAlive || self.Settings.Kinematic) {

            return;

        }

        (float Minimum, float Maximum)? selfRange = self.BodyVerticalRange;
        foreach (Character other in CombatRegistry.For(self.Scene).Characters) {

            if (ReferenceEquals(other,
                self) || !other.BodySeparationEnabled || other.PhasedOut || other.Settings.BodyRadius <= 0.0f || !other.IsAlive || !other.IsRuntimeReady) {

                continue;

            }

            // 上下に離れている相手は通過できる。空中の身体を地面まで延びる壁として扱わない。
            if (selfRange is { } own && other.BodyVerticalRange is { } target
                && (own.Maximum <= target.Minimum || target.Maximum <= own.Minimum)) {

                continue;

            }

            Vector3 away = GameMath.Flat(self.Position - other.Position);
            float minimum = self.Settings.BodyRadius + other.Settings.BodyRadius;
            float distance = away.Length();
            if (distance >= minimum) {

                continue;

            }

            Vector3 direction = distance > CoincidentDistance ? away / distance : -self.Motor.Forward;
            // 相手がKinematicなら押し戻しを全量にし、相手の位置は動かさない。
            float pushRatio = other.Settings.Kinematic ? 1.0f : self.Settings.BodyPushRatio;
            self.Motor.MoveHorizontal(direction * (minimum - distance) * pushRatio);

        }

    }

}
