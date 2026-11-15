using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 同じプレビューシーンの中で、指定した風景の配置だけを表示する。
/// </summary>
[SceneComponent("PreviewVariant")]
public sealed class PreviewVariant : Component, IScenePreparation {

    /// <summary>
    /// カット列から選ぶ風景の識別子を保持する。
    /// </summary>
    [SerializeField]
    private string id = string.Empty;
    /// <summary>
    /// この風景の表示対象を保持する。
    /// </summary>
    [SerializeField]
    private string[] objects = [];
    /// <summary>
    /// この風景を表示する間に向きと色を合わせる、背景で共有する平行光を保持する。未指定なら変えない。
    /// </summary>
    [SerializeField]
    private GameObject? light = null;
    /// <summary>
    /// 平行光の向き（度、Pitch / Yaw / Roll）を保持する。
    /// </summary>
    [SerializeField]
    private float[] lightRotation = [];
    /// <summary>
    /// 平行光のRGBを保持する。
    /// </summary>
    [SerializeField]
    private float[] lightColor = [];
    /// <summary>
    /// 平行光の環境光のRGBを保持する。
    /// </summary>
    [SerializeField]
    private float[] lightAmbient = [];

    /// <summary>
    /// 読込時に解決した表示対象を保持する。
    /// </summary>
    private GameObject[] targets = [];
    /// <summary>
    /// 読込時に解決した共有の平行光を保持する。未指定ならnull。
    /// </summary>
    private DirectionalLight? sharedLight;
    /// <summary>
    /// 全背景の描画準備が終わったかを保持する。
    /// </summary>
    private bool prepared;
    /// <summary>
    /// 準備完了後に表示する風景の識別子を保持する。
    /// </summary>
    private string requestedVariant = string.Empty;

    /// <summary>
    /// Sceneの表示開始に必要な準備が完了したかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => prepared;

    /// <summary>
    /// 非表示の風景を含めた描画準備が完了したかを取得する。
    /// </summary>
    internal bool IsPrepared => prepared;

    /// <summary>
    /// 全背景のObjectを開始し、最初のロード画面内でNative描画資源も準備する。
    /// </summary>
    public override void Start() {

        targets = objects.Select(reference => Scene.GameObjects.SingleOrDefault(value => value.Id == reference)
            ?? throw new InvalidDataException($"背景表示のオブジェクトが見つかりません: {reference}")).ToArray();
        foreach (GameObject item in targets) {

            item.Active = true;

        }
        // 平行光は一つしか有効にできないため、風景ごとの光は共有の一つへ値を当てて切り替える。
        if (light is not null) {

            sharedLight = light.RequireComponent<DirectionalLight>("PreviewVariant.lightにはDirectionalLightが必要です。");
            SettingsValidation.Require(lightRotation.Length == 3 && lightRotation.All(float.IsFinite), "PreviewVariant.lightRotation",
                "有限の数値を3個指定してください。");
            SettingsValidation.Require(lightColor.Length == 3 && lightAmbient.Length == 3, "PreviewVariant.lightColor",
                "lightColorとlightAmbientにはRGBの3個を指定してください。");

        }

    }
    /// <summary>
    /// 全背景のRendererが利用可能になってから、予約した風景だけを表示する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの秒数</param>
    public override void Update(float deltaSeconds) {

        if (prepared || Scene.GetComponents<ModelRenderer>().Any(renderer => renderer.Enabled && renderer.GameObject.Active && !renderer.IsReady)) {

            return;

        }
        prepared = true;
        Show(requestedVariant);

    }
    /// <summary>
    /// 選択した風景に一致する時だけ配置Objectを有効にする。
    /// </summary>
    /// <param name="variant">カット列が指定した風景の識別子</param>
    internal void Show(string variant) {

        requestedVariant = variant;
        if (!prepared) {

            return;

        }
        foreach (GameObject item in targets) {

            item.Active = id == variant;

        }
        if (sharedLight is not null && id == variant) {

            sharedLight.GameObject.Transform.Rotation = [lightRotation[0], lightRotation[1], lightRotation[2]];
            sharedLight.Color = new Vector3(lightColor[0], lightColor[1], lightColor[2]);
            sharedLight.Ambient = new Vector3(lightAmbient[0], lightAmbient[1], lightAmbient[2]);

        }

    }

}
