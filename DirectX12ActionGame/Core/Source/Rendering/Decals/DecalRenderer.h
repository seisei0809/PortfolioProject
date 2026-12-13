#pragma once

#include "SceneTypes.h"
#include "Transform.h"

class PipelineStateManager;

/// <summary>
/// 深度から復元した表面を投影箱へ写す描画定数を保持する。
/// </summary>
struct DecalConstants {

	// Clip座標からWorld座標へ戻す行列を保持する。
	DirectX::XMFLOAT4X4 inverseViewProjection;
	// Worldから投影箱の正規化座標へ戻す3行を保持する。
	DirectX::XMFLOAT4 projector[3];
	// Textureへ掛ける色と不透明度を保持する。
	DirectX::XMFLOAT4 color;
	// 受け面と投影方向の内積の下限を保持する。
	float normalThreshold;
	// 画像全体または角度による切り出しを識別する種類を保持する。
	UINT shape;
	// 後描画でレイヤーの深度と比べ、レイヤーの外の面（後から描いた人物など）を除外するかを保持する。
	UINT useLayerDepth = 0;
	// Custom ShaderへMaterialと独立して渡す個別不透明度を保持する。
	float opacity = 1;
	// 半開き角・方向のcosとsin・未使用領域を保持する。
	DirectX::XMFLOAT4 sector;

};

/// <summary>
/// デカールの検証、投影定数、描画範囲と共有PSOを管理する。
/// </summary>
class DecalRenderer final {
public:
	/// <summary>
	/// 最初の使用前に透明・加算のPSOを用意する。
	/// </summary>
	/// <param name="pipelines">共有Root Signatureの生成担当</param>
	void Prepare(PipelineStateManager &pipelines);
	/// <summary>
	/// 投影箱の全数値を検証する。
	/// </summary>
	/// <param name="decal">検証対象</param>
	static void Validate(const DecalDrawData &decal);
	/// <summary>
	/// 検証済み一覧を複写し、前Frameの一覧を置き換える。
	/// </summary>
	/// <param name="decals">描画順に並ぶデカール</param>
	void Set(const std::vector<DecalDrawData> &decals);
	/// <summary>
	/// 破棄するMaterialの参照を一覧から外す。
	/// </summary>
	/// <param name="materialId">破棄対象のID</param>
	void RemoveMaterial(std::uint64_t materialId);
	/// <summary>
	/// 現在の描画一覧を参照する。
	/// </summary>
	/// <returns>所有している一覧</returns>
	const std::vector<DecalDrawData> &Items() const;
	/// <summary>
	/// 投影行列とMaterial色を描画定数へ変換する。
	/// </summary>
	/// <param name="decal">投影箱</param>
	/// <param name="viewProjection">現在のCamera行列</param>
	/// <param name="material">共有Material</param>
	/// <returns>Frame中固定する定数</returns>
	DecalConstants Constants(const DecalDrawData &decal, const DirectX::XMMATRIX &viewProjection,
	                         const Material &material) const;
	/// <summary>
	/// 投影箱の8頂点から画面上の描画範囲を求める。
	/// </summary>
	/// <param name="decal">投影箱</param>
	/// <param name="viewProjection">Camera行列</param>
	/// <param name="viewport">描画先</param>
	/// <returns>画面内へ制限した矩形</returns>
	D3D12_RECT Scissor(const DecalDrawData &decal, const DirectX::XMMATRIX &viewProjection,
	                   const D3D12_VIEWPORT &viewport) const;
	/// <summary>
	/// 合成方法に対応する準備済みPSOを返す。
	/// </summary>
	/// <param name="blendMode">透明または加算</param>
	/// <param name="hdrTarget">場面のHDRの描画先か、画面のLDRの描画先か</param>
	/// <returns>共有PSO</returns>
	ID3D12PipelineState *Pipeline(BlendMode blendMode, bool hdrTarget = true) const;

private:
	/// <summary>
	/// 単位箱をWorld座標へ置く行列を作る。
	/// </summary>
	/// <param name="transform">箱の姿勢。Nativeの回転はラジアン</param>
	/// <returns>World行列</returns>
	static DirectX::XMMATRIX World(const Transform &transform);

	// 現在表示する投影箱を保持する。
	std::vector<DecalDrawData> m_items;
	// 透明合成のHDR PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_alphaPipeline;
	// 加算合成のHDR PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_additivePipeline;
	// 画面（LDR）へ描く透明合成のPSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_alphaLdrPipeline;
	// 画面（LDR）へ描く加算合成のPSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_additiveLdrPipeline;

};
