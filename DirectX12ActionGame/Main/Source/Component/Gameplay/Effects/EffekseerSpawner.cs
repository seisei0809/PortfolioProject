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
    /// 再生中のEffectを古い順に保持する。上限・追い出し・解放の共通処理を使う。
    /// </summary>
    private readonly ActiveEffectBook<ActiveEffect> _active = new();

    /// <summary>
    /// 事前読み込み対象のEffectを読み込む。
    /// </summary>
    public override void Start() {

        SettingsValidation.NotNull(preload, "effekseerSpawner.preload", "preload settings required");
        SettingsValidation.Require(maximumActive > 0, "effekseerSpawner.maximumActive", "positive maximumActive required");

        foreach (string effect in preload) {

            Assets.TryLoadEffekseer(effect);

        }

    }
    /// <summary>
    /// 所有者に追従するEffectの位置・向きと、所有者の時間倍率に合わせた再生速度を更新する。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        foreach (ActiveEffect active in _active.Entries) {

            // 行動に付くEffectは所有者と同じ時計で止め、減速中に演出だけ先に消えないようにする。
            if (active.LifetimeRemaining > 0.0f) {

                active.LifetimeRemaining -= deltaSeconds * (active.Owner is { IsRuntimeReady: true } timedOwner ? timedOwner.TimeScale : 1.0f);
                if (active.LifetimeRemaining <= 0.0f) {

                    active.Instance.Stop();
                    continue;

                }

            }

            if (active.Owner is not { IsRuntimeReady: true } owner || !active.Instance.IsPlaying) {

                continue;

            }

            float speed = active.BaseSpeed * owner.TimeScale;
            if (speed != active.AppliedSpeed) {

                active.Instance.SetSpeed(speed);
                active.AppliedSpeed = speed;

            }

        }

    }
    /// <summary>
    /// Native Simulation後に、所有者へ追従するEffectの位置を今回の描画へ合わせ、再生が終わったEffectを解放する。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        IReadOnlyList<ActiveEffect> entries = _active.Entries;
        for (int index = entries.Count - 1; index >= 0; --index) {

            ActiveEffect active = entries[index];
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

                    active.Instance.SetRotation(new Vector3(active.Rotation.X, active.Rotation.Y + GameMath.YawDegreesOf(forward) - active.SpawnYaw, active.Rotation.Z));

                }

            }

        }

        _active.RemoveFinished(active => active.Instance.IsPlaying, active => active.Instance.Dispose());

    }
    /// <summary>
    /// このSpawnerが管理するEffectを止めて解放する。
    /// </summary>
    public override void OnDestroy() {

        StopAll();

    }
    /// <summary>
    /// このSpawnerが再生中のEffectなら止める。すでに終わって解放済みのEffectには何もしない。
    /// </summary>
    /// <param name = "instance">Spawnが返したInstance</param>
    public void Stop(EffekseerInstance instance) {

        if (IsActive(instance)) {

            instance.Stop();

        }

    }
    /// <summary>
    /// このSpawnerがまだ管理している（解放されていない）Effectかを調べる。
    /// </summary>
    /// <param name = "instance">Spawnが返したInstance</param>
    /// <returns>管理中の場合はtrue</returns>
    public bool IsActive(EffekseerInstance instance) => _active.Entries.Any(active => ReferenceEquals(active.Instance, instance));
    /// <summary>
    /// このSpawnerが再生中のEffectなら位置と向きを変える。すでに終わって解放済みのEffectには何もしない。
    /// </summary>
    /// <param name = "instance">Spawnが返したInstance</param>
    /// <param name = "position">新しいWorld位置</param>
    /// <param name = "rotationDegrees">新しいEuler角、度。nullなら向きは変えない</param>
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

        _active.Clear(active => {

            active.Instance.Stop();
            active.Instance.Dispose();

        });

    }
    /// <summary>
    /// Effekseerの全Effectを一時停止または再開する（ヒットストップ用）。
    /// </summary>
    /// <param name = "paused">一時停止する場合はtrue</param>
    public void SetPaused(bool paused) => Core.SetEffekseerPaused(paused);

    /// <summary>
    /// Effekseer Effectを再生する。上限を超えるときは一番古いEffectを止めて枠を空ける。
    /// </summary>
    /// <param name = "request">再生するEffectと、位置・向き・追従などの設定</param>
    /// <returns>再生中Effectの操作用Instance。Effect Fileが無い場合はnull</returns>
    internal EffekseerInstance? Spawn(EffekseerSpawnRequest request) {

        float scale = request.Scale;
        float speed = request.Speed;
        if (!float.IsFinite(scale) || scale <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(request), "request.Scale must be finite and positive.");

        }

        if (!float.IsFinite(speed) || speed < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(request), "request.Speed must be finite and not negative.");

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
        float appliedSpeed = owner is { IsRuntimeReady: true } ? speed * owner.TimeScale : speed;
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

        EffekseerInstance instance = asset.Play(position, request.RotationDegrees, new Vector3(scale) * (request.Stretch ?? Vector3.One), appliedSpeed);
        _active.Add(new ActiveEffect {
            Instance = instance,
            Owner = owner,
            Attach = request.Attach,
            LocalOffset = localOffset,
            Rotation = request.RotationDegrees,
            SpawnYaw = spawnYaw,
            BaseSpeed = speed,
            AppliedSpeed = appliedSpeed,
            Bone = boneName,
            LifetimeRemaining = request.Lifetime
        });
        return instance;

    }
    /// <summary>
    /// 所有者のModelの骨のWorld位置を求める。Model空間の位置に所有者のScaleとY回転を掛けて、Transformの位置へ足す。
    /// </summary>
    /// <param name = "owner">骨を持つCharacter</param>
    /// <param name = "bone">骨の名前</param>
    /// <param name = "position">求めたWorld位置の出力先</param>
    /// <returns>Modelの準備が済んでいて骨が見つかった場合はtrue</returns>
    internal static bool TryGetBoneWorldPosition(Character owner, string bone, out Vector3 position) {

        position = Vector3.Zero;
        RiggedModelRenderer? renderer = owner.GameObject.GetComponent<RiggedModelRenderer>();
        if (renderer is null || !renderer.IsReady || !renderer.TryGetNodePosition(bone, out Vector3 local)) {

            return false;

        }

        Transform transform = owner.GameObject.Transform;
        Vector3 scaled = new(local.X * transform.Scale[0], local.Y * transform.Scale[1], local.Z * transform.Scale[2]);
        position = transform.GetPosition() + Vector3.Transform(scaled, Matrix4x4.CreateRotationY(GameMath.DegreesToRadians(transform.Rotation[1])));
        return true;

    }

    /// <summary>
    /// 再生中のEffectと、追従・時間倍率の状態。
    /// </summary>
    private sealed class ActiveEffect {

        /// <summary>
        /// 再生中のInstanceを取得する。
        /// </summary>
        public required EffekseerInstance Instance { get; init; }
        /// <summary>
        /// Effectを出したCharacterを取得する。いなければnull。
        /// </summary>
        public Character? Owner { get; init; }
        /// <summary>
        /// 所有者へ追従するかを取得する。
        /// </summary>
        public bool Attach { get; init; }
        /// <summary>
        /// 追従時の所有者基準Offset（右・上・前）を取得する。
        /// </summary>
        public Vector3 LocalOffset { get; init; }
        /// <summary>
        /// 生成時に指定されたEuler角、度を取得する。
        /// </summary>
        public Vector3 Rotation { get; init; }
        /// <summary>
        /// 生成時の所有者のY軸角、度を取得する。
        /// </summary>
        public float SpawnYaw { get; init; }
        /// <summary>
        /// 時間倍率を掛ける前の再生速度を取得する。
        /// </summary>
        public float BaseSpeed { get; init; }
        /// <summary>
        /// Effectへ設定済みの再生速度を取得または設定する。
        /// </summary>
        public float AppliedSpeed { get; set; }
        /// <summary>
        /// 追従する骨の名前を取得または設定する。空なら骨には追従しない。
        /// </summary>
        public string Bone { get; set; } = string.Empty;
        /// <summary>
        /// 止めるまでの所有者の残り行動秒数を取得または設定する。0以下なら寿命を設けない。
        /// </summary>
        public float LifetimeRemaining { get; set; }

    }

}
