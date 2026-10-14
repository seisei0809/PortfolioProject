#pragma once

#include <Core/CoreAPI.h>

#include "GameTypes.h"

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
	/// Lightを生成する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void CreateLight(std::uint64_t lightId, const CoreLightData& lightData);
		/// <summary>
		/// Light Dataを設定する。
		/// </summary>
		/// <param name="lightId">対象LightのRuntime ID</param>
		/// <param name="lightData">Lightへ適用する描画Data</param>
		void SetLightData(std::uint64_t lightId, const CoreLightData& lightData);
		/// <summary>
		/// Light Enabledを設定する。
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
	void FillSceneConstants(
		SceneConstantBuffer& constantBuffer,
		const DirectX::XMFLOAT3& cameraPosition) const;
	/// <summary>
	/// Directional Light Directionを取得する。
	/// </summary>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT3 GetDirectionalLightDirection() const;

private:
	/// <summary>
	/// RuntimeLightで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimeLight {

		// Idを保持する。
		std::uint64_t id = 0;
		// Lightを保持する。
			Light light;
			// Scene照明へ反映する場合はtrue。
			bool enabled = true;

	};
	/// <summary>
	/// Light Dataを変換する。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>変換したLight Dataを返す。</returns>
	static Light ConvertLightData(const CoreLightData& lightData);
	/// <summary>
	/// Light Countを検証する。
	/// </summary>
	/// <param name="replacingLightId">操作対象replacingLightのRuntime ID</param>
	/// <param name="type">生成または変換対象の種別</param>
	void ValidateLightCount(std::uint64_t replacingLightId, LightType type) const;
	/// <summary>
	/// Lightを検索する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <returns>検索したLightを返す。</returns>
	RuntimeLight& FindLight(std::uint64_t lightId);
	/// <summary>
	/// Directional Lightを検索する。
	/// </summary>
	/// <returns>検索したDirectional Lightを返す。</returns>
	const RuntimeLight* FindDirectionalLight() const;

	// Lightsを保持する。
	std::vector<RuntimeLight> m_lights;

};
