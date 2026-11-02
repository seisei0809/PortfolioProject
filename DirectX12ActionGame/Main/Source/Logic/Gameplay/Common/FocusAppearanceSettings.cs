using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Actorの役割ごとの本体復元・Slot保護・演出コピーを定義する。
/// </summary>
public sealed class FocusAppearanceSettings : IValidatable {

    /// <summary>
    /// 演出コピーの横ずれ量を画面Pixel単位で取得または設定する。空なら重ね描きしない。
    /// </summary>
    public float[] OverlayOffsetsPixels { get; set; } = [];
    /// <summary>
    /// 演出コピーをScene内または画面効果後へ描く層を取得または設定する。
    /// </summary>
    public ModelRenderLayer OverlayLayer { get; set; } = ModelRenderLayer.AfterPostProcess;
    /// <summary>
    /// 重ねるActor演出のMaterial Pathを取得または設定する。
    /// </summary>
    public string OverlayMaterial { get; set; } = "";
    /// <summary>
    /// 元色の本体を後描画で復元するかを取得または設定する。
    /// </summary>
    public bool RestoreBody { get; set; } = true;
    /// <summary>
    /// Bloom込みのScene表示をそのまま残すSlot名を取得または設定する。
    /// </summary>
    public List<string> RetainedSceneSlots { get; set; } = [];
    /// <summary>
    /// 表示色と参照先の欠落・不正値を拒否する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.NotNull(OverlayOffsetsPixels, $"{path}.overlayOffsetsPixels", "重ね合わせのオフセットを指定してください。");
        SettingsValidation.Require(OverlayOffsetsPixels.Length <= 8, $"{path}.overlayOffsetsPixels", "オフセットは0個から8個まで指定できます。");
        SettingsValidation.Require(OverlayOffsetsPixels.All(v => float.IsFinite(v)), $"{path}.overlayOffsetsPixels",
            "オフセットには有限値を指定してください。");
        SettingsValidation.Text(OverlayMaterial, $"{path}.overlayMaterial");
        SettingsValidation.NotNull(RetainedSceneSlots, $"{path}.retainedSceneSlots", "保持するシーンの枠を指定してください。");
        foreach (string slot in RetainedSceneSlots) {

            SettingsValidation.Text(slot, $"{path}.retainedSceneSlots");
            SettingsValidation.Require(!slot.Contains('\0'), $"{path}.retainedSceneSlots", "スロット名にNUL文字を含めることはできません。");

        }

        SettingsValidation.Require(Enum.IsDefined(OverlayLayer), $"{path}.overlayLayer", "定義済みの重ね合わせレイヤーを指定してください。");

    }

}
