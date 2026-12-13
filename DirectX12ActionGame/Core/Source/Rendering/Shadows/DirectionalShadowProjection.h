#pragma once

#include "SceneTypes.h"

// 近景・中景・遠景の影を独立したTexture Sliceへ描く。
constexpr UINT DirectionalShadowCascadeCount = 3;
// 近景を基準解像度、中景を縦横1/2、遠景を縦横1/4の解像度で描く。
constexpr std::array<float, DirectionalShadowCascadeCount> DirectionalShadowResolutionScales{1.0f, 0.5f, 0.25f};

/// <summary>
/// Cameraに合わせる受信範囲と、Light側の投影設定を保持する。
/// </summary>
struct DirectionalShadowSettings {

	// Cameraから影を表示する奥行きを保持する。
	float viewDistance;
	// 正射影の最小幅・高さを保持する。
	float minimumSize;
	// 受信範囲より光源側へ含める遮蔽物の距離を保持する。
	float lightDistance;
	// Light CameraのNearを保持する。
	float nearZ;
	// Light Cameraの最小Farを保持する。
	float farZ;
	// Texel位置合わせに使う解像度を保持する。
	UINT mapSize;
	// 近景の終了距離を保持する。
	float nearSplit;
	// 中景の終了距離を保持する。
	float middleSplit;
	// 境界を次のCascadeへ補間する区間の割合を保持する。
	float blendFraction;

};

/// <summary>
/// b5へ渡す3段の投影と選択・比較・補間の定数を保持する。
/// </summary>
struct DirectionalShadowConstants {

	// HLSLへ転置したWorldからLight Clipへの行列を保持する。
	DirectX::XMFLOAT4X4 projections[DirectionalShadowCascadeCount]{};
	// xyzに各段の終了距離、wにCamera Nearを保持する。
	DirectX::XMFLOAT4 splits{};
	// xyzに各段の正規化深度の比較余裕を保持する。
	DirectX::XMFLOAT4 biases{};
	// xyzにCamera前方、wにCamera位置を差し引く内積を保持する。
	DirectX::XMFLOAT4 cameraDepth{};
	// xに境界補間割合、yに基準Texel幅、zwに中景・遠景の有効領域比率を保持する。
	DirectX::XMFLOAT4 options{};

};

/// <summary>
/// 同じFrameのカリング用行列とShader定数を保持する。
/// </summary>
struct DirectionalShadowFrame {

	// 転置前の各Cascadeの視点と投影を合成した行列を保持する。
	std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> projections{};
	// GPUへ1回転送する影定数を保持する。
	DirectionalShadowConstants constants{};

};

/// <summary>
/// Cameraの視錐台を囲み、光源方向を維持した影の行列を作る。
/// </summary>
class DirectionalShadowProjection final {
public:
	/// <summary>
	/// 重なる視錐台を安定した球で囲み、距離別の影の行列と定数を作る。
	/// </summary>
	/// <param name="camera">実際のCamera</param>
	/// <param name="lightDirection">光が進むWorld方向</param>
	/// <param name="aspect">実際の画面の横縦比</param>
	/// <param name="settings">描画距離と投影設定</param>
	/// <returns>カリング用行列とGPU定数</returns>
	static DirectionalShadowFrame Create(const Camera &camera, const DirectX::XMFLOAT3 &lightDirection, float aspect,
	                                     const DirectionalShadowSettings &settings);

};
