using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 衝撃の発生を受け、実際に命中した床の子へ投影する跡を生成する。
/// </summary>
[SceneComponent("SurfaceDecalSpawner")]
public sealed class SurfaceDecalSpawner : Component {

    /// <summary>
    /// 衝撃と床の跡の対応表を保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ対応表を保持する。
    /// </summary>
    private SurfaceDecalMap? definitions;
    /// <summary>
    /// 発生通知を受ける同じObjectのEffect再生口を保持する。
    /// </summary>
    private EffekseerSpawner? source;
    /// <summary>
    /// 地形の検索条件を持つ同じObjectのRayを保持する。
    /// </summary>
    private Raycast? probe;
    /// <summary>
    /// 準備済みの共有素材を保持する。
    /// </summary>
    private readonly Dictionary<string, Material> materials = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Asset Pathを正規化した発生元と跡の対応を保持する。
    /// </summary>
    private readonly Dictionary<string, SurfaceDecalSettings> effects = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 再生中の跡を生成順で保持する。
    /// </summary>
    private readonly ActiveEffectBook<SurfaceDecalEffect> active = new();
    /// <summary>
    /// 同じ効果を最後に生成した時刻を保持する。
    /// </summary>
    private readonly Dictionary<string, float> lastSpawns = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 生成間隔を計るSceneの時計を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 表示素材を準備し、衝撃の再生通知へ接続する。
    /// </summary>
    public override void Start() {

        definitions = DataSerializer.Load<SurfaceDecalMap>(Assets, settings);
        source = GameObject.RequireComponent<EffekseerSpawner>("床の跡には同じObjectのEffekseerSpawnerが必要です。");
        probe = GameObject.RequireComponent<Raycast>("床の跡には地形を調べるRaycastが必要です。");
        foreach ((string path, SurfaceDecalSettings value) in definitions.Effects) {

            SettingsValidation.Require(value.Count <= definitions.MaximumActive, settings + ".effects." + path + ".count",
                "一度に並べる跡の数は同時表示数の上限以下にしてください。");
            effects.Add(AssetPath.Normalize(path), value);

            Material material = Assets.LoadMaterial(value.Material);
            material.PrepareForDecal(Core);
            materials[value.Material] = material;

        }
        source.Spawned += OnEffectSpawned;
        source.Cleared += Clear;

    }
    /// <summary>
    /// 連続した衝撃の生成間隔を計る時計を進める。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの停止と時間倍率を反映した秒数</param>
    public override void Update(float deltaSeconds) => elapsed += Context.SimulationPaused ? 0 : deltaSeconds;
    /// <summary>
    /// 寿命や親の破棄で終了した跡を一覧から外す。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) => active.RemoveFinished(value => !value.Finished && value.GameObject.Scene == Scene, Remove);
    /// <summary>
    /// 通知から切り離し、所有する投影を全て解放する。
    /// </summary>
    public override void OnDestroy() {

        if (source is not null) {

            source.Spawned -= OnEffectSpawned;
            source.Cleared -= Clear;

        }
        Clear();

    }
    /// <summary>
    /// 再戦や表示の無効化で跡を取り残さないようにする。
    /// </summary>
    /// <param name="enabled">実効有効状態</param>
    protected override void OnActiveStateChanged(bool enabled) {

        if (!enabled) {

            Clear();

        }

    }

    /// <summary>
    /// 対応する床の跡を、衝撃位置から下へ地形を探して生成する。
    /// </summary>
    /// <param name="request">再生された衝撃の情報</param>
    private void OnEffectSpawned(EffekseerSpawnRequest request) {

        if (!IsEffectivelyActive || definitions is null || probe is null || !effects.TryGetValue(AssetPath.Normalize(request.Effect), out SurfaceDecalSettings? value)) {

            return;

        }
        if (lastSpawns.TryGetValue(request.Effect, out float previous) && elapsed - previous < value.MinimumInterval) {

            return;

        }
        Matrix4x4 facing = Matrix4x4.CreateRotationY(float.DegreesToRadians(request.RotationDegrees.Y));
        bool spawned = false;
        for (int index = 0; index < value.Count; ++index) {

            Vector3 offset = Vector3.Transform(value.OffsetAt(index), facing) * request.Scale;
            spawned |= SpawnOnSurface(request, value, request.Position + offset, request.RotationDegrees.Y + value.YawStep * index);

        }
        if (spawned) {

            lastSpawns[request.Effect] = elapsed;

        }

    }
    /// <summary>
    /// 一つの跡の真下を調べ、命中した床の子として投影を登録する。
    /// </summary>
    /// <param name="request">再生元の倍率・時計・所有者</param>
    /// <param name="value">投影の寸法と寿命</param>
    /// <param name="position">床を探し始めるWorld位置</param>
    /// <param name="yaw">床面内の回転角（度）</param>
    /// <returns>床へ跡を生成したか</returns>
    private bool SpawnOnSurface(EffekseerSpawnRequest request, SurfaceDecalSettings value, Vector3 position, float yaw) {

        if (definitions is null || probe is null
            || !probe.Cast(position + Vector3.UnitY * definitions.ProbeAbove, -Vector3.UnitY, definitions.ProbeDistance, out RaycastHit hit)
            || hit.GameObject is not GameObject ground || ground.Scene != Scene || hit.Normal.Y < 0.5f
            || Math.Abs(position.Y - hit.Position.Y) > definitions.MaximumSurfaceDistance) {

            return false;

        }
        float size = value.Size * request.Scale;
        Matrix4x4 world = Matrix4x4.CreateScale(size, value.ProjectionDepth, size)
            * Matrix4x4.CreateRotationY(float.DegreesToRadians(yaw)) * Matrix4x4.CreateTranslation(hit.Position);
        if (!TransformHierarchy.TryRelative(world, ground, out Matrix4x4 local)) {

            Debug.Log($"床の姿勢を逆変換できないため、ひび割れを省略しました。床: {ground.Name}、効果: {request.Effect}");
            return false;

        }
        GameObject instance = new GameObject.Builder().WithName("SurfaceDecal").Build();
        SurfaceDecalEffect effect = instance.AddComponent<SurfaceDecalEffect>();
        effect.Configure(value, materials[value.Material], request.Owner, request.Speed, local);
        active.EvictOldestIfFull(definitions.MaximumActive, Remove);
        Scene.AddGameObject(instance);
        instance.SetHierarchyParent(ground);
        active.Add(effect);
        return true;

    }
    /// <summary>
    /// このSpawnerが作った跡をSceneから削除する。
    /// </summary>
    /// <param name="effect">削除する跡</param>
    private void Remove(SurfaceDecalEffect effect) {

        if (effect.GameObject.Scene == Scene) {

            Scene.RemoveGameObject(effect.GameObject);

        }

    }
    /// <summary>
    /// 全ての跡を解放し、生成間隔も初期化する。
    /// </summary>
    private void Clear() {

        active.Clear(Remove);
        lastSpawns.Clear();

    }

}
