#pragma once

#include <Core/CoreAPI.h>
#include "SceneTypes.h"

class PipelineStateManager;

/// <summary>
/// 環境設定の検証、Skybox/FogのPSOと画面定数を管理する。
/// </summary>
class EnvironmentRenderer final {
public:
	/// <summary>
	/// Resourceを変更する前に環境設定の数値を検証する。
	/// </summary>
	/// <param name="settings">検証する環境設定</param>
	static void Validate(const CoreEnvironmentData &settings);
	/// <summary>
	/// 検証済み設定を複写し、必要なPSOを初回だけ準備する。
	/// </summary>
	/// <param name="settings">Cameraと独立した環境設定</param>
	/// <param name="pipelines">共有Root Signatureを持つ生成担当</param>
	void Configure(const CoreEnvironmentData &settings, PipelineStateManager &pipelines);
	/// <summary>
	/// Cameraの向きと画角からSkyboxの視線を復元する定数を作る。
	/// </summary>
	/// <param name="camera">現在のCamera</param>
	/// <param name="aspect">描画先の横縦比</param>
	/// <returns>Fullscreen用Material CBVと同じ配置の定数</returns>
	MaterialConstants SkyConstants(const Camera &camera, float aspect) const;
	/// <summary>
	/// 非線形Depthから距離を復元するFog定数を作る。
	/// </summary>
	/// <param name="camera">現在のCamera</param>
	/// <param name="aspect">描画先の横縦比</param>
	/// <returns>Fullscreen用定数</returns>
	MaterialConstants FogConstants(const Camera &camera, float aspect) const;
	/// <summary>
	/// 所有するSkybox PSOを参照する。
	/// </summary>
	/// <returns>Skybox用PSO</returns>
	ID3D12PipelineState *SkyPipeline() const;
	/// <summary>
	/// 所有するFog PSOを参照する。
	/// </summary>
	/// <returns>Fog用PSO</returns>
	ID3D12PipelineState *FogPipeline() const;
	/// <summary>
	/// 距離Fogの有効状態を返す。
	/// </summary>
	/// <returns>Fogを描画する場合true</returns>
	bool FogEnabled() const;

private:
	// Pointerを保持しない環境設定を保持する。
	CoreEnvironmentData m_settings{};
	// HDR SceneColorへ描くSkybox PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_skyPipeline;
	// HDR SceneColorへ描くFog PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_fogPipeline;

};
