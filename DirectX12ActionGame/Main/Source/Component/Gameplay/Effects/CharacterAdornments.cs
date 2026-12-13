using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じGameObjectのキャラクターに、装飾の効果と光を付いて回らせる（ボスの頭に宿る魂の炎・背中の光輪など）。
/// 効果の追従は配置済みのEffekseerSpawnerへ任せ、光はSceneに置いた光源を毎Frame体の相対位置へ動かす。
/// </summary>
[SceneComponent("CharacterAdornments")]
public sealed class CharacterAdornments : Component {

    /// <summary>
    /// 再生口のEffekseerSpawnerを持つGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;
    /// <summary>
    /// 装飾の一覧のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;
    /// <summary>
    /// 付いて回らせる光源のGameObjectを、設定のlightsと同じ順で保持する。
    /// </summary>
    [SerializeField]
    private GameObject[] lights = [];

    /// <summary>
    /// 読み込んだ装飾の一覧を保持する。
    /// </summary>
    private CharacterAdornmentSettings? definitions;
    /// <summary>
    /// 再生口を保持する。
    /// </summary>
    private EffekseerSpawner? spawner;
    /// <summary>
    /// 付いて回る相手を保持する。
    /// </summary>
    private Character? owner;
    /// <summary>
    /// 光源と、揺らがせる前の明るさを保持する。
    /// </summary>
    private readonly List<(LightComponent Light, float BaseIntensity)> lightSources = [];
    /// <summary>
    /// 再生中の効果を保持する。止める時に使う。
    /// </summary>
    private readonly List<EffekseerInstance> playing = [];
    /// <summary>
    /// 光の揺らぎに使う経過秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 効果を出した時のボスの段階を保持する。段階が変われば出し直す。
    /// </summary>
    private int shownStage = -1;

    /// <summary>
    /// 装飾の一覧を読み、相手・再生口・光源を確かめる。
    /// </summary>
    public override void Start() {

        definitions = DataSerializer.Load<CharacterAdornmentSettings>(Assets, settings);
        definitions.Validate(settings);
        owner = GameObject.RequireComponent<Character>("CharacterAdornmentsには同じObjectのキャラクターが必要です。");
        spawner = (effects ?? throw new InvalidDataException("CharacterAdornments.effectsには再生口のGameObjectを指定してください。"))
            .RequireComponent<EffekseerSpawner>("CharacterAdornments.effectsにはEffekseerSpawnerが必要です。");
        if (lights.Length != definitions.Lights.Count) {

            throw new InvalidDataException($"CharacterAdornments.lightsの数（{lights.Length}）が、{settings}のlightsの数（{definitions.Lights.Count}）と合いません。");

        }
        foreach (GameObject light in lights) {

            LightComponent source = light.RequireComponent<LightComponent>("CharacterAdornments.lightsには光源が必要です。");
            lightSources.Add((source, source.Intensity));

        }

    }
    /// <summary>
    /// 効果が途切れていれば出し直す。相手の準備が済むまでは待つ。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        elapsed += deltaSeconds;
        if (definitions is null || spawner is null || owner is not { IsRuntimeReady: true }) {

            return;

        }
        int stage = owner is BossController boss ? boss.StageIndex + (boss.AdornmentsAhead ? 1 : 0) : int.MaxValue;
        List<AdornmentEffect> shown = definitions.Effects.Where(item => stage >= item.FromStage).ToList();
        if (stage == shownStage && playing.Count == shown.Count && playing.TrueForAll(spawner.IsActive)) {

            return;

        }
        Stop();
        shownStage = stage;
        foreach (AdornmentEffect adornment in shown) {

            EffekseerInstance? instance = spawner.Spawn(new EffekseerSpawnRequest {
                Effect = adornment.Effect,
                Position = WorldOf(adornment.LocalOffset()),
                RotationDegrees = new Vector3(adornment.Rotation[0], adornment.Rotation[1] + GameMath.YawDegreesOf(owner.Forward), adornment.Rotation[2]),
                Scale = adornment.Scale,
                Owner = owner,
                Attach = true,
                Bone = adornment.Bone
            });
            if (instance is null) {

                Stop();
                return;

            }
            playing.Add(instance);

        }

    }
    /// <summary>
    /// 体の移動とAnimationが確定した後で、光源を体の相対位置へ動かし、明るさを揺らがせる。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (definitions is null || owner is not { IsRuntimeReady: true }) {

            return;

        }
        for (int index = 0; index < lightSources.Count; ++index) {

            AdornmentLight adornment = definitions.Lights[index];
            Vector3 position = WorldOf(adornment.LocalOffset());
            if (adornment.Bone.Length > 0 && EffekseerSpawner.TryGetBoneWorldPosition(owner, adornment.Bone, out Vector3 bone)) {

                position = bone + (position - owner.Position);

            }
            (LightComponent light, float baseIntensity) = lightSources[index];
            light.GameObject.Transform.Position = [position.X, position.Y, position.Z];
            // 二つの周期を重ねて、規則的に見えない揺らぎにする。
            float phase = elapsed * adornment.FlickerSpeed * MathF.Tau;
            float wave = 0.6f * MathF.Sin(phase) + 0.4f * MathF.Sin(phase * 2.37f + index);
            light.Intensity = MathF.Max(0.0f, baseIntensity * (1.0f + adornment.Flicker * wave));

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
    /// 体の右・上・前を軸にした相対位置を、World位置へ直す。
    /// </summary>
    /// <param name="local">右・上・前の相対位置（m）</param>
    /// <returns>World位置（m）</returns>
    private Vector3 WorldOf(Vector3 local) {

        Character target = owner ?? throw new InvalidOperationException("CharacterAdornmentsは開始されていません。");
        Vector3 forward = target.Forward;
        return target.Position + GameMath.RightOf(forward) * local.X + Vector3.UnitY * local.Y + forward * local.Z;

    }
    /// <summary>
    /// 再生中の効果を全て止める。
    /// </summary>
    private void Stop() {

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
