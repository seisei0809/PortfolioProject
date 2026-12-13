using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// TimelineのEffekseerイベントから、指定位置でEffekseer Effectを再生して管理する。
/// 所有者に追従する指定のEffectは毎Frame位置と向きを合わせ、所有者の時間倍率を再生速度へ反映する。
/// </summary>
[SceneComponent("EffekseerSpawner")]
public sealed class EffekseerSpawner : Component {

    /// <summary>
    /// 事前に読み込んでおくEffekseer Effectのパック内Path一覧を保持する。
    /// </summary>
    [SerializeField]
    private string[] preload = [];
    /// <summary>
    /// このSpawnerが同時に管理する再生数の上限を保持する。
    /// </summary>
    [SerializeField]
    private int maximumActive = 32;
    /// <summary>
    /// 先読みしたEffectを開始時に一度だけ見えない所で再生して、初めて出す時の描画の準備を済ませるかを保持する。
    /// </summary>
    [SerializeField]
    private bool prewarm = false;

    /// <summary>
    /// 再生中のEffectを古い順に保持する。上限・追い出し・解放の共通処理を使う。
    /// </summary>
    private readonly ActiveEffectBook<ActiveEffekseerEffect> _active = new();
    /// <summary>
    /// 描画の準備のために見えない所で再生しているEffectを保持する。
    /// </summary>
    private readonly List<EffekseerInstance> _warming = [];
    /// <summary>
    /// 描画の準備の再生を始めてから経ったFrame数を保持する。
    /// </summary>
    private int _warmFrames;
    /// <summary>
    /// 所有者や指定グループに応じて時間倍率を取得する。
    /// </summary>
    private WorldTime? _worldTime;
    /// <summary>
    /// 描画の準備の再生を置く位置。ステージから遠く離れた真下。
    /// </summary>
    private static readonly Vector3 WarmPosition = new(0.0f, -1000.0f, 0.0f);
    /// <summary>
    /// 描画の準備の再生を続けるFrame数。描画が一度通れば足りるが、数Frameの余裕を持たせる。
    /// </summary>
    private const int WarmFrameCount = 3;

    /// <summary>
    /// Effectの再生直後に、その発生情報を通知する。
    /// </summary>
    internal event Action<EffekseerSpawnRequest>? Spawned;
    /// <summary>
    /// 所有するEffectを全て止めた時に通知する。
    /// </summary>
    internal event Action? Cleared;

    /// <summary>
    /// 指定グループ、所有者、既定グループの順で再生の時間グループを選ぶ。
    /// </summary>
    /// <param name="owner">効果の所有者</param>
    /// <param name="group">台本などで指定したグループ</param>
    /// <returns>現在の時間倍率</returns>
    private float EffectScale(Character? owner, string? group) {

        string timeGroup = group ?? (owner is { IsRuntimeReady: true } ? owner.TimeGroup : TimeGroups.Default);
        return _worldTime?.GetScale(timeGroup) ?? 1.0f;

    }

    /// <summary>
    /// 事前読み込み対象のEffectを読み込む。
    /// </summary>
    public override void Start() {

        _worldTime = Scene.GetComponents<WorldTime>().FirstOrDefault();
        SettingsValidation.NotNull(preload, "effekseerSpawner.preload", "先読みの設定を指定してください。");
        SettingsValidation.Require(maximumActive > 0, "effekseerSpawner.maximumActive", "maximumActiveには正の値を指定してください。");

        foreach (string effect in preload) {

            EffekseerEffect? loaded = Assets.TryLoadEffekseer(effect);
            // 初めての描画でEffekseerが描画の設定を作るため、戦闘中に初めて出す時に止まらないよう、ここで一度描かせておく。
            if (prewarm && loaded is not null) {

                _warming.Add(loaded.Play(WarmPosition));

            }

        }

    }
    /// <summary>
    /// 準備用の再生と、時間グループの速度で数える再生期限を更新する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_warming.Count > 0 && ++_warmFrames >= WarmFrameCount) {

            StopWarming();

        }

        foreach (ActiveEffekseerEffect active in _active.Entries) {

            // 行動に付くEffectは所有者と同じ時計で止め、減速中に演出だけ先に消えないようにする。
            if (active.LifetimeRemaining > 0.0f) {

                active.LifetimeRemaining -= deltaSeconds * EffectScale(active.Owner, active.TimeGroup);
                if (active.LifetimeRemaining <= 0.0f) {

                    active.Instance.Stop();

                }

            }

        }

    }
    /// <summary>
    /// Nativeの更新直前に、再生中の効果を各時間グループの速さへそろえる。
    /// </summary>
    public override void PrePhysicsUpdate() {

        foreach (ActiveEffekseerEffect active in _active.Entries) {

            if (!active.Instance.IsPlaying) {

                continue;

            }

            float speed = active.BaseSpeed * EffectScale(active.Owner, active.TimeGroup);
            if (speed != active.AppliedSpeed) {

                active.Instance.SetSpeed(speed);
                active.AppliedSpeed = speed;

            }

        }

    }
    /// <summary>
    /// Native Simulation後に、所有者へ追従するEffectの位置を今回の描画へ合わせ、再生が終わったEffectを解放する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        IReadOnlyList<ActiveEffekseerEffect> entries = _active.Entries;
        for (int index = entries.Count - 1; index >= 0; --index) {

            ActiveEffekseerEffect active = entries[index];
            // 所有者の移動とNative Animationが確定した後で、今回描画する位置へ一度だけ合わせる。
            if (active.Owner is { IsRuntimeReady: true } owner && active.Instance.IsPlaying) {

                Vector3 forward = owner.Forward;
                Vector3 offset = GameMath.RightOf(forward) * active.LocalOffset.X + Vector3.UnitY * active.LocalOffset.Y + forward * active.LocalOffset.Z;
                if (active.Bone.Length > 0 && TryGetBoneWorldPosition(owner, active.Bone, out Vector3 position)) {

                    active.Instance.SetPosition(position + offset);

                }
                else if (active.Attach) {

                    active.Instance.SetPosition(owner.Position + offset);

                }

                if (active.Bone.Length > 0 || active.Attach) {

                    active.Instance.SetRotation(new Vector3(active.Rotation.X,
                        active.Rotation.Y + GameMath.YawDegreesOf(forward) - active.SpawnYaw, active.Rotation.Z));

                }

            }

        }

        _active.RemoveFinished(active => active.Instance.IsPlaying, active => active.Instance.Dispose());

    }
    /// <summary>
    /// このSpawnerが管理するEffectを止めて解放する。
    /// </summary>
    public override void OnDestroy() {

        StopWarming();
        StopAll();

    }
    /// <summary>
    /// このSpawnerが再生中のEffectなら止める。すでに終わって解放済みのEffectには何もしない。
    /// </summary>
    /// <param name="instance">Spawnが返したInstance</param>
    public void Stop(EffekseerInstance instance) {

        if (IsActive(instance)) {

            instance.Stop();

        }

    }
    /// <summary>
    /// このSpawnerがまだ管理している（解放されていない）Effectかを調べる。
    /// </summary>
    /// <param name="instance">Spawnが返したInstance</param>
    /// <returns>管理中の場合はtrue</returns>
    public bool IsActive(EffekseerInstance instance) => _active.Entries.Any(active => ReferenceEquals(active.Instance, instance));
    /// <summary>
    /// このSpawnerが再生中のEffectなら位置と向きを変える。すでに終わって解放済みのEffectには何もしない。
    /// </summary>
    /// <param name="instance">Spawnが返したInstance</param>
    /// <param name="position">新しいWorld位置</param>
    /// <param name="rotationDegrees">新しいEuler角、度。nullなら向きは変えない</param>
    public void Move(EffekseerInstance instance, Vector3 position, Vector3? rotationDegrees = null) {

        if (!IsActive(instance) || !instance.IsPlaying) {

            return;

        }

        instance.SetPosition(position);
        if (rotationDegrees is Vector3 rotation) {

            instance.SetRotation(rotation);

        }

    }
    /// <summary>
    /// このSpawnerが再生したEffectをすべて止める。
    /// </summary>
    public void StopAll() {

        Cleared?.Invoke();
        _active.Clear(active => {

            active.Instance.Stop();
            active.Instance.Dispose();

        });

    }
    /// <summary>
    /// Effekseerの全Effectを一時停止または再開する（ヒットストップ用）。
    /// </summary>
    /// <param name="paused">一時停止する場合はtrue</param>
    public void SetPaused(bool paused) => Core.SetEffekseerPaused(paused);

    /// <summary>
    /// Effekseer Effectを再生する。上限を超えるときは一番古いEffectを止めて枠を空ける。
    /// </summary>
    /// <param name="request">再生するEffectと、位置・向き・追従などの設定</param>
    /// <returns>再生中Effectの操作用Instance。Effect Fileが無い場合はnull</returns>
    internal EffekseerInstance? Spawn(EffekseerSpawnRequest request) {

        float scale = request.Scale;
        float speed = request.Speed;
        if (!float.IsFinite(scale) || scale <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(request), "request.Scaleには正の有限値を指定してください。");

        }

        if (!float.IsFinite(speed) || speed < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(request), "request.Speedには0以上の有限値を指定してください。");

        }

        EffekseerEffect? asset = Assets.TryLoadEffekseer(request.Effect);
        if (asset is null) {

            return null;

        }

        _active.EvictOldestIfFull(maximumActive, active => {

            active.Instance.Stop();
            active.Instance.Dispose();

        });

        Character? owner = request.Owner;
        Vector3 position = request.Position;
        float appliedSpeed = speed * EffectScale(owner, request.TimeGroup);
        string boneName = owner is not null ? request.Bone : string.Empty;
        // 追従する場合や骨に付く場合は、所有者のRight・Up・Forward基準の相対Offsetを保存する。骨からのOffsetも同じ側へ置くため、旋回しても同じ基準で保つ。
        Vector3 localOffset = Vector3.Zero;
        float spawnYaw = 0.0f;
        if (owner is not null && (request.Attach || boneName.Length > 0)) {

            Vector3 forward = owner.Forward;
            Vector3 delta = position - owner.Position;
            localOffset = new Vector3(Vector3.Dot(delta, GameMath.RightOf(forward)), delta.Y, Vector3.Dot(delta, forward));
            spawnYaw = GameMath.YawDegreesOf(forward);
            if (boneName.Length > 0 && TryGetBoneWorldPosition(owner, boneName, out Vector3 bonePosition)) {

                position = bonePosition + delta;

            }

        }

        EffekseerInstance instance = asset.Play(position, request.RotationDegrees,
            new Vector3(scale) * (request.Stretch ?? Vector3.One), appliedSpeed);
        _active.Add(new ActiveEffekseerEffect {
            Instance = instance,
            Owner = owner,
            TimeGroup = request.TimeGroup,
            Attach = request.Attach,
            LocalOffset = localOffset,
            Rotation = request.RotationDegrees,
            SpawnYaw = spawnYaw,
            BaseSpeed = speed,
            AppliedSpeed = appliedSpeed,
            Bone = boneName,
            LifetimeRemaining = request.Lifetime
        });
        Spawned?.Invoke(request with { Position = position });
        return instance;

    }
    /// <summary>
    /// 所有者のModelの骨のWorld位置を求める。Model空間の位置に所有者のScaleとY回転を掛けて、Transformの位置へ足す。
    /// </summary>
    /// <param name="owner">骨を持つCharacter</param>
    /// <param name="bone">骨の名前</param>
    /// <param name="position">求めたWorld位置の出力先</param>
    /// <returns>Modelの準備が済んでいて骨が見つかった場合はtrue</returns>
    internal static bool TryGetBoneWorldPosition(Character owner, string bone, out Vector3 position) {

        position = Vector3.Zero;
        RiggedModelRenderer? renderer = owner.GameObject.GetComponent<RiggedModelRenderer>();
        if (renderer is null || !renderer.IsReady || !renderer.TryGetNodePosition(bone, out Vector3 local)) {

            return false;

        }

        Transform transform = owner.GameObject.Transform;
        Vector3 scaled = new(local.X * transform.Scale[0], local.Y * transform.Scale[1], local.Z * transform.Scale[2]);
        position = transform.GetPosition() + Vector3.Transform(scaled,
            Matrix4x4.CreateRotationY(GameMath.DegreesToRadians(transform.Rotation[1])));
        return true;

    }
    /// <summary>
    /// 描画の準備のために再生しているEffectを止めて解放する。
    /// </summary>
    private void StopWarming() {

        foreach (EffekseerInstance instance in _warming) {

            instance.Stop();
            instance.Dispose();

        }

        _warming.Clear();

    }

}
