#pragma once

#include "DirectionalShadowProjection.h"

/// <summary>
/// 距離別の影Textureと各Sliceの深度Viewを所有する。
/// </summary>
class CascadedShadowMap final {
public:
	/// <summary>
	/// 3 Sliceと共有Heap内の配列SRVを起動時に生成する。
	/// </summary>
	/// <param name="device">生成用Device</param>
	/// <param name="size">各Sliceの縦横解像度</param>
	/// <param name="srv">予約したSRV位置</param>
	void Initialize(ID3D12Device* device, UINT size, D3D12_CPU_DESCRIPTOR_HANDLE srv);
	/// <summary>
	/// 配列全体を深度書き込みへ遷移する。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	void Begin(ID3D12GraphicsCommandList* commands);
	/// <summary>
	/// 指定段の深度を消去し、描画先とShaderの段番号を設定する。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	/// <param name="cascade">0から2の距離段</param>
	void Select(ID3D12GraphicsCommandList* commands, UINT cascade);
	/// <summary>
	/// 配列全体をPixel Shaderから読む状態へ戻す。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	void End(ID3D12GraphicsCommandList* commands);

private:
	/// <summary>
	/// 全SliceのResource Stateをまとめて変更する。
	/// </summary>
	/// <param name="commands">記録先</param>
	/// <param name="before">変更前State</param>
	/// <param name="after">変更後State</param>
	void Transition(ID3D12GraphicsCommandList* commands, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after);

	// 全段を格納するR32深度Texture配列を保持する。
	Microsoft::WRL::ComPtr<ID3D12Resource> m_texture;
	// 各段を個別に描くためのDSV Heapを保持する。
	Microsoft::WRL::ComPtr<ID3D12DescriptorHeap> m_depthViews;
	// 各段の深度Viewを保持する。
	std::array<D3D12_CPU_DESCRIPTOR_HANDLE, DirectionalShadowCascadeCount> m_handles{};
	// 段ごとの有効描画領域を保持する。
	std::array<D3D12_VIEWPORT, DirectionalShadowCascadeCount> m_viewports{};
	// 段ごとのViewportと同じScissorを保持する。
	std::array<D3D12_RECT, DirectionalShadowCascadeCount> m_scissors{};

};
