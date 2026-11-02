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
	void Initialize(ID3D12Device *device, UINT size, D3D12_CPU_DESCRIPTOR_HANDLE srv);
	/// <summary>
	/// 静止影の深度を複写、または空の深度から当Frameの描画を始める。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	/// <param name="useStaticCache">再利用する静止影の上へ動く影を重ねるか</param>
	void Begin(ID3D12GraphicsCommandList *commands, bool useStaticCache = false);
	/// <summary>
	/// 指定段の描画先とShaderの段番号を設定し、Cacheを使わない場合だけ消去する。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	/// <param name="cascade">0から2の距離段</param>
	void Select(ID3D12GraphicsCommandList *commands, UINT cascade);
	/// <summary>
	/// 配列全体をPixel Shaderから読む状態へ戻す。
	/// </summary>
	/// <param name="commands">現在FrameのCommand List</param>
	void End(ID3D12GraphicsCommandList *commands);
	/// <summary>
	/// 直前Frameと共通の投影がある場合だけ静止影の分離を選ぶ。
	/// </summary>
	/// <param name="projections">当Frameの各段の投影行列</param>
	/// <returns>少なくとも1段が直前Frameと同じならtrue</returns>
	bool CanCacheStatic(const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &projections);
	/// <summary>
	/// 投影行列と影を落とす固定配置の描画条件が変わった段を返す。
	/// </summary>
	/// <param name="projections">当Frameの各段の投影行列</param>
	/// <param name="casters">固定配置のMesh・Buffer・切り抜き条件を表す比較用Data</param>
	/// <returns>描き直す段だけtrue</returns>
	std::array<bool, DirectionalShadowCascadeCount> StaticUpdates(
	    const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &projections,
	    const std::vector<std::uint8_t> &casters);
	/// <summary>
	/// Geometryの再構築で古い静止影を無効にする。
	/// </summary>
	void InvalidateStatic();
	/// <summary>
	/// 静止影の更新対象を深度書き込みへ移す。
	/// </summary>
	/// <param name="commands">記録先Command List</param>
	void BeginStaticUpdate(ID3D12GraphicsCommandList *commands);
	/// <summary>
	/// 更新する段の静止深度だけを消去して描画先へ設定する。
	/// </summary>
	/// <param name="commands">記録先Command List</param>
	/// <param name="cascade">描き直す段</param>
	void SelectStatic(ID3D12GraphicsCommandList *commands, UINT cascade);
	/// <summary>
	/// 更新した静止影を次の深度複写へ使える状態に戻す。
	/// </summary>
	/// <param name="commands">記録先Command List</param>
	void EndStaticUpdate(ID3D12GraphicsCommandList *commands);

private:
	/// <summary>
	/// 指定の深度Viewと段番号をCommandへ揃える。
	/// </summary>
	/// <param name="commands">記録先</param>
	/// <param name="cascade">描画する段</param>
	/// <param name="handle">深度の書き込み先</param>
	/// <param name="clear">元の深度を消去するか</param>
	void SelectTarget(ID3D12GraphicsCommandList *commands, UINT cascade, D3D12_CPU_DESCRIPTOR_HANDLE handle,
	                  bool clear);
	/// <summary>
	/// 全SliceのResource Stateをまとめて変更する。
	/// </summary>
	/// <param name="commands">記録先</param>
	/// <param name="resource">静止影または合成先のResource</param>
	/// <param name="before">変更前State</param>
	/// <param name="after">変更後State</param>
	void Transition(ID3D12GraphicsCommandList *commands, ID3D12Resource *resource, D3D12_RESOURCE_STATES before,
	                D3D12_RESOURCE_STATES after);

	// 全段を格納するR32深度Texture配列を保持する。
	Microsoft::WRL::ComPtr<ID3D12Resource> m_texture;
	// 固定配置だけの影を同じ解像度・深度形式で保持する。
	Microsoft::WRL::ComPtr<ID3D12Resource> m_staticTexture;
	// 各段を個別に描くためのDSV Heapを保持する。
	Microsoft::WRL::ComPtr<ID3D12DescriptorHeap> m_depthViews;
	// 各段の深度Viewを保持する。
	std::array<D3D12_CPU_DESCRIPTOR_HANDLE, DirectionalShadowCascadeCount> m_handles{};
	// 静止影の段別の書き込み先を保持する。
	std::array<D3D12_CPU_DESCRIPTOR_HANDLE, DirectionalShadowCascadeCount> m_staticHandles{};
	// 静止影を分離しなかったFrameも含め、直前に観測した投影を保持する。
	std::array<DirectX::XMFLOAT4X4, DirectionalShadowCascadeCount> m_previousProjections{};
	// 再構築直後に未観測の投影を比較へ使わないための状態を保持する。
	bool m_previousProjectionValid = false;
	// 最後に静止影へ使った投影行列を保持する。
	std::array<DirectX::XMFLOAT4X4, DirectionalShadowCascadeCount> m_staticProjections{};
	// 初回生成・再構築後の未生成の段を識別する。
	std::array<bool, DirectionalShadowCascadeCount> m_staticValid{};
	// 固定配置と影の切り抜き条件の直前値を保持する。
	std::vector<std::uint8_t> m_staticCasters;
	// 当Frameの動く影が静止影の複写を使うかを保持する。
	bool m_usingStaticCache = false;
	// 段ごとの有効描画領域を保持する。
	std::array<D3D12_VIEWPORT, DirectionalShadowCascadeCount> m_viewports{};
	// 段ごとのViewportと同じScissorを保持する。
	std::array<D3D12_RECT, DirectionalShadowCascadeCount> m_scissors{};

};
