#pragma once

#include "ModelTypes.h"

/// <summary>
/// ModelLoaderが担当する入力を読み込み、Runtimeで使うDataへ変換する。
/// </summary>
class ModelLoader {
public:
	// Componentが指定した1つのModel設定JSONをNative設定へ変換する。
	/// <summary>
	/// Model設定のJSONを読む。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み込んだModel Configを返す。</returns>
	static ModelLoadSettings LoadModelConfig(const std::filesystem::path &path);

	// C# Renderer Componentの設定をModel Variant Keyへ反映する。
	// Skinning/Morphの有無で頂点処理が変わるため、同じFBXでも別Cacheとして扱う。
	/// <summary>
	/// 実行時に作るModelの指定を、読み込み設定へ反映する。
	/// </summary>
	/// <param name="settings">ApplyRuntimeImportOptionsへ適用する設定Data</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	static void ApplyRuntimeImportOptions(ModelLoadSettings &settings, bool useSkinning, bool useMorphTargets);
	/// <summary>
	/// Scene設定のJSONから、読み込むModelの一覧を作る。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み込んだScene Configを返す。</returns>
	static std::vector<ModelLoadSettings> LoadSceneConfig(const std::filesystem::path &path);
	/// <summary>
	/// Model設定に従ってModelのFileを読み、頂点・Material・骨・Animationを取り出す。
	/// </summary>
	/// <param name="settings">LoadModelへ適用する設定Data</param>
	/// <returns>読み込んだModelを返す。</returns>
	static MeshData LoadModel(const ModelLoadSettings &settings);
	/// <summary>
	/// ModelのFileをAssimpで読み込み、使う形へ変換する。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
	/// <param name="sourceUnitScale">0は従来の正規化、正値は原点保持の単位変換</param>
	static MeshData LoadModelFile(const std::filesystem::path &path,
	                              const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
	                              bool useSkinning, bool useMorphTargets, float sourceUnitScale = 0.0f);
	/// <summary>
	/// Fileを使わない組み込みのMesh（箱・Capsule）を作る。
	/// </summary>
	/// <param name="defaultModel">Fallbackまたは既定Model定義</param>
	/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
	/// <returns>読み込んだDefault Modelを返す。</returns>
	static MeshData LoadDefaultModel(DefaultModelType defaultModel,
	                                 const std::unordered_map<std::string, MaterialOverride> &materialOverrides);

};
