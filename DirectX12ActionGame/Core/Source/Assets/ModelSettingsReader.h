#pragma once

#include "ModelTypes.h"

// Model設定・Scene設定のJSONを、読み込み設定（ModelLoadSettings）へ変換する。
namespace ModelSettingsReader {

/// <summary>
/// 1つのModelの設定のJSONを読む。configで別のModel設定を参照していれば、それを土台に上書きする。
/// </summary>
/// <param name="modelJson">Modelの設定のJSON</param>
/// <param name="configDirectory">Pathの基準のFolder</param>
/// <returns>読み込んだModelの設定</returns>
ModelLoadSettings ReadModelLoadSettings(const nlohmann::json &modelJson, const std::filesystem::path &configDirectory);
/// <summary>
/// Scene設定の1件を読み、一覧へ追加する。配置の一覧を持つ指定なら、配置の数だけ追加する。
/// </summary>
/// <param name="settings">追加先のModel設定の一覧</param>
/// <param name="modelJson">Scene設定の1件のJSON</param>
/// <param name="configDirectory">Pathの基準のFolder</param>
void AppendModelLoadSettings(std::vector<ModelLoadSettings> &settings, const nlohmann::json &modelJson,
                             const std::filesystem::path &configDirectory);

} // namespace ModelSettingsReader
