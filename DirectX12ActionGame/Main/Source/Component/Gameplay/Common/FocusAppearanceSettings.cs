using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Actorの役割ごとの本体復元・Slot保護・演出コピーを定義する。
/// </summary>
public sealed class FocusAppearanceSettings : IValidatable {

    /// <summary>
    /// 演出コピーの横ずれ量を画面Pixel単位で取得または設定する。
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

        SettingsValidation.NotNull(OverlayOffsetsPixels, $"{path}.overlayOffsetsPixels", "overlay offsets required");
        SettingsValidation.Require(OverlayOffsetsPixels.Length is >= 1 and <= 8, $"{path}.overlayOffsetsPixels", "one to eight offsets required");
        SettingsValidation.Require(OverlayOffsetsPixels.All(v => float.IsFinite(v)), $"{path}.overlayOffsetsPixels", "finite offsets required");
        SettingsValidation.Text(OverlayMaterial, $"{path}.overlayMaterial");
        SettingsValidation.NotNull(RetainedSceneSlots, $"{path}.retainedSceneSlots", "retained scene slots required");
        foreach (string slot in RetainedSceneSlots) {

            SettingsValidation.Text(slot, $"{path}.retainedSceneSlots");
            SettingsValidation.Require(!slot.Contains('\0'), $"{path}.retainedSceneSlots", "slot name must not contain NUL");

        }

        SettingsValidation.Require(Enum.IsDefined(OverlayLayer), $"{path}.overlayLayer", "defined overlay layer required");

    }

}
