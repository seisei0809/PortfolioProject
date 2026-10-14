using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1つのBoneのKeyframe列。
/// </summary>
public sealed class PoseTrack {

    /// <summary>
    /// Skeleton Node名を取得または設定する。
    /// </summary>
    public string Node { get; set; } = string.Empty;
    /// <summary>
    /// Keyframeの一覧を取得または設定する。
    /// </summary>
    public List<PoseKey> Keys { get; set; } = [];

    /// <summary>
    /// 指定秒の回転を、前後のKeyの球面線形補間で求める。最初のKeyより前と最後のKeyより後は端の値を使う。
    /// </summary>
    /// <param name = "time">Pose上の秒</param>
    /// <returns>Bone Local空間の回転</returns>
    public Quaternion Evaluate(float time) {

        if (time <= Keys[0].Time) {

            return Keys[0].ToQuaternion();

        }

        for (int index = 1; index < Keys.Count; ++index) {

            if (time <= Keys[index].Time) {

                PoseKey previous = Keys[index - 1];
                PoseKey next = Keys[index];
                float span = next.Time - previous.Time;
                float k = span > 0.0f ? (time - previous.Time) / span : 1.0f;
                // Key間はSmoothstepで出入りをなめらかにする。
                k = k * k * (3.0f - 2.0f * k);
                return Quaternion.Slerp(previous.ToQuaternion(), next.ToQuaternion(), k);

            }

        }

        return Keys[^1].ToQuaternion();

    }

}


