using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// TimelineのEffectイベントから、指定位置で1回だけ再生するParticle Effectを管理する。
/// Native側の同時再生数には上限があるため、同時に持つ数を制限し、終わったものから解放する。
/// </summary>
[SceneComponent("EffectSpawner")]
public sealed class EffectSpawner : Component {

    /// <summary>
    /// 事前にTextureを読み込んでおくEffect JSONのPack内Pathを保持する。
    /// </summary>
    [SerializeField]
    private string[] preload = [];
    /// <summary>
    /// 同時に再生できる最大数を保持する。
    /// </summary>
    [SerializeField]
    private int maximumActive = 4;

    /// <summary>
    /// 再生中のEffectを古い順に保持する。
    /// </summary>
    private readonly List<ActiveEffect> _active = [];
    /// <summary>
    /// Effect JSONごとに必要なTextureのPack内Pathを保持する。Textureを使わない場合はnull。
    /// </summary>
    private readonly Dictionary<string, string?> _textures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 事前読み込みするEffectのTextureを要求する。
    /// </summary>
    public override void Start() {

        if (preload is null || maximumActive <= 0) {

            throw new InvalidDataException("EffectSpawner settings are invalid.");

        }

        foreach (string effect in preload) {

            ResolveTexture(effect);

        }

    }
    /// <summary>
    /// 持ち主がいるEffectの時間倍率を、持ち主の今の時間倍率へそろえる。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        foreach (ActiveEffect active in _active) {

            if (active.Owner is null || !active.Owner.IsRuntimeReady || !active.Effect.IsPlaying) {

                continue;

            }

            float scale = active.Owner.TimeScale;
            if (scale != active.TimeScale) {

                active.Effect.SetTimeScale(scale);
                active.TimeScale = scale;

            }

        }

    }
    /// <summary>
    /// Native Simulation後に終わったEffectを解放する。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        for (int index = _active.Count - 1; index >= 0; --index) {

            if (!_active[index].Effect.IsPlaying) {

                _active[index].Effect.Dispose();
                _active.RemoveAt(index);

            }

        }

    }
    /// <summary>
    /// 再生中のEffectをすべて解放する。
    /// </summary>
    public override void OnDestroy() {

        foreach (ActiveEffect active in _active) {

            active.Effect.Dispose();

        }

        _active.Clear();

    }

    /// <summary>
    /// 空きParticle枠へ指定Effectを配置し、所有者の時間倍率と合成設定を適用する。
    /// </summary>
    /// <param name = "effect">再生するParticle AssetのPath</param>
    /// <param name = "position">World空間の発生位置</param>
    /// <param name = "scale">今回適用する速度または演出の倍率</param>
    /// <param name = "timeScale">Particleの更新時間へ掛ける倍率</param>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "rotation">発射時に固定するWorld回転</param>
    /// <returns>Spawnの処理結果</returns>
    internal NativeParticleEffect? Spawn(string effect, Vector3 position, float scale = 1.0f, float timeScale = 1.0f, Character? owner = null, Vector3 rotation = default) {

        if (!float.IsFinite(rotation.X) || !float.IsFinite(rotation.Y) || !float.IsFinite(rotation.Z)) {

            throw new ArgumentOutOfRangeException(nameof(rotation));

        }

        string? texture = ResolveTexture(effect);
        if (texture is not null && !Assets.IsTextureLoaded(texture)) {

            return null;

        }

        // 上限を超える時は一番古いEffectを止めて枠を空ける。
        if (_active.Count >= maximumActive) {

            _active[0].Effect.Stop();
            _active[0].Effect.Dispose();
            _active.RemoveAt(0);

        }

        NativeParticleEffect played = Core.PlayParticleEffect(AssetPath.Normalize(effect), new Vector3(position.X, position.Y, position.Z));
        if (scale != 1.0f) {

            played.SetScale(scale);

        }

        if (rotation != Vector3.Zero) {

            played.SetRotation(rotation);

        }

        float effectiveTimeScale = owner is { IsRuntimeReady: true } ? owner.TimeScale : timeScale;
        if (effectiveTimeScale != 1.0f) {

            played.SetTimeScale(effectiveTimeScale);

        }

        _active.Add(new ActiveEffect(played, owner, effectiveTimeScale));
        return played;

    }
    /// <summary>
    /// 所有中で再生中のEffectだけを移動する。終了・枠解放後の参照は操作しない。
    /// </summary>
    /// <param name = "effect">Spawnで得たEffect</param>
    /// <param name = "position">World位置</param>
    internal void Move(NativeParticleEffect effect, Vector3 position) {

        if (_active.Any(active => ReferenceEquals(active.Effect, effect)) && effect.IsPlaying) {

            effect.SetPosition(position.X, position.Y, position.Z);

        }

    }

    /// <summary>
    /// Effect JSONを一度だけ読み、使うTextureの読み込みを要求する。
    /// </summary>
    /// <param name = "effect">Effect JSONのPack内Path</param>
    /// <returns>TextureのPack内Path。使わない場合はnull</returns>
    private string? ResolveTexture(string effect) {

        if (_textures.TryGetValue(effect, out string? cached)) {

            return cached;

        }

        if (string.IsNullOrWhiteSpace(effect) || !Assets.Exists(effect)) {

            throw new FileNotFoundException($"Particle Effect was not found in GameAssets.pack: {effect}");

        }

        string? texture = null;
        DataNode document = DataSerializer.LoadNode(Assets, effect);
        if (document.TryGet("render", out DataNode render) && render.TryGet("texture", out DataNode textureNode) && textureNode.Kind == DataKind.String && !string.IsNullOrWhiteSpace(textureNode.AsString())) {

            texture = AssetPath.Normalize(textureNode.AsString());
            Assets.LoadTextureAsync(texture);

        }

        _textures.Add(effect, texture);
        return texture;

    }

    /// <summary>
    /// 再生中のEffectと、その持ち主・今の時間倍率。
    /// </summary>
    private sealed class ActiveEffect {

        /// <summary>
        /// 再生中のNative Effectを保持する。
        /// </summary>
        public NativeParticleEffect Effect { get; }
        /// <summary>
        /// Effectを出したCharacterを保持する。持ち主がいなければnull。
        /// </summary>
        public Character? Owner { get; }
        /// <summary>
        /// Effectへ設定済みの時間倍率を取得または設定する。
        /// </summary>
        public float TimeScale { get; set; }

        /// <summary>
        /// ActiveEffectを再生中のEffectと持ち主で初期化する。
        /// </summary>
        /// <param name = "effect">再生中のNative Effect</param>
        /// <param name = "owner">Effectを出したCharacter。いなければnull</param>
        /// <param name = "timeScale">設定済みの時間倍率</param>
        public ActiveEffect(NativeParticleEffect effect, Character? owner, float timeScale) {

            Effect = effect;
            Owner = owner;
            TimeScale = timeScale;

        }

    }

}
