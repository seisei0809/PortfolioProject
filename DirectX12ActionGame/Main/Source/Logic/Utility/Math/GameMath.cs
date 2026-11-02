using System.Numerics;

namespace Seisei3DActionGame;

/// <summary>
/// 複数の機能で同じ形のまま使われる、向き・角度・補間の式をまとめる。
/// </summary>
internal static class GameMath {

    // 黄金角（ラジアン）。点を放射状に均等に散らす配置で使う。
    /// <summary>
    /// 黄金角（ラジアン）を保持する。
    /// </summary>
    internal static readonly float GoldenAngle = MathF.PI * (3 - MathF.Sqrt(5));

    /// <summary>
    /// 正面の向きから、XZ平面で右へ向くベクトルを求める。Y軸との外積と同じ向きになる。
    /// </summary>
    /// <param name = "forward">正面の向き</param>
    /// <returns>右向きのベクトル（Yは0）</returns>
    internal static Vector3 RightOf(Vector3 forward) => new(forward.Z, 0.0f, -forward.X);
    /// <summary>
    /// 正面の向きから、XZ平面で左へ向くベクトルを求める。RightOfの逆向き。
    /// </summary>
    /// <param name = "forward">正面の向き</param>
    /// <returns>左向きのベクトル（Yは0）</returns>
    internal static Vector3 LeftOf(Vector3 forward) => new(-forward.Z, 0.0f, forward.X);
    /// <summary>
    /// 度（degree）をラジアンへ変換する。
    /// </summary>
    /// <param name = "degrees">度</param>
    /// <returns>ラジアン</returns>
    internal static float DegreesToRadians(float degrees) => degrees * MathF.PI / 180.0f;
    /// <summary>
    /// ラジアンを度（degree）へ変換する。
    /// </summary>
    /// <param name = "radians">ラジアン</param>
    /// <returns>度</returns>
    internal static float RadiansToDegrees(float radians) => radians * 180.0f / MathF.PI;
    /// <summary>
    /// XZ方向ベクトルからWorldのY軸回りのYaw（degree）を求める。
    /// </summary>
    /// <param name = "direction">XZ方向のベクトル（Yは使わない）</param>
    /// <returns>Yaw（degree）</returns>
    internal static float YawDegreesOf(Vector3 direction) => RadiansToDegrees(MathF.Atan2(direction.X, direction.Z));
    /// <summary>
    /// YawをXZ平面の単位方向ベクトルへ変換する。
    /// </summary>
    /// <param name = "yawDegrees">Yaw（degree）</param>
    /// <returns>XZ方向の単位ベクトル（Yは0）</returns>
    internal static Vector3 DirectionFromYaw(float yawDegrees) {

        float radians = DegreesToRadians(yawDegrees);
        return new Vector3(MathF.Sin(radians), 0.0f, MathF.Cos(radians));

    }
    /// <summary>
    /// 度単位のPitchとYawから前方の単位ベクトルを求める。Pitchは正で見下ろす。
    /// </summary>
    /// <param name="pitchDegrees">X軸回りの角度</param>
    /// <param name="yawDegrees">Y軸回りの角度</param>
    /// <returns>World空間での前方向</returns>
    internal static Vector3 DirectionFromEuler(float pitchDegrees, float yawDegrees) {

        float pitch = DegreesToRadians(pitchDegrees);
        float yaw = DegreesToRadians(yawDegrees);
        return Vector3.Normalize(new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), -MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch)));

    }
    /// <summary>
    /// 既存のEuler角の先頭2要素から前方向を求める。Rollは前方向に影響しない。
    /// </summary>
    /// <param name="rotationDegrees">Pitch、Yaw、Rollの順に並ぶ角度</param>
    /// <returns>World空間での前方向</returns>
    internal static Vector3 DirectionFromEuler(ReadOnlySpan<float> rotationDegrees) => DirectionFromEuler(rotationDegrees[0], rotationDegrees[1]);
    /// <summary>
    /// ベクトルの高さ（Y）を0にした水平成分を求める。
    /// </summary>
    /// <param name = "value">元のベクトル</param>
    /// <returns>XZ平面上のベクトル（Yは0）</returns>
    internal static Vector3 Flat(Vector3 value) => new(value.X, 0.0f, value.Z);
    /// <summary>
    /// ベクトルの水平成分の単位方向を求める。水平の長さが小さすぎる時は既定の向きを返す。
    /// </summary>
    /// <param name = "value">元のベクトル</param>
    /// <param name = "minimumLengthSquared">方向として扱う水平の長さの2乗の下限</param>
    /// <param name = "fallback">方向を決められない時の向き</param>
    /// <returns>水平の単位ベクトル、または既定の向き</returns>
    internal static Vector3 FlatDirection(Vector3 value, float minimumLengthSquared, Vector3 fallback) {

        Vector3 flat = Flat(value);
        return flat.LengthSquared() > minimumLengthSquared ? Vector3.Normalize(flat) : fallback;

    }
    /// <summary>
    /// 前方向から、右向きと上向きの直交基底を求める。Y軸を上として右手系で作る。
    /// </summary>
    /// <param name = "forward">前方向（単位ベクトル）</param>
    /// <param name = "right">右向きの単位ベクトル</param>
    /// <param name = "up">上向きの単位ベクトル</param>
    internal static void BasisFromForward(Vector3 forward, out Vector3 right, out Vector3 up) {

        right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, forward));
        up = Vector3.Cross(forward, right);

    }
    /// <summary>
    /// 縦の半画角と画面の縦横比から、横の半画角（ラジアン）を求める。
    /// </summary>
    /// <param name = "verticalHalfRadians">縦の半画角（ラジアン）</param>
    /// <param name = "aspect">縦横比（横 / 縦）</param>
    /// <returns>横の半画角（ラジアン）</returns>
    internal static float HorizontalHalfAngle(float verticalHalfRadians,
        float aspect) => MathF.Atan(MathF.Tan(verticalHalfRadians) * aspect);
    /// <summary>
    /// 0から1の進行率を、両端で速度0になるなめらかな値へ変える。
    /// </summary>
    /// <param name = "k">進行率（0から1）</param>
    /// <returns>なめらかに変えた進行率</returns>
    internal static float SmoothStep(float k) => k * k * (3.0f - 2.0f * k);
    /// <summary>
    /// 現在値を目標へ近づける指数減衰の割合を求める。フレーム時間に依存しない追従に使う。
    /// </summary>
    /// <param name = "rate">追従の強さ（大きいほど速く近づく）</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    /// <returns>目標へ近づける割合（0から1）</returns>
    internal static float ExpBlend(float rate, float deltaSeconds) => 1.0f - MathF.Exp(-rate * deltaSeconds);

}
