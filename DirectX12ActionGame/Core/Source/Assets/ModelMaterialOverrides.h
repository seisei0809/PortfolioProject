#pragma once

#include "ModelTypes.h"

// Model設定のJSONでMaterialの一部だけを上書きする指定を読み、Materialへ適用する。
namespace ModelMaterialOverrides {

/// <summary>
/// Model設定に書かれたPathを、Model設定のフォルダーからの位置へ直す。
/// </summary>
/// <param name="modelDirectory">Model設定のフォルダー</param>
/// <param name="configuredPath">設定に書かれたPath</param>
/// <returns>Pack内で読むPath</returns>
std::filesystem::path ResolveModelRelativePath(const std::filesystem::path &modelDirectory,
                                               const std::filesystem::path &configuredPath);
/// <summary>
/// 1つのSlotのMaterialの上書きをJSONから読む。書かれた項目だけを持つ。
/// </summary>
/// <param name="modelDirectory">TextureのPathの基準のフォルダー</param>
/// <param name="json">上書きのJSON</param>
/// <returns>読み込んだ上書き</returns>
MaterialOverride ReadMaterialOverride(const std::filesystem::path &modelDirectory, const nlohmann::json &json);
/// <summary>
/// 上書きで指定された項目だけをMaterialへ書き込む。
/// </summary>
/// <param name="materialOverride">適用する上書き</param>
/// <param name="material">上書きを適用するMaterial</param>
void ApplyMaterialOverride(const MaterialOverride &materialOverride, Material &material);
/// <summary>
/// Model設定でdefaultと名付けた上書きを、組み込みの形のMaterialへ適用する。
/// </summary>
/// <param name="material">上書きを適用するMaterial</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
void ApplyDefaultMaterialOverrides(Material &material,
                                   const std::unordered_map<std::string, MaterialOverride> &materialOverrides);

} // namespace ModelMaterialOverrides
