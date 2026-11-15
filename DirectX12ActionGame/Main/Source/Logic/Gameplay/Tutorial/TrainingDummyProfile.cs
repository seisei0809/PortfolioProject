using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習相手のJSON Asset。HUDの名前・行動名と、共通のCharacter設定の参照を持つ。周期攻撃の値はSceneのPeriodicAreaAttackに置く。
/// </summary>
public sealed class TrainingDummyProfile {

    /// <summary>
    /// HUDに表示する名前を取得または設定する。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// 確認用の表示に出す行動名を取得または設定する。
    /// </summary>
    public string StateName { get; set; } = string.Empty;
    /// <summary>
    /// 共通の調整値（陣営、HP、重力、Colliderの高さなど）を取得または設定する。
    /// </summary>
    public CharacterSettings Character { get; set; } = new();

    /// <summary>
    /// Pack内PathのProfileを読み込み、名前を検証する。共通設定の値はCharacterの読込側が検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのProfile</returns>
    public static TrainingDummyProfile Load(AssetManager assets, string logicalPath) {

        TrainingDummyProfile profile = DataSerializer.Load<TrainingDummyProfile>(assets, logicalPath);
        SettingsValidation.Text(profile.DisplayName, $"{logicalPath}.displayName");
        SettingsValidation.Text(profile.StateName, $"{logicalPath}.stateName");
        SettingsValidation.NotNull(profile.Character, $"{logicalPath}.character", "キャラクターを指定してください。");
        return profile;

    }

}
