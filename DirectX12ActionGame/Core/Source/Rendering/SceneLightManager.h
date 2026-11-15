#pragma once

#include <Core/CoreAPI.h>

#include "SceneTypes.h"

/// <summary>
/// SceneLightManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class SceneLightManager {
public:
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	void Initialize();
	/// <summary>
	/// Lightを作り、実行時IDを返す。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void CreateLight(std::uint64_t lightId, const CoreLightData &lightData);
	/// <summary>
	/// Lightの色・強さ・向き・範囲を変える。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void SetLightData(std::uint64_t lightId, const CoreLightData &lightData);
	/// <summary>
	/// Lightを点けるか消すかを切り替える。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetLightEnabled(std::uint64_t lightId, bool enabled);
	/// <summary>
	/// Lightを破棄する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	void DestroyLight(std::uint64_t lightId);
	/// <summary>
	/// 有効なDirectional / Point / Spot LightをShader用Scene Constantへ詰める。
	/// </summary>
	/// <param name="constantBuffer">GPUへBindするConstant Buffer Resource</param>
	/// <param name="cameraPosition">World SpaceのCamera Position</param>
	void FillSceneConstants(SceneConstantBuffer &constantBuffer, const DirectX::XMFLOAT3 &cameraPosition) const;
	/// <summary>
	/// 点いている平行光の向きを返す。
	/// </summary>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT3 GetDirectionalLightDirection() const;

private:
	/// <summary>
	/// RuntimeLightで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimeLight {

		// C APIへ返した実行時ID。
		std::uint64_t id = 0;
		// 光源の値。
		Light light;
		// Scene照明へ反映する場合はtrue。
		bool enabled = true;

	};
	/// <summary>
	/// Light Dataを変換する。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>変換したLight Dataを返す。</returns>
	static Light ConvertLightData(const CoreLightData &lightData);
	/// <summary>
	/// 点いているLightの数が、平行光とPoint / Spot Lightの上限を超えないかを調べる。
	/// </summary>
	/// <param name="replacingLightId">設定を差し替えるLightの実行時ID。数に含めない。新しく作る時は0</param>
	/// <param name="type">生成または変換対象の種別</param>
	void ValidateLightCount(std::uint64_t replacingLightId, LightType type) const;
	/// <summary>
	/// Lightを検索する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <returns>検索したLightを返す。</returns>
	RuntimeLight &FindLight(std::uint64_t lightId);
	/// <summary>
	/// Directional Lightを検索する。
	/// </summary>
	/// <returns>検索したDirectional Lightを返す。</returns>
	const RuntimeLight *FindDirectionalLight() const;

	// C APIから作った光源。
	std::vector<RuntimeLight> m_lights;

};
