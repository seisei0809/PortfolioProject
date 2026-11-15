using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 雲の層の板へ経過秒を渡し、シェーダーで流れと形の変化を進める。流れの向き・速さ・形はMaterial JSONで決め、
/// 層ごとの形の違いはシェーダーが板の高さから作る。
/// </summary>
[SceneComponent("CloudLayer")]
public sealed class CloudLayer : Component {

    /// <summary>
    /// 経過秒を渡す雲のMaterialを保持する。
    /// </summary>
    private Material? material;
    /// <summary>
    /// シェーダーへ渡す経過秒を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 同じGameObjectの描画部品から雲のMaterialを取得する。
    /// </summary>
    public override void Start() {

        ModelRenderer renderer = GameObject.RequireComponent<ModelRenderer>("CloudLayerには同じGameObjectにModelRendererが必要です。");
        material = renderer.GetMaterial(0) ?? throw new InvalidDataException("CloudLayerのModelRendererには雲のMaterialを指定してください。");

    }
    /// <summary>
    /// Sceneの時間で経過秒を進め、シェーダーへ渡す。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの時間倍率と停止を反映した経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (material is null) {

            return;

        }
        elapsed += deltaSeconds;
        material.SetFloat(MaterialParameterNames.CustomFloat0, elapsed);

    }

}
