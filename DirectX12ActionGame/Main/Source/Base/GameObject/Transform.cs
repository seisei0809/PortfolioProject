using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// GameObjectのPosition、degree Rotation、Scaleを保持する。
/// </summary>
public sealed class Transform {

    /// <summary>
    /// Positionを取得または設定する。
    /// </summary>
    public float[] Position { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// Rotationを取得または設定する。
    /// </summary>
    public float[] Rotation { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// Scaleを取得または設定する。
    /// </summary>
    public float[] Scale { get; set; } = [1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Positionを Vector3 として取得する。
    /// </summary>
    /// <returns>Worldの位置</returns>
    public Vector3 GetPosition() {

        return new Vector3(Position[0], Position[1], Position[2]);

    }

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate() {

        ValidateVector(Position, nameof(Position));
        ValidateVector(Rotation, nameof(Rotation));
        ValidateVector(Scale, nameof(Scale));

    }

    /// <summary>
    /// Vectorの設定値を検証する。
    /// </summary>
    /// <param name = "values">変換または検証する値一覧</param>
    /// <param name = "name">ValidateVectorで検索・設定する名前</param>
    private static void ValidateVector(float[] values, string name) {

        if (values.Length != 3) {

            throw new InvalidDataException($"Transform.{name} must contain three finite values.");

        }

        for (int index = 0; index < values.Length; ++index) {

            if (!float.IsFinite(values[index])) {

                throw new InvalidDataException($"Transform.{name} must contain three finite values.");

            }

        }

    }

}
