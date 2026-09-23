using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Assets;
using System.Text.Json;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Particle Effect JSONのNative InstanceをGameObject位置とLifecycleへ接続する。
/// </summary>
[SceneComponent("ParticleEmitter")]
public sealed class ParticleEmitter : Component
{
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
    /// Playingかどうかを取得する。
    /// </summary>
    public bool IsPlaying => _nativeEffect?.IsPlaying == true;
    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _texture is null || Assets.IsTextureLoaded(_texture);

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        if (string.IsNullOrWhiteSpace(effect))
        {
            throw new InvalidDataException("ParticleEmitter.Effect must not be empty.");
        }
        if (!Assets.Exists(effect))
        {
            throw new FileNotFoundException($"Particle Effect was not found in GameAssets.pack: {effect}");
        }

        /// <summary>
        /// documentを保持する。
        /// </summary>
        using JsonDocument document = JsonDocument.Parse(Assets.ReadText(effect));
        if (document.RootElement.TryGetProperty("render", out JsonElement render) &&
            render.ValueKind == JsonValueKind.Object &&
            render.TryGetProperty("texture", out JsonElement textureElement))
        {
            /// <summary>
            /// textureを保持する。
            /// </summary>
            string? texture = textureElement.GetString();
            if (!string.IsNullOrWhiteSpace(texture))
            {
                _texture = AssetPath.Normalize(texture);
                Assets.LoadTextureAsync(_texture);
            }
        }
        _playPending = playOnStart;
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds)
    {
        if (_texture is not null)
        {
            Assets.ThrowIfTextureLoadFailed(_texture);
        }
        if (_playPending && IsReady)
        {
            StartNativeEffect();
        }
        if (!followTransform || _nativeEffect?.IsPlaying != true)
        {
            return;
        }
        /// <summary>
        /// positionを保持する。
        /// </summary>
        float[] position = GameObject.Transform.Position;
        _nativeEffect.SetPosition(position[0], position[1], position[2]);
    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void LateUpdate(float deltaSeconds)
    {
        // Particleの終了状態はCore.Updateで確定するため、
        // ReplayOnFinishはNative Simulation後のLateUpdateで判定する。
        // Stop()は_hasPlayedをfalseへ戻すため、明示停止したEffectは再生し直さない。
        if (!replayOnFinish ||
            !_hasPlayed ||
            !IsReady ||
            _playPending ||
            _nativeEffect?.IsPlaying != false)
        {
            return;
        }

        StartNativeEffect();
    }
    /// <summary>
    /// 対象を再生する。
    /// </summary>
    public void Play()
    {
        if (!IsEffectivelyActive || !IsReady)
        {
            _playPending = true;
            return;
        }
        StartNativeEffect();
    }
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    public void Stop()
    {
        _playPending = false;
        _hasPlayed = false;
        _resumeAfterEnable = false;
        _nativeEffect?.Stop();
    }
    /// <summary>
    /// Flagを設定する。
    /// </summary>
    /// <param name="name">Particle State Machineで更新するFlag名</param>
    /// <param name="value">Particle Flagへ設定するbool値</param>
    public void SetFlag(string name, bool value)
    {
        /// <summary>
        /// effectを保持する。
        /// </summary>
        NativeParticleEffect effect = _nativeEffect
            ?? throw new InvalidOperationException("ParticleEmitter is not playing.");
        effect.SetFlag(name, value);
    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy()
    {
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
    protected override void OnActiveStateChanged(bool active)
    {
        if (!active)
        {
            _resumeAfterEnable = _playPending || _hasPlayed;
            _nativeEffect?.Stop();
            _playPending = false;
            return;
        }
        if (_resumeAfterEnable)
        {
            _resumeAfterEnable = false;
            _playPending = true;
        }
    }

    /// <summary>
    /// 準備済みParticle Effectを現在のGameObject位置からNative側で再生する。
    /// </summary>
    private void StartNativeEffect()
    {
        _playPending = false;
        _hasPlayed = true;
        _nativeEffect?.Dispose();
        /// <summary>
        /// positionを保持する。
        /// </summary>
        float[] position = GameObject.Transform.Position;
        _nativeEffect = Core.PlayParticleEffect(
            effect,
            position[0],
            position[1],
            position[2]);
    }
}
