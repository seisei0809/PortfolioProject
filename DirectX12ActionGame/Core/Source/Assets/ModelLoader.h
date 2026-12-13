#pragma once

#include "ModelTypes.h"

/// <summary>
/// Model設定のJSONとModelのFileを読み、描画に使う頂点・Material・骨・Animationへ変換する。
/// </summary>
class ModelLoader {
public:
	/// <summary>
	/// Model設定のJSONを読む。
	/// </summary>
	/// <param name="path">Model設定のJSONのPath</param>
	/// <returns>読み込んだModelの設定</returns>
	static ModelLoadSettings LoadModelConfig(const std::filesystem::path &path);

	/// <summary>
	/// 実行時に作るModelのSkinning・Morphの有無を読み込み設定へ反映する。頂点の形が変わるため、同じFileでも別のCacheのキーにする。
	/// </summary>
	/// <param name="settings">反映先の読み込み設定</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	static void ApplyRuntimeImportOptions(ModelLoadSettings &settings, bool useSkinning, bool useMorphTargets);
	/// <summary>
	/// Scene設定のJSONから、読み込むModelの一覧を作る。
	/// </summary>
	/// <param name="path">Scene設定のJSONのPath</param>
	/// <returns>Sceneに置くModelの設定の一覧</returns>
	static std::vector<ModelLoadSettings> LoadSceneConfig(const std::filesystem::path &path);
	/// <summary>
	/// Model設定に従ってModelのFileを読み、頂点・Material・骨・Animationを取り出す。
	/// </summary>
	/// <param name="settings">読み込むModelの設定</param>
	/// <returns>読み込んだ頂点・Material・骨・Animation</returns>
	static MeshData LoadModel(const ModelLoadSettings &settings);
	/// <summary>
	/// ModelのFileをAssimpで読み込み、使う形へ変換する。
	/// </summary>
	/// <param name="path">ModelのFileのPath</param>
	/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	/// <param name="sourceUnitScale">0なら頂点の範囲の中心を原点にして大きさを揃え、正の値なら原点を保ってこの倍率で単位を変換する</param>
	/// <returns>読み込んだ頂点・Material・骨・Animation</returns>
	static MeshData LoadModelFile(const std::filesystem::path &path,
	                              const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
	                              bool useSkinning, bool useMorphTargets, float sourceUnitScale = 0.0f);
	/// <summary>
	/// Fileを使わない組み込みのMesh（箱・Capsule）を作る。
	/// </summary>
	/// <param name="defaultModel">作る組み込みの形（箱・Capsule）</param>
	/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
	/// <returns>組み込みの形のMesh Data</returns>
	static MeshData LoadDefaultModel(DefaultModelType defaultModel,
	                                 const std::unordered_map<std::string, MaterialOverride> &materialOverrides);

};
