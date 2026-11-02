using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Materialと進捗を保持し、画面演出1つのTrackを時計またはゲーム側の指定で更新する。
/// </summary>
internal sealed class ScreenEffectPlayback {

    /// <summary>
    /// Assetの読込元を保持する。
    /// </summary>
    private readonly AssetManager _assets;
    /// <summary>
    /// Native描画の窓口を保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// PostProcessの所属Sceneを保持する。
    /// </summary>
    private readonly Scene _scene;
    /// <summary>
    /// 再生中の画面演出の定義とMaterialを保持する。
    /// </summary>
    private PlaybackBound? _bound;
    /// <summary>
    /// 再生中の状態を取得する。停止中に呼ばれたら例外にする。
    /// </summary>
    private PlaybackBound Bound => _bound ?? throw new InvalidOperationException("画面演出の再生状態が無い。");
    /// <summary>
    /// 再生中の画面演出の定義とMaterialの組。
    /// </summary>
    private sealed record PlaybackBound(ScreenEffectDefinition Definition, Material Material);
    /// <summary>
    /// Scene PostProcessへ追加した項目を保持する。取り除く時に使う。
    /// </summary>
    private PostProcessEffect? _entry;
    /// <summary>
    /// 再生中の演出の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 呼び出し元が指定した実再生秒数を保持する。未指定時は演出Dataの基準尺。
    /// </summary>
    private float _duration;
    /// <summary>
    /// 時計を自動で進めず、呼出側の進捗を保持するかを保持する。
    /// </summary>
    private bool _manualProgress;
    /// <summary>
    /// 演出の中心にする対象Objectを保持する。
    /// </summary>
    private GameObject? _subject;
    /// <summary>
    /// 対象の画面UVを計算する描画Cameraを保持する。
    /// </summary>
    private Camera? _camera;

    /// <summary>
    /// 再生中の演出のPack内Pathを取得する。再生中でなければ空文字。
    /// </summary>
    public string CurrentPath { get; private set; } = string.Empty;
    /// <summary>
    /// 画面演出を再生中かを取得する。
    /// </summary>
    public bool IsPlaying => _bound is not null;

    /// <summary>
    /// 実経過秒をTrackとShaderで共用する基準尺の経過秒へ変換する。
    /// </summary>
    private float DefinitionTime => _bound is null ? 0.0f : (_elapsed / _duration) * _bound.Definition.Duration;

    /// <summary>
    /// 演出1つをSceneとCoreへ接続する。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "core">Native機能の呼び出しを管理するCoreRuntime</param>
    /// <param name = "scene">部品を検索または登録するScene</param>
    internal ScreenEffectPlayback(AssetManager assets, CoreRuntime core, Scene scene) {

        _assets = assets;
        _core = core;
        _scene = scene;

    }

    /// <summary>
    /// 再生中の演出を取り消し、Post Processから取り除く。
    /// </summary>
    public void Stop() {

        if (_entry is not null && IsEffectivelyAttached()) {

            _scene.PostProcess.Remove(_entry);

        }

        _entry = null;
        _bound = null;
        CurrentPath = string.Empty;
        _elapsed = 0.0f;
        _duration = 0.0f;
        _manualProgress = false;
        _subject = null;
        _camera = null;

    }

    /// <summary>
    /// 再生中の演出を実時間で進め、Parameterを更新する。終わったらPost Processから取り除く。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Update(float deltaSeconds) {

        if (_bound is null || _manualProgress) {

            return;

        }

        _elapsed += deltaSeconds;
        if (_elapsed >= _duration) {

            Stop();
            return;

        }

        // 実時間の進みを基準尺へ変換し、Cache内のKeyframe自体は変更しない。
        ApplyTracks(DefinitionTime);

    }
    /// <summary>
    /// Camera・対象Objectの最終位置から画面UVと実経過秒をShaderへ渡す。
    /// </summary>
    internal void Render() {

        ApplyFrameParameter();

    }
    /// <summary>
    /// 破棄時に再生中の演出を取り除く。
    /// </summary>
    internal void OnDestroy() {

        Stop();

    }
    /// <summary>
    /// 画面効果を読み込み、所有者と指定期間で再生する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "definition">Definition</param>
    /// <param name = "subject">画面効果の中心を投影する対象Object</param>
    /// <param name = "durationSeconds">Profileから渡す画面効果の実時間の尺</param>
    internal void Play(string path, ScreenEffectDefinition definition, GameObject? subject = null, float? durationSeconds = null) {

        if (durationSeconds.HasValue && (!float.IsFinite(durationSeconds.Value) || durationSeconds.Value <= 0.0f)) {

            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "画面効果の継続時間には正の有限値を指定してください。");

        }

        Stop();
        // MaterialをPost Processの末尾へ加え、最初のFrameから0秒の値で描く。
        Material material = _assets.LoadMaterial(definition.Material);
        _entry = new PostProcessEffect {

            Material = definition.Material,
            Enabled = true

        };
        _scene.PostProcess.Add(_entry);
        _bound = new PlaybackBound(definition, material);
        CurrentPath = path;
        _elapsed = 0.0f;
        _duration = durationSeconds ?? definition.Duration;
        _subject = subject;
        // 再生部品は共通Sceneが所有し、投影には効果の対象がいるSceneのカメラを使う。
        Scene cameraScene = subject?.Scene ?? _scene;
        _camera = cameraScene.GetComponents<Camera>().FirstOrDefault(camera => camera.Enabled && camera.GameObject.ActiveInHierarchy);
        ApplyTracks(0.0f);
        ApplyFrameParameter();

    }
    /// <summary>
    /// 自動時計を止め、呼出側が指定した進捗のTrackを適用する。終端も停止まで保持する。
    /// </summary>
    /// <param name="progress">0から1の検証済み進捗</param>
    internal void SetProgress(float progress) {

        _manualProgress = true;
        _elapsed = progress * _duration;
        ApplyTracks(DefinitionTime);
        ApplyFrameParameter();

    }
    /// <summary>
    /// 指定Pathの効果を再生中か取得する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <returns>再生中か</returns>
    internal bool IsPlayingPath(string path) => IsPlaying && string.Equals(CurrentPath, path, StringComparison.OrdinalIgnoreCase);
    /// <summary>
    /// 指定したPathの再生だけを停止する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    internal void Stop(string path) {

        if (IsPlayingPath(path)) {

            Stop();

        }

    }

    /// <summary>
    /// 定義されたfloat4へ対象の画面UV・基準尺の経過秒・1を設定する。
    /// </summary>
    private void ApplyFrameParameter() {

        if (_bound is not { } playback || playback.Definition.FrameParameter.Length == 0) {

            return;

        }

        Vector2 uv = new(0.5f);
        if (_subject is not null && _camera is not null && _camera.TryWorldToScreen(new Vector3(_subject.Transform.Position[0] + playback.Definition.FrameWorldOffset[0],
            _subject.Transform.Position[1] + playback.Definition.FrameWorldOffset[1],
            _subject.Transform.Position[2] + playback.Definition.FrameWorldOffset[2]), out Vector2 screen)) {

            (uint width, uint height) = _core.GetClientSize();
            if (width > 0 && height > 0) {

                uv = new Vector2(screen.X / width, screen.Y / height);

            }

        }

        playback.Material.SetVector4(playback.Definition.FrameParameter, new Vector4(uv.X, uv.Y, DefinitionTime, 1.0f));

    }
    /// <summary>
    /// 指定秒の各TrackのParameter値をMaterialへ書く。
    /// </summary>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    private void ApplyTracks(float time) {

        PlaybackBound playback = Bound;
        foreach ((string name, List<float[]> keys) in playback.Definition.Tracks) {

            float[] value = ScreenEffectDefinition.Evaluate(keys, time);
            if (value.Length == 1) {

                playback.Material.SetFloat(name, value[0]);

            }
            else {

                playback.Material.SetVector4(name, new Vector4(value[0], value[1], value[2], value.Length == 4 ? value[3] : 1.0f));

            }

        }

    }
    /// <summary>
    /// このComponentが_sceneへ所属したままかを調べる。破棄後に_sceneへ触れないために使う。
    /// </summary>
    /// <returns>所属していればtrue</returns>
    private bool IsEffectivelyAttached() {

        try {

            return _scene.IsStarted;

        }
        catch (InvalidOperationException) {

            return false;

        }

    }

}
