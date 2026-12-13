using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ステージに常時置く効果（篝火の炎・漂う気など）を、設定の位置へ並べて再生し続ける。
/// 再生は配置済みのEffekseerSpawnerへ任せ、Sceneの破棄・無効化で止める。
/// </summary>
[SceneComponent("AmbientEffects")]
public sealed class AmbientEffects : Component {

    /// <summary>
    /// 再生口のEffekseerSpawnerを持つGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;
    /// <summary>
    /// 効果と位置の一覧のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;
    /// <summary>
    /// 効果と一緒に位置ごとの環境音も鳴らすかを保持する。
    /// </summary>
    [SerializeField]
    private bool playSounds = true;

    /// <summary>
    /// 読み込んだ効果の一覧を保持する。
    /// </summary>
    private AmbientEffectSettings? definitions;
    /// <summary>
    /// 再生口を保持する。
    /// </summary>
    private EffekseerSpawner? spawner;
    /// <summary>
    /// 再生中の効果を保持する。止める時に使う。
    /// </summary>
    private readonly List<EffekseerInstance> playing = [];
    /// <summary>
    /// 各地点のループ音を別々に止めるための所有元を保持する。
    /// </summary>
    private readonly List<object> soundOwners = [];

    /// <summary>
    /// 効果の一覧を読み、再生口を確かめる。
    /// </summary>
    public override void Start() {

        definitions = DataSerializer.Load<AmbientEffectSettings>(Assets, settings);
        definitions.Validate(settings);
        spawner = (effects ?? throw new InvalidDataException("AmbientEffects.effectsには再生口のGameObjectを指定してください。"))
            .RequireComponent<EffekseerSpawner>("AmbientEffects.effectsにはEffekseerSpawnerが必要です。");

    }
    /// <summary>
    /// 再生していない時に、全ての位置へ効果を出す。再生口の準備が済むまでは次のFrameで出し直す。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (definitions is null || spawner is null) {

            return;

        }
        // 他の処理で全停止された時も、次のFrameで出し直して途切れさせない。
        if (playing.Count > 0 && playing.TrueForAll(spawner.IsActive)) {

            return;

        }
        Stop();
        foreach (AmbientEffectGroup group in definitions.Groups) {

            for (int index = 0; index < group.Points.Count; ++index) {

                EffekseerInstance? instance = spawner.Spawn(new EffekseerSpawnRequest {
                    Effect = group.Effect,
                    Position = group.PointAt(index),
                    Scale = group.Scale
                });
                if (instance is null) {

                    Stop();
                    return;

                }
                playing.Add(instance);

            }

        }
        if (playSounds && Context.Sounds is { } sounds) {

            foreach (AmbientEffectGroup group in definitions.Groups.Where(group => group.Sound.Length > 0)) {

                for (int index = 0; index < group.Points.Count; ++index) {

                    object owner = new();
                    sounds.SetLoop(group.Sound, owner, true, group.PointAt(index));
                    soundOwners.Add(owner);

                }

            }

        }

    }
    /// <summary>
    /// 無効になったら効果を止める。有効に戻れば次のUpdateで出し直す。
    /// </summary>
    /// <param name="active">有効になったか</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            Stop();

        }

    }
    /// <summary>
    /// 破棄で効果を止める。
    /// </summary>
    public override void OnDestroy() => Stop();
    /// <summary>
    /// 再生中の効果を全て止める。
    /// </summary>
    private void Stop() {

        foreach (object owner in soundOwners) {

            Context.Sounds?.StopOwner(owner);

        }
        soundOwners.Clear();
        if (spawner is not null) {

            foreach (EffekseerInstance instance in playing) {

                if (spawner.IsActive(instance)) {

                    spawner.Stop(instance);

                }

            }

        }
        playing.Clear();

    }

}
