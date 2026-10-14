using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Animation Clipの上から重ねる、Boneごとの回転のKeyframe。1つの姿勢の変化を1つのJSONで書く。
/// 回転はBoneのLocal空間のEuler角（度、X / Y / Z）で書き、Key同士の間は球面線形補間する。
/// </summary>
public sealed class PoseClip {

    /// <summary>
    /// 読み込み済みPoseをPack内Pathごとに保持する。
    /// </summary>
    private static readonly Dictionary<string, PoseClip> s_cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 診断用の名前を取得または設定する。
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// 全体の秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// 最後まで再生したら先頭へ戻るかを取得または設定する。
    /// </summary>
    public bool Loop { get; set; }
    /// <summary>
    /// BoneごとのKeyframeの一覧を取得または設定する。
    /// </summary>
    public List<PoseTrack> Tracks { get; set; } = [];

    /// <summary>
    /// Pack内PathのPoseを読み込み、検証してCacheする。
    /// </summary>
    /// <param name = "assets">Pack読み込みに使うAssetManager</param>
    /// <param name = "logicalPath">Pose JSONのPack内Path</param>
    /// <returns>検証済みのPose</returns>
    public static PoseClip Load(AssetManager assets, string logicalPath) {

        ArgumentNullException.ThrowIfNull(assets);
        if (s_cache.TryGetValue(logicalPath, out PoseClip? cached)) {

            return cached;

        }

        PoseClip clip = DataSerializer.Load<PoseClip>(assets, logicalPath);
        if (!(clip.Duration > 0.0f) || clip.Tracks is null || clip.Tracks.Any(track => track is null || string.IsNullOrWhiteSpace(track.Node) || track.Keys is null || track.Keys.Count == 0 || track.Keys.Any(key => key is null || !float.IsFinite(key.Time) || key.Time < 0.0f || key.Time > clip.Duration || key.Rotation is not { Length: 3 } || key.Rotation.Any(value => !float.IsFinite(value))))) {

            throw new InvalidDataException($"Pose values are invalid: {logicalPath}");

        }

        // Keyは時刻順に並べておき、評価時に前後のKeyを順に探せるようにする。
        foreach (PoseTrack track in clip.Tracks) {

            track.Keys.Sort((left, right) => left.Time.CompareTo(right.Time));

        }

        s_cache.Add(logicalPath, clip);
        return clip;

    }
    /// <summary>
    /// 指定秒のBoneごとの回転を求める。
    /// </summary>
    /// <param name = "time">Pose上の秒</param>
    /// <param name = "result">Bone名ごとの回転を書き込む先</param>
    public void Evaluate(float time, Dictionary<string, Quaternion> result) {

        float t = Loop ? time % Duration : Math.Clamp(time, 0.0f, Duration);
        foreach (PoseTrack track in Tracks) {

            result[track.Node] = track.Evaluate(t);

        }

    }

}

