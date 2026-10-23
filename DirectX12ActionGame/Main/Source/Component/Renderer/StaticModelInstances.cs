using Seisei3DActionGame.Data;
using Seisei3DActionGame.Gameplay;
using System.Text.Json;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 共通Modelを参照する1個の配置情報を保持する。
/// </summary>
public sealed class ModelInstancePlacement {

    /// <summary>
    /// Model設定のPack内Pathを取得または設定する。
    /// </summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>
    /// Slot順のMaterial一覧を取得または設定する。
    /// </summary>
    public List<string> Materials { get; set; } = [];
    /// <summary>
    /// この配置が投影デカールを受けるかを取得または設定する。
    /// </summary>
    public bool ReceivesDecals { get; set; } = true;
    /// <summary>
    /// 配置Transformを取得または設定する。
    /// </summary>
    public Transform Transform { get; set; } = new();

}

/// <summary>
/// 明示的な配置Assetから個別のGameObjectを作り、Nativeの同一Model描画をInstancingへまとめる。
/// </summary>
[SceneComponent("StaticModelInstances")]
public sealed class StaticModelInstances : Component {

    /// <summary>
    /// 配置一覧JSONのPack内Pathを保持する。
    /// </summary>
    [SerializeField]
    private string layout = string.Empty;
    /// <summary>
    /// 配置全体へ加える表示専用の平行移動を保持する。
    /// </summary>
    [SerializeField]
    private float[] positionOffset = [0, 0, 0];
    /// <summary>
    /// 配置群を生成時の座標へ固定し、Nativeへの繰り返しの座標送信を省くかを保持する。
    /// </summary>
    [SerializeField]
    private bool staticTransform = true;

    /// <summary>
    /// この部品が生成したScene Objectを保持する。
    /// </summary>
    private readonly List<GameObject> _instances = [];

    /// <summary>
    /// 配置を検証してからSceneへ生成し、Model準備を既存AssetManagerへ要求する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Require(positionOffset is { Length: 3 } && positionOffset.All(value => float.IsFinite(value)), "Instance.positionOffset", "three finite values required");
        List<ModelInstancePlacement> placements = DataValidation.Required(JsonSerializer.Deserialize<List<ModelInstancePlacement>>(Assets.ReadText(layout), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }), "Instance layout is empty.");
        foreach (ModelInstancePlacement placement in placements) {

            SettingsValidation.Text(placement.Model, "Instance.layout.model");
            SettingsValidation.NotNull(placement.Materials, "Instance.layout.materials", "materials required");
            SettingsValidation.NotNull(placement.Transform, "Instance.layout.transform", "transform required");
            placement.Transform.Validate();
            if (placement.Materials.Any(string.IsNullOrWhiteSpace)) {

                throw new InvalidDataException("Instance material paths must not be empty.");

            }
        }
        foreach (ModelInstancePlacement placement in placements) {

            for (int axis = 0; axis < 3; ++axis) {

                placement.Transform.Position[axis] += positionOffset[axis];

            }
            GameObject instance = Scene.CreateGameObject(Path.GetFileNameWithoutExtension(placement.Model), placement.Transform);
            _instances.Add(instance);
            instance.AddComponent<StaticModelRenderer>(renderer => {

                renderer.StaticTransform = staticTransform;
                renderer.ReceivesDecals = placement.ReceivesDecals;
                // 不透明InstancingのBufferは固定World用なので、動かす配置は通常の個別描画へ分ける。
                renderer.ConfigureAsset(placement.Model, placement.Materials, useInstancing: staticTransform);

            });

        }

    }
    /// <summary>
    /// 所有する配置群の表示を親と揃える。
    /// </summary>
    /// <param name="active">親の有効状態</param>
    protected override void OnActiveStateChanged(bool active) {

        foreach (GameObject instance in _instances) {

            instance.Active = active;

        }

    }
    /// <summary>
    /// 親の削除時に生成した配置だけをSceneから削除する。
    /// </summary>
    public override void OnDestroy() {

        foreach (GameObject instance in _instances) {

            Scene.RemoveGameObject(instance);

        }
        _instances.Clear();

    }

}
