using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PoseClipを再生し、Boneの回転OffsetとしてModelへ重ねる。
/// 切り替え時は直前に重ねていた回転から次のPoseへ指定秒で補間し、停止時は回転なしへ戻してからOffsetを外す。
/// </summary>
internal sealed class PosePlayer {

    /// <summary>
    /// 回転を重ねるModel Rendererを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 直前のFrameに重ねたBoneごとの回転を保持する。切り替えの補間元に使う。
    /// </summary>
    private readonly Dictionary<string, Quaternion> _applied = new(StringComparer.Ordinal);
    /// <summary>
    /// 補間の開始時点の回転を保持する。
    /// </summary>
    private readonly Dictionary<string, Quaternion> _from = new(StringComparer.Ordinal);
    /// <summary>
    /// 現在のPoseを評価した回転を書き込む作業用の表を保持する。
    /// </summary>
    private readonly Dictionary<string, Quaternion> _evaluated = new(StringComparer.Ordinal);
    /// <summary>
    /// 再生中のPoseを保持する。nullなら回転なしへ戻している途中か停止中。
    /// </summary>
    private PoseClip? _clip;
    /// <summary>
    /// 再生中のPoseの経過秒数を保持する。
    /// </summary>
    private float _time;
    /// <summary>
    /// 補間にかける秒数を保持する。
    /// </summary>
    private float _fadeSeconds;
    /// <summary>
    /// 補間の経過秒数を保持する。
    /// </summary>
    private float _fadeElapsed;

    /// <summary>
    /// 再生中のPoseの名前を取得する。何も重ねていない時は空文字。
    /// </summary>
    internal string CurrentName => _clip?.Name ?? string.Empty;

    /// <summary>
    /// PosePlayerを回転を重ねるModel Rendererで初期化する。
    /// </summary>
    /// <param name = "renderer">回転を重ねるModel Renderer</param>
    internal PosePlayer(RiggedModelRenderer renderer) {

        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));

    }
    /// <summary>
    /// Poseを先頭から再生する。直前の回転から指定秒で補間して入る。
    /// </summary>
    /// <param name = "clip">再生するPose</param>
    /// <param name = "fadeSeconds">補間にかける秒数</param>
    internal void Play(PoseClip clip, float fadeSeconds) {

        _clip = clip ?? throw new ArgumentNullException(nameof(clip));
        _time = 0.0f;
        BeginFade(fadeSeconds);

    }
    /// <summary>
    /// 回転なしへ指定秒で戻す。戻り終わったらOffsetを外す。
    /// </summary>
    /// <param name = "fadeSeconds">補間にかける秒数</param>
    internal void Stop(float fadeSeconds) {

        if (_clip is null && _applied.Count == 0) {

            return;

        }

        _clip = null;
        BeginFade(fadeSeconds);

    }
    /// <summary>
    /// 時間を進めて回転を求め、Modelへ重ねる。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    internal void Update(float deltaSeconds) {

        if (!_renderer.IsReady || (_clip is null && _applied.Count == 0)) {

            return;

        }

        _time += deltaSeconds;
        _fadeElapsed += deltaSeconds;
        float fade = _fadeSeconds > 0.0f ? Math.Clamp(_fadeElapsed / _fadeSeconds, 0.0f, 1.0f) : 1.0f;
        // 補間元にあって次のPoseにないBoneは、回転なしへ向かって戻す。
        _evaluated.Clear();
        _clip?.Evaluate(_time, _evaluated);
        foreach (string node in _from.Keys) {

            _evaluated.TryAdd(node, Quaternion.Identity);

        }

        _applied.Clear();
        foreach ((string node, Quaternion target)in _evaluated) {

            Quaternion start = _from.TryGetValue(node, out Quaternion value) ? value : Quaternion.Identity;
            Quaternion rotation = Quaternion.Slerp(start, target, fade);
            _renderer.SetNodeRotationOffset(node, rotation);
            _applied[node] = rotation;

        }

        // 停止の補間が終わったら、Offsetを外して何も重ねない状態へ戻す。
        if (_clip is null && fade >= 1.0f) {

            _renderer.ClearNodeRotationOffsets();
            _applied.Clear();
            _from.Clear();

        }

    }
    /// <summary>
    /// 何も重ねない状態へ即座に戻す。再戦時に使う。
    /// </summary>
    internal void Reset() {

        _clip = null;
        _applied.Clear();
        _from.Clear();
        if (_renderer.IsReady) {

            _renderer.ClearNodeRotationOffsets();

        }

    }

    /// <summary>
    /// 直前に重ねた回転を補間元として記録し、補間を始める。
    /// </summary>
    /// <param name = "fadeSeconds">補間にかける秒数</param>
    private void BeginFade(float fadeSeconds) {

        _from.Clear();
        foreach ((string node, Quaternion rotation)in _applied) {

            _from[node] = rotation;

        }

        _fadeSeconds = MathF.Max(0.0f, fadeSeconds);
        _fadeElapsed = 0.0f;

    }

}
