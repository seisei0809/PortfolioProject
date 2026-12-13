using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 画面効果をPathごとに所有する窓口。Playは先頭へ戻し、SetProgressは指定した進捗を保持する。
/// </summary>
[SceneComponent("ScreenEffectController")]
public sealed class ScreenEffectController : Component {

    /// <summary>
    /// 起動時に検証するPathを保持する。
    /// </summary>
    [SerializeField]
    private string[] preload = [];

    /// <summary>
    /// 検証済み画面効果の定義を保持する。
    /// </summary>
    private readonly Dictionary<string, ScreenEffectDefinition> _definitions = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 再生前に用意して再利用する表示資源を保持する。
    /// </summary>
    private readonly Dictionary<string, ScreenEffectPlayback> _prepared = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Pathごとの独立した再生を保持する。
    /// </summary>
    private readonly Dictionary<string, ScreenEffectPlayback> _playing = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 最後に再生したPathを取得する。
    /// </summary>
    public string CurrentPath => _playing.Keys.LastOrDefault() ?? string.Empty;
    /// <summary>
    /// 1つ以上再生中かを取得する。
    /// </summary>
    public bool IsPlaying => _playing.Count > 0;
    /// <summary>
    /// 事前指定の定義を検証する。
    /// </summary>
    public override void Start() {

        if (preload is null) {

            throw new InvalidDataException("ScreenEffectController.preloadにはnullを指定できません。");

        }

        if (Context.ScreenEffects is not null && Context.ScreenEffects != this) {

            throw new InvalidOperationException("共通のScreenEffectControllerは一つだけ配置してください。");

        }
        Context.ScreenEffects = this;
        foreach (string path in preload) {

            Prepare(path);

        }

    }
    /// <summary>
    /// 定義・Material・Fullscreen PSOと再生部品を初回再生前に用意する。
    /// </summary>
    /// <param name="path">Pack内の演出Path</param>
    public void Prepare(string path) {

        ScreenEffectDefinition definition = Resolve(path);
        if (_prepared.ContainsKey(path)) {

            return;

        }

        Material material = Assets.LoadMaterial(definition.Material);
        material.PrepareForFullscreen(Core);
        _prepared.Add(path, new ScreenEffectPlayback(Assets, Core, Scene, Context.ScreenEffectStack));

    }
    /// <summary>
    /// 各効果を実時間で更新し、終了した再生を除く。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        foreach (ScreenEffectPlayback playback in _playing.Values) {

            playback.Update(Context.SimulationPaused ? 0.0f : deltaSeconds);

        }

        foreach (string path in _playing.Where(p => !p.Value.IsPlaying).Select(p => p.Key).ToArray()) {

            _playing.Remove(path);

        }

    }
    /// <summary>
    /// 全再生へ対象の最終位置を反映する。
    /// </summary>
    public override void Render() {

        foreach (ScreenEffectPlayback playback in _playing.Values) {

            playback.Render();

        }

    }
    /// <summary>
    /// 破棄時に全再生を解除する。
    /// </summary>
    public override void OnDestroy() {

        Stop();
        if (Context.ScreenEffects == this) {

            Context.ScreenEffects = null;

        }

    }
    /// <summary>
    /// 画面効果を読み込み、所有者と指定期間で再生する。
    /// </summary>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    /// <param name="subject">画面効果の中心を投影する対象Object</param>
    /// <param name="durationSeconds">Profileから渡す画面効果の実時間の尺</param>
    public void Play(string path, GameObject? subject = null, float? durationSeconds = null) {

        ScreenEffectDefinition definition = Resolve(path);
        if (durationSeconds.HasValue && (!float.IsFinite(durationSeconds.Value) || durationSeconds.Value <= 0)) {

            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "指定された値が許容範囲外です。");

        }

        foreach (string existing in _playing.Keys.Where(p => string.Equals(_definitions[p].Material,
            definition.Material, StringComparison.OrdinalIgnoreCase)).ToArray()) {

            Stop(existing);

        }

        Prepare(path);
        ScreenEffectPlayback playback = _prepared[path];
        playback.Play(path: path, definition: definition, subject: subject, durationSeconds: durationSeconds);
        _playing[path] = playback;

    }
    /// <summary>
    /// 画面効果の進捗をゲーム側から指定する。初回だけ開始し、更新や終端で自動停止しない。
    /// </summary>
    /// <param name="path">Pack内の演出Path</param>
    /// <param name="progress">0から1の有限な進捗</param>
    /// <param name="subject">画面効果の中心を投影する対象Object</param>
    public void SetProgress(string path, float progress, GameObject? subject = null) {

        if (!float.IsFinite(progress) || progress < 0.0f || progress > 1.0f) {

            throw new ArgumentOutOfRangeException(nameof(progress), "画面効果の進捗には0から1の有限値を指定してください。");

        }
        if (!IsPlayingPath(path)) {

            Play(path, subject);

        }
        _playing[path].SetProgress(progress);

    }
    /// <summary>
    /// 指定Pathが再生中かを取得する。
    /// </summary>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    /// <returns>再生中か</returns>
    public bool IsPlayingPath(string path) => _playing.TryGetValue(path, out ScreenEffectPlayback? playback) && playback.IsPlaying;
    /// <summary>
    /// 指定した画面効果だけを解除する。
    /// </summary>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    public void Stop(string path) {

        if (_playing.Remove(path, out ScreenEffectPlayback? playback)) {

            playback.Stop();

        }

    }
    /// <summary>
    /// 全画面効果を解除する。
    /// </summary>
    public void Stop() {

        foreach (ScreenEffectPlayback playback in _playing.Values) {

            playback.Stop();

        }

        _playing.Clear();

    }

    /// <summary>
    /// 無効化時に全再生を解除する。
    /// </summary>
    /// <param name="active">部品を有効にするか</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            Stop();

        }

    }

    /// <summary>
    /// 演出DataをPack内Pathから読み込み、検証してCacheする。
    /// </summary>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    /// <returns>検証済みの演出Data</returns>
    private ScreenEffectDefinition Resolve(string path) {

        if (string.IsNullOrWhiteSpace(path)) {

            throw new InvalidDataException("画面効果のパスは空にできません。");

        }

        if (_definitions.TryGetValue(path, out ScreenEffectDefinition? cached)) {

            return cached;

        }

        ScreenEffectDefinition definition = DataSerializer.Load<ScreenEffectDefinition>(Assets, path);
        definition.Validate(path);
        _definitions.Add(path, definition);
        return definition;

    }

}
