using Seisei3DActionGame.Audio;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 体力に応じて心音を切り替え、音源の再生位置に合わせて画面の縁を赤くする。
/// </summary>
[SceneComponent("PlayerDangerVignette")]
public sealed class PlayerDangerVignette : Component {

    /// <summary>
    /// 縁取りの画像を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? vignette = null;
    /// <summary>
    /// 体力の境界と音源ごとの打点を定義したファイルを保持する。
    /// </summary>
    [SerializeField]
    private string settings = "Characters/Player/DangerHeartbeat.json";

    /// <summary>
    /// 体力を読むプレイヤーの表示元を保持する。
    /// </summary>
    private PlayerStatusPresenter? _player;
    /// <summary>
    /// 縁取りの描画を保持する。
    /// </summary>
    private SpriteRenderer? _sprite;
    /// <summary>
    /// 体力の境界と各心音の設定を保持する。
    /// </summary>
    private DangerHeartbeatSettings? _settings;
    /// <summary>
    /// 再生している心音の設定を保持する。
    /// </summary>
    private HeartbeatLoopSettings? _active;
    /// <summary>
    /// 前回の音源内部の再生位置を保持する。
    /// </summary>
    private float _previousSeconds;
    /// <summary>
    /// 音源が初回の再生から周回へ移ったかを保持する。
    /// </summary>
    private bool _looping;

    /// <summary>
    /// 体力の参照先と打点の設定を読み、縁取りを隠す。
    /// </summary>
    public override void Start() {

        _player = BattleHudSources.For(Scene).Player.Status;
        _sprite = vignette.RequireComponent<SpriteRenderer>("PlayerDangerVignette.vignetteにはSpriteRendererが必要です。");
        _settings = DataSerializer.Load<DangerHeartbeatSettings>(Assets, settings);
        _settings.Validate(settings);
        _sprite.Visible = false;

    }
    /// <summary>
    /// 心音の再生位置から、このフレームの縁取りの濃さを求める。
    /// </summary>
    /// <param name="deltaSeconds">このフレームの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_player is not { IsRuntimeReady: true } player || _sprite is null || _settings is not { } config ||
            Context.Sounds is not { } sounds) {

            return;

        }
        // 演出中などで縁取りが画面に出ない間は、心音も鳴らさない。縁取りと音は必ず同時に出す。
        if (vignette is not { ActiveInHierarchy: true }) {

            StopHeartbeat();
            return;

        }

        PlayerStatusSnapshot status = player.Snapshot;
        float ratio = status.HealthMaximum > 0.0f ? Math.Clamp(status.HealthCurrent / status.HealthMaximum, 0.0f, 1.0f) : 1.0f;
        if (ratio <= 0.0f || ratio > config.WarningRatio) {

            StopHeartbeat();
            return;

        }

        bool critical = ratio <= config.CriticalRatio;
        HeartbeatLoopSettings loop = critical ? config.Critical : config.Warning;
        if (!ReferenceEquals(_active, loop)) {

            StopHeartbeat();
            sounds.SetLoop(loop.Cue, this, true);
            _active = loop;

        }
        float position = sounds.PlaybackSeconds(loop.Cue, this) ?? 0.0f;
        _looping |= position < _previousSeconds;
        float pulse = loop.Sample(position, _previousSeconds, _looping);
        _previousSeconds = position;
        float opacity = critical ? config.MaximumOpacity * (1.0f - ratio / config.CriticalOpacityReferenceRatio) : config.WarningOpacity;
        _sprite.Visible = pulse > 0.0f;
        _sprite.Color = _sprite.Color with { W = float.Lerp(0.0f, opacity, pulse) };

    }
    /// <summary>
    /// 表示を無効にしたら、再生中の心音を止める。
    /// </summary>
    /// <param name="active">部品が有効になったか</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _active is not null) {

            StopHeartbeat();

        }

    }
    /// <summary>
    /// 戦闘HUDを破棄する時に心音も解放する。
    /// </summary>
    public override void OnDestroy() => StopHeartbeat();

    /// <summary>
    /// 現在の心音と縁取りを消し、次の音を先頭から再生できる状態へ戻す。
    /// </summary>
    private void StopHeartbeat() {

        if (_active is { } active) {

            Context.Sounds?.SetLoop(active.Cue, this, false);
            _active = null;

        }
        if (_sprite is not null) {

            _sprite.Visible = false;

        }
        _previousSeconds = 0.0f;
        _looping = false;

    }

}
