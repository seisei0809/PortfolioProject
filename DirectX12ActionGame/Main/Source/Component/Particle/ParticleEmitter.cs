using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Particle Effect JSONのNative InstanceをGameObject位置とLifecycleへ接続する。
/// </summary>
[SceneComponent("ParticleEmitter")]
public sealed class ParticleEmitter : Component {

    /// <summary>
    /// Particle Effect Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string effect = string.Empty;
    /// <summary>
    /// Start時に再生するかを保持する。
    /// </summary>
    [SerializeField]
    private bool playOnStart = true;
    /// <summary>
    /// GameObject Transformへ追従するかを保持する。
    /// </summary>
    [SerializeField]
    private bool followTransform = true;
    /// <summary>
    /// 再生完了後に再度再生するかを保持する。
    /// </summary>
    [SerializeField]
    private bool replayOnFinish = false;

    /// <summary>
    /// Native Effectを保持する。
    /// </summary>
    private NativeParticleEffect? _nativeEffect;
    /// <summary>
    /// Startを終えたかを保持する。Start前のSetEffectはPathの差し替えだけにする。
    /// </summary>
    private bool _started;
    /// <summary>
    /// Textureを保持する。
    /// </summary>
    private string? _texture;
    /// <summary>
    /// Play Pendingを保持する。
    /// </summary>
    private bool _playPending;
    /// <summary>
    /// Has Playedを保持する。
    /// </summary>
    private bool _hasPlayed;
    /// <summary>
    /// Active/Enabledによる一時停止後に再生を復帰する必要がある場合はtrue。
    /// </summary>
    private bool _resumeAfterEnable;
    /// <summary>
    /// 広がりと粒の大きさへ掛ける倍率を保持する。再生し直しても引き継ぐ。
    /// </summary>
    private float _scale = 1.0f;
    /// <summary>
    /// Instance単位の時間倍率を保持する。再生し直しても引き継ぐ。
    /// </summary>
    private float _timeScale = 1.0f;
    /// <summary>
    /// 本体とTrailへ掛けるEuler角を保持する。再生し直しても引き継ぐ。
    /// </summary>
    private Vector3 _rotation;

    /// <summary>
    /// Playingかどうかを取得する。
    /// </summary>
    public bool IsPlaying => _nativeEffect?.IsPlaying == true;

    /// <summary>
    /// 再生中のネイティブ側の粒子を取得する。未再生なら例外にする。
    /// </summary>
    /// <returns>ネイティブ側の粒子</returns>
    private NativeParticleEffect RequireNativeEffect() => _nativeEffect ?? throw new InvalidOperationException("ParticleEmitterは再生されていません。");
    /// <summary>
    /// 現在のEffect Asset Pathを取得する。
    /// </summary>
    public string EffectPath => effect;

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _texture is null || Assets.IsTextureLoaded(_texture);

    /// <summary>
    /// 所有者が作る表示の初期定義と自動再生を開始前に指定する。
    /// </summary>
    /// <param name="path">Particle定義のPath</param>
    /// <param name="autoPlay">開始時に再生するか</param>
    internal void Configure(string path, bool autoPlay) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("ParticleEmitterの設定はStartより前に行ってください。");

        }
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        effect = path;
        playOnStart = autoPlay;

    }

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        ResolveEffect(effect);
        _playPending = playOnStart;
        _started = true;

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeEffect is null && _texture is not null) {

            Assets.ThrowIfTextureLoadFailed(_texture);

        }

        if (_playPending && IsReady) {

            StartNativeEffect();

        }

        if (!followTransform || _nativeEffect?.IsPlaying != true) {

            return;

        }

        float[] position = GameObject.Transform.Position;
        _nativeEffect.SetPosition(position[0], position[1], position[2]);

    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        // Particleの終了状態はCore.Updateで確定するため、
        // ReplayOnFinishはNative Simulation後のLateUpdateで判定する。
        // Stop()は_hasPlayedをfalseへ戻すため、明示停止したEffectは再生し直さない。
        if (!replayOnFinish || !_hasPlayed || !IsReady || _playPending || _nativeEffect?.IsPlaying != false) {

            return;

        }

        StartNativeEffect();

    }
    /// <summary>
    /// 対象を再生する。
    /// </summary>
    public void Play() {

        if (!IsEffectivelyActive || !IsReady) {

            _playPending = true;
            return;

        }

        StartNativeEffect();

    }
    /// <summary>
    /// 描画同期後に動いたTransformを同じFrameのEmitterへ反映する。
    /// </summary>
    public void SynchronizePosition() {

        if (followTransform && _nativeEffect?.IsPlaying == true) {

            float[] position = GameObject.Transform.Position;
            _nativeEffect.SetPosition(position[0], position[1], position[2]);

        }

    }
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    public void Stop() {

        _playPending = false;
        _hasPlayed = false;
        _resumeAfterEnable = false;
        _nativeEffect?.Stop();

    }
    /// <summary>
    /// 再生するEffectを差し替える。再生中または再生待ちだった場合は、新しいEffectで再生し直す。
    /// </summary>
    /// <param name = "effectPath">Effect JSONのPack内Path</param>
    public void SetEffect(string effectPath) {

        if (string.Equals(effect, effectPath, StringComparison.OrdinalIgnoreCase)) {

            return;

        }

        if (!_started) {

            effect = effectPath;
            return;

        }

        ResolveEffect(effectPath);
        effect = effectPath;
        bool replay = _playPending || _hasPlayed;
        _nativeEffect?.Dispose();
        _nativeEffect = null;
        _playPending = replay;

    }
    /// <summary>
    /// Flagを設定する。
    /// </summary>
    /// <param name = "name">Particle State Machineで更新するFlag名</param>
    /// <param name = "value">Particle Flagへ設定するbool値</param>
    public void SetFlag(string name, bool value) {

        NativeParticleEffect effect = RequireNativeEffect();
        effect.SetFlag(name, value);

    }
    /// <summary>
    /// GameObject位置を中心に、広がりと粒の大きさへ掛ける倍率を設定する。
    /// </summary>
    /// <param name = "scale">倍率（0より大きい値）</param>
    public void SetScale(float scale) {

        if (!(scale > 0.0f) || !float.IsFinite(scale)) {

            throw new ArgumentOutOfRangeException(nameof(scale), "指定された値が許容範囲外です。");

        }

        _scale = scale;
        _nativeEffect?.SetScale(scale);

    }
    /// <summary>
    /// 本体とTrailをInstance位置の周りで回転する。再生し直した場合も引き継ぐ。
    /// </summary>
    /// <param name = "rotation">X・Y・ZのEuler角、度。全成分に有限値が必要</param>
    public void SetRotation(Vector3 rotation) {

        if (!float.IsFinite(rotation.X) || !float.IsFinite(rotation.Y) || !float.IsFinite(rotation.Z)) {

            throw new ArgumentOutOfRangeException(nameof(rotation), "指定された値が許容範囲外です。");

        }

        _rotation = rotation;
        _nativeEffect?.SetRotation(rotation);

    }
    /// <summary>
    /// このEmitterだけの時間倍率を設定する。再生し直した場合も引き継ぐ。
    /// </summary>
    /// <param name = "timeScale">時間倍率（0で停止、1で通常速度）</param>
    public void SetTimeScale(float timeScale) {

        if (!(timeScale >= 0.0f) || !float.IsFinite(timeScale)) {

            throw new ArgumentOutOfRangeException(nameof(timeScale), "指定された値が許容範囲外です。");

        }

        _timeScale = timeScale;
        _nativeEffect?.SetTimeScale(timeScale);

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeEffect?.Dispose();
        _nativeEffect = null;
        _texture = null;
        _playPending = false;
        _hasPlayed = false;
        _resumeAfterEnable = false;

    }

    /// <summary>
    /// Active/Enabled=falseでEffectを停止し、明示Stopされていない再生中Effectだけ再有効化時に再開する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            _resumeAfterEnable = _playPending || _hasPlayed;
            _nativeEffect?.Stop();
            _playPending = false;
            return;

        }

        if (_resumeAfterEnable) {

            _resumeAfterEnable = false;
            _playPending = true;

        }

    }

    /// <summary>
    /// Effect JSONの存在を確認し、使うTextureの読み込みを要求する。
    /// </summary>
    /// <param name = "effectPath">Effect JSONのPack内Path</param>
    private void ResolveEffect(string effectPath) {

        if (string.IsNullOrWhiteSpace(effectPath)) {

            throw new InvalidDataException("ParticleEmitter.Effectは空にできません。");

        }

        if (!Assets.Exists(effectPath)) {

            throw new FileNotFoundException($"GameAssets.packにパーティクルエフェクトが見つかりません: {effectPath}");

        }

        // Effectが使うTextureの読み込みを先に要求し、読み込み終わるまで再生を待つ。
        _texture = null;
        DataNode document = DataSerializer.LoadNode(Assets, effectPath);
        if (document.TryGet("render", out DataNode render) && render.Kind == DataKind.Object && render.TryGet("texture",
            out DataNode textureNode) && textureNode.Kind == DataKind.String) {

            string texture = textureNode.AsString();
            if (!string.IsNullOrWhiteSpace(texture)) {

                _texture = AssetPath.Normalize(texture);
                Assets.LoadTextureAsync(_texture);

            }

        }

    }
    /// <summary>
    /// 準備済みParticle Effectを現在のGameObject位置からNative側で再生する。
    /// </summary>
    private void StartNativeEffect() {

        _playPending = false;
        _hasPlayed = true;
        _nativeEffect?.Dispose();
        float[] position = GameObject.Transform.Position;
        _nativeEffect = Core.PlayParticleEffect(effect, new Vector3(position[0], position[1], position[2]));
        if (_scale != 1.0f) {

            _nativeEffect.SetScale(_scale);

        }

        if (_rotation != Vector3.Zero) {

            _nativeEffect.SetRotation(_rotation);

        }

        if (_timeScale != 1.0f) {

            _nativeEffect.SetTimeScale(_timeScale);

        }

    }

}
