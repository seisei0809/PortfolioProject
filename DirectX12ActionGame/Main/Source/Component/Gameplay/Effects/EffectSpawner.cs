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
    /// 再生中のEffectを古い順に保持する。上限・追い出し・解放の共通処理を使う。
    /// </summary>
    private readonly ActiveEffectBook<ActiveParticleEffect> _active = new();
    /// <summary>
    /// Effect JSONごとに必要なTextureのPack内Pathを保持する。Textureを使わない場合はnull。
    /// </summary>
    private readonly Dictionary<string, string?> _textures = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 所有者のない粒子に既定の時間グループを適用する。
    /// </summary>
    private WorldTime? _worldTime;

    /// <summary>
    /// 所有者が必要とする先読みと再生数を開始前に指定する。
    /// </summary>
    /// <param name="paths">先読みするParticle定義</param>
    /// <param name="capacity">同時再生上限</param>
    internal void Configure(string[] paths, int capacity) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("EffectSpawnerの設定はStartより前に行ってください。");

        }
        preload = (string[])paths.Clone();
        maximumActive = capacity;

    }

    /// <summary>
    /// 事前読み込みするEffectのTextureを要求する。
    /// </summary>
    public override void Start() {

        _worldTime = Scene.GetComponents<WorldTime>().FirstOrDefault();
        SettingsValidation.NotNull(preload, "effectSpawner.preload", "先読みの設定を指定してください。");
        SettingsValidation.Require(maximumActive > 0, "effectSpawner.maximumActive", "maximumActiveには正の値を指定してください。");

        foreach (string effect in preload) {

            ResolveTexture(effect);

        }

    }
    /// <summary>
    /// 再生中の粒子を、その時間グループの倍率にそろえる。
    /// </summary>
    public override void PrePhysicsUpdate() {

        foreach (ActiveParticleEffect active in _active.Entries) {

            if (!active.Effect.IsPlaying) {

                continue;

            }

            float scale = active.Owner is { IsRuntimeReady: true } owner
                ? owner.TimeScale : active.BaseTimeScale * (_worldTime?.GetScale(TimeGroups.Default) ?? 1.0f);
            if (scale != active.TimeScale) {

                active.Effect.SetTimeScale(scale);
                active.TimeScale = scale;

            }

        }

    }
    /// <summary>
    /// Native Simulation後に終わったEffectを解放する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        _active.RemoveFinished(active => active.Effect.IsPlaying, active => active.Effect.Dispose());

    }
    /// <summary>
    /// 再生中のEffectをすべて解放する。
    /// </summary>
    public override void OnDestroy() {

        _active.Clear(active => active.Effect.Dispose());

    }
    /// <summary>
    /// 所有元の無効化で単発Particleが取り残されないようにする。
    /// </summary>
    /// <param name="active">生成先が実効有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            _active.Clear(item => item.Effect.Dispose());

        }

    }

    /// <summary>
    /// 空きParticle枠へ指定Effectを配置し、所有者の時間倍率と合成設定を適用する。
    /// </summary>
    /// <param name="effect">再生するParticle AssetのPath</param>
    /// <param name="position">World空間の発生位置</param>
    /// <param name="scale">今回適用する速度または演出の倍率</param>
    /// <param name="timeScale">Particleの更新時間へ掛ける倍率</param>
    /// <param name="owner">効果を出す所有者のCharacter</param>
    /// <param name="rotation">発射時に固定するWorld回転</param>
    /// <returns>Spawnの処理結果</returns>
    internal NativeParticleEffect? Spawn(string effect, Vector3 position, float scale = 1.0f, float timeScale = 1.0f,
        Character? owner = null, Vector3 rotation = default) {

        if (!float.IsFinite(rotation.X) || !float.IsFinite(rotation.Y) || !float.IsFinite(rotation.Z)) {

            throw new ArgumentOutOfRangeException(nameof(rotation), "指定された値が許容範囲外です。");

        }

        string? texture = ResolveTexture(effect);
        if (texture is not null && !Assets.IsTextureLoaded(texture)) {

            return null;

        }

        // 上限を超える時は一番古いEffectを止めて枠を空ける。
        _active.EvictOldestIfFull(maximumActive, active => {

            active.Effect.Stop();
            active.Effect.Dispose();

        });

        NativeParticleEffect played = Core.PlayParticleEffect(AssetPath.Normalize(effect), new Vector3(position.X, position.Y, position.Z));
        if (scale != 1.0f) {

            played.SetScale(scale);

        }

        if (rotation != Vector3.Zero) {

            played.SetRotation(rotation);

        }

        float effectiveTimeScale = owner is { IsRuntimeReady: true }
            ? owner.TimeScale : timeScale * (_worldTime?.GetScale(TimeGroups.Default) ?? 1.0f);
        if (effectiveTimeScale != 1.0f) {

            played.SetTimeScale(effectiveTimeScale);

        }

        _active.Add(new ActiveParticleEffect { Effect = played, Owner = owner, BaseTimeScale = timeScale, TimeScale = effectiveTimeScale });
        return played;

    }
    /// <summary>
    /// 所有中で再生中のEffectだけを移動する。終了・枠解放後の参照は操作しない。
    /// </summary>
    /// <param name="effect">Spawnで得たEffect</param>
    /// <param name="position">World位置</param>
    internal void Move(NativeParticleEffect effect, Vector3 position) {

        if (_active.Entries.Any(active => ReferenceEquals(active.Effect, effect)) && effect.IsPlaying) {

            effect.SetPosition(position.X, position.Y, position.Z);

        }

    }

    /// <summary>
    /// Effect JSONを一度だけ読み、使うTextureの読み込みを要求する。
    /// </summary>
    /// <param name="effect">Effect JSONのPack内Path</param>
    /// <returns>TextureのPack内Path。使わない場合はnull</returns>
    private string? ResolveTexture(string effect) {

        if (_textures.TryGetValue(effect, out string? cached)) {

            return cached;

        }

        if (string.IsNullOrWhiteSpace(effect) || !Assets.Exists(effect)) {

            throw new FileNotFoundException($"GameAssets.packにパーティクルエフェクトが見つかりません: {effect}");

        }

        string? texture = null;
        DataNode document = DataSerializer.LoadNode(Assets, effect);
        if (document.TryGet("render", out DataNode render) && render.TryGet("texture",
            out DataNode textureNode) && textureNode.Kind == DataKind.String && !string.IsNullOrWhiteSpace(textureNode.AsString())) {

            texture = AssetPath.Normalize(textureNode.AsString());
            Assets.LoadTextureAsync(texture);

        }

        _textures.Add(effect, texture);
        return texture;

    }

}
