using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// 親子のTransformを合成し、Worldの姿勢と親から見た姿勢を変換する。
/// </summary>
internal static class TransformHierarchy {

    /// <summary>
    /// Transformを行ベクトル用の行列へ変換する。
    /// </summary>
    /// <param name="value">変換する位置・回転・倍率</param>
    /// <returns>拡縮・回転・移動をまとめた行列</returns>
    internal static Matrix4x4 Matrix(Transform value) => Matrix4x4.CreateScale(value.Scale[0], value.Scale[1], value.Scale[2])
        * Matrix4x4.CreateFromYawPitchRoll(float.DegreesToRadians(value.Rotation[1]), float.DegreesToRadians(value.Rotation[0]), float.DegreesToRadians(value.Rotation[2]))
        * Matrix4x4.CreateTranslation(value.Position[0], value.Position[1], value.Position[2]);
    /// <summary>
    /// 自分から最上位の親までの姿勢を合成する。
    /// </summary>
    /// <param name="owner">Worldの姿勢を調べるGameObject</param>
    /// <returns>親の動きを含めた行列</returns>
    internal static Matrix4x4 World(GameObject owner) {

        Matrix4x4 result = Matrix(owner.Transform);
        for (GameObject? parent = owner.Parent; parent is not null; parent = parent.Parent) {

            result *= Matrix(parent.Transform);

        }
        return result;

    }
    /// <summary>
    /// 指定したWorld姿勢を保つための、親から見たTransformを求める。
    /// </summary>
    /// <param name="world">保ちたいWorldの姿勢</param>
    /// <param name="parent">接続する親</param>
    /// <returns>子へ設定するTransform</returns>
    internal static Transform Relative(Matrix4x4 world, GameObject parent) {

        if (!Matrix4x4.Invert(World(parent), out Matrix4x4 inverse)) {

            throw new InvalidOperationException("倍率が0の親にはWorldの姿勢を保って接続できません。");

        }
        Transform result = new();
        Apply(world * inverse, result);
        return result;

    }
    /// <summary>
    /// 行列を位置・回転・倍率へ分解して書き込む。
    /// </summary>
    /// <param name="matrix">分解する姿勢</param>
    /// <param name="destination">書き込み先</param>
    internal static void Apply(Matrix4x4 matrix, Transform destination) {

        if (!Matrix4x4.Decompose(matrix, out Vector3 scale, out Quaternion q, out Vector3 position)) {

            throw new InvalidOperationException("親子の姿勢を位置・回転・倍率へ分解できません。");

        }
        float pitch = MathF.Asin(Math.Clamp(2 * (q.W * q.X - q.Y * q.Z), -1, 1));
        float yaw = MathF.Atan2(2 * (q.W * q.Y + q.X * q.Z), 1 - 2 * (q.X * q.X + q.Y * q.Y));
        float roll = MathF.Atan2(2 * (q.W * q.Z + q.X * q.Y), 1 - 2 * (q.X * q.X + q.Z * q.Z));
        destination.Position[0] = position.X;
        destination.Position[1] = position.Y;
        destination.Position[2] = position.Z;
        destination.Rotation[0] = float.RadiansToDegrees(pitch);
        destination.Rotation[1] = float.RadiansToDegrees(yaw);
        destination.Rotation[2] = float.RadiansToDegrees(roll);
        destination.Scale[0] = scale.X;
        destination.Scale[1] = scale.Y;
        destination.Scale[2] = scale.Z;

    }

}
