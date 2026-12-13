using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Audio;

/// <summary>
/// Audio AssetとNative Source Handleを所有し、2D/3D再生状態をGameObjectへ接続する。
/// </summary>
[SceneComponent("AudioSource")]
public sealed class AudioSource : Component {

    /// <summary>
    /// Clip Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string clip = string.Empty;
    /// <summary>
    /// Loop再生するかを保持する。
    /// </summary>
    [SerializeField]
    private bool loop = false;
    /// <summary>
    /// Start時に再生するかを保持する。
    /// </summary>
    [SerializeField]
    private bool playOnStart = false;
    /// <summary>
    /// 3D Spatial Audioとして再生するかを保持する。
    /// </summary>
    [SerializeField]
    private bool spatial = false;
    /// <summary>
    /// 音量の倍率を保持する。
    /// </summary>
    [SerializeField]
    private float gain = 1.0f;
    /// <summary>
    /// 音量を合成する再生グループを保持する。
    /// </summary>
    [SerializeField]
    private AudioBus bus = AudioBus.Effects;
    /// <summary>
    /// 再生の速さと音の高さの倍率を保持する。
    /// </summary>
    [SerializeField]
    private float pitch = 1.0f;
    /// <summary>
    /// Reference Distanceを保持する。
    /// </summary>
    [SerializeField]
    private float referenceDistance = 1.0f;
    /// <summary>
    /// Maximum Distanceを保持する。
    /// </summary>
    [SerializeField]
    private float maximumDistance = 100.0f;
    /// <summary>
    /// Rolloff Factorを保持する。
    /// </summary>
    [SerializeField]
    private float rolloffFactor = 1.0f;

    /// <summary>
    /// native Sourceを保持する。
    /// </summary>
    private NativeAudioSource? _nativeSource;
    /// <summary>
    /// play Requestedを保持する。
    /// </summary>
    private bool _playRequested;

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeSource is not null;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        Context.Audio.Changed += RefreshGain;
        if (string.IsNullOrWhiteSpace(clip)) {

            throw new InvalidDataException("AudioSourceには音声アセットのパスが必要です。");

        }

        _playRequested = playOnStart;
        Assets.LoadAudioAsync(logicalPath: clip, spatial: spatial);

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeSource is null) {

            Assets.ThrowIfAudioLoadFailed(logicalPath: clip, spatial: spatial);
            if (!Assets.IsAudioLoaded(logicalPath: clip, spatial: spatial)) {

                return;

            }

            // PCM Decode完了後にOpenAL Buffer/SourceだけをMain Threadで作る。
            // Native側のplayOnStartは使わず、初回FrameのPresent後に明示的にPlayする。
            _nativeSource = Core.CreateAudioSource(clip, CreateNativeData(playOnStart: false));
            if (_playRequested && IsEffectivelyActive) {

                _nativeSource.Play();

            }

            return;

        }

        _nativeSource?.SetData(CreateNativeData());

    }
    /// <summary>
    /// 対象を再生する。
    /// </summary>
    public void Play() {

        _playRequested = true;
        if (IsEffectivelyActive) {

            _nativeSource?.Play();

        }

    }
    /// <summary>
    /// AudioSourceの進行状態を保持したまま一時停止する。
    /// </summary>
    public void Pause() {

        _playRequested = false;
        _nativeSource?.Pause();

    }
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    public void Stop() {

        _playRequested = false;
        _nativeSource?.Stop();

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        Context.Audio.Changed -= RefreshGain;
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeSource?.Dispose();
        _nativeSource = null;

    }

    /// <summary>
    /// Active/Enabled=falseでは再生意図を保持したままPauseし、再有効化時に再開する。
    /// Stop()は再生意図自体を消すため、この一時停止とは別契約。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        if (_nativeSource is null) {

            return;

        }

        if (active) {

            if (_playRequested) {

                _nativeSource.Play();

            }

            return;

        }

        _nativeSource.Pause();

    }

    /// <summary>
    /// 共通音量の変更を再生中のSourceへ即時反映する。
    /// </summary>
    private void RefreshGain() {

        _nativeSource?.SetData(CreateNativeData());

    }
    /// <summary>
    /// Sourceの再生設定へ共通音量を合成してNativeへ渡す。
    /// </summary>
    /// <param name="playOnStart">生成直後に再生するか</param>
    /// <returns>NativeのSource設定</returns>
    private CoreAudioSourceData CreateNativeData(bool playOnStart = false) {

        CoreAudioSourceData data = new() {

            gain = Context.Audio.ResolveGain(bus, gain),
            pitch = pitch,
            referenceDistance = referenceDistance,
            maximumDistance = maximumDistance,
            rolloffFactor = rolloffFactor,
            spatial = spatial ? 1 : 0,
            loop = loop ? 1 : 0,
            playOnStart = playOnStart ? 1 : 0

        };
        data.position[0] = GameObject.Transform.Position[0];
        data.position[1] = GameObject.Transform.Position[1];
        data.position[2] = GameObject.Transform.Position[2];
        return data;

    }

}
