using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘中のCharacterを円柱として扱い、Cameraがその体の中へ入らないよう水平に押し出す。
/// </summary>
internal sealed class CameraBodyClearance {

    /// <summary>
    /// 足元から頭頂までの高さを、HurtboxHeightの何倍として扱うかを保持する。
    /// </summary>
    private const float BodyHeightPerHurtbox = 2.0f;
    /// <summary>
    /// 水平方向の向きが0とみなせる長さを保持する。
    /// </summary>
    private const float ZeroDirectionEpsilon = 1.0e-4f;
    /// <summary>
    /// 体の半径の外側に残す余白の距離を保持する。
    /// </summary>
    private readonly float _clearance;

    /// <summary>
    /// 体の余白を受け取って保持する。
    /// </summary>
    /// <param name = "clearance">敵の体の半径の外側に残す余白の距離</param>
    internal CameraBodyClearance(float clearance) {

        _clearance = clearance;

    }
    /// <summary>
    /// 敵の体を表す円柱の足元・半径・頭頂の高さを求める。
    /// </summary>
    /// <param name = "character">対象のCharacter</param>
    /// <returns>足元のWorld座標、水平な半径、足元から頭頂までの高さ</returns>
    internal static (Vector3 Base, float Radius, float Top) BodyOf(Character character) => (character.Position, character.Settings.BodyRadius, character.Settings.HurtboxHeight * BodyHeightPerHurtbox);
    /// <summary>
    /// 円柱の軸からの水平なずれを求める。Y成分は0にする。
    /// </summary>
    /// <param name = "position">測るWorld座標</param>
    /// <param name = "bodyBase">体の足元のWorld座標</param>
    /// <returns>軸から位置へ向かう水平なベクトル</returns>
    internal static Vector3 HorizontalOffset(Vector3 position, Vector3 bodyBase) {

        Vector3 fromBody = GameMath.Flat(position - bodyBase);
        return fromBody;

    }
    /// <summary>
    /// 体の半径と余白を合わせた、Cameraを離しておく水平距離を求める。
    /// </summary>
    /// <param name = "radius">体の水平な半径</param>
    /// <returns>半径に余白を足した距離</returns>
    internal float ClearanceFrom(float radius) => radius + _clearance;
    /// <summary>
    /// 頭頂より下で、余白込みの体の高さの上端を求める。
    /// </summary>
    /// <param name = "bodyBase">体の足元のWorld座標</param>
    /// <param name = "top">足元から頭頂までの高さ</param>
    /// <returns>余白を含めた上端のY座標</returns>
    internal float TopWithClearance(Vector3 bodyBase, float top) => bodyBase.Y + top + _clearance;
    /// <summary>
    /// Cameraの位置が戦闘中のCharacterの体の中へ入っていれば、体の外側（半径と余白の位置）へ水平に押し出す。体の頭頂より上にいる間は対象外。
    /// </summary>
    /// <param name = "position">押し出す前のCameraのWorld座標</param>
    /// <param name = "targets">押し出す対象のLock-on目印の一覧</param>
    /// <param name = "fallbackDirection">体の真上にいる時に出す向き</param>
    /// <returns>体の外へ出したCameraのWorld座標</returns>
    internal Vector3 PushOut(Vector3 position, IReadOnlyList<LockOnTarget> targets, Vector3 fallbackDirection) {

        foreach (LockOnTarget lockOn in targets) {

            if (!lockOn.IsTargetable || !lockOn.Character.IsRuntimeReady) {

                continue;

            }

            (Vector3 bodyBase, float bodyRadius, float bodyTop) = BodyOf(lockOn.Character);
            if (position.Y > TopWithClearance(bodyBase, bodyTop)) {

                continue;

            }

            Vector3 fromBody = HorizontalOffset(position, bodyBase);
            float limit = ClearanceFrom(bodyRadius);
            float length = fromBody.Length();
            if (length >= limit) {

                continue;

            }

            // 軸の真上にいる時は、呼び出し側が決めた向きへ出す。
            Vector3 direction = length > ZeroDirectionEpsilon ? fromBody / length : fallbackDirection;
            position = new Vector3(bodyBase.X + direction.X * limit, position.Y, bodyBase.Z + direction.Z * limit);

        }

        return position;

    }

}
