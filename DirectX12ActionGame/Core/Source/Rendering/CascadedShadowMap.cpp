#include "pch.h"
#include "CascadedShadowMap.h"
#include "CoreUtilities.h"

/// <summary>
/// 描画用の単一Slice DSVと参照用の配列SRVを同じResourceへ作る。
/// </summary>
/// <param name="device">DirectX12 Device</param>
/// <param name="size">各段の解像度</param>
/// <param name="srv">共有Shader Visible Heapの予約Slot</param>
void CascadedShadowMap::Initialize(ID3D12Device *device, UINT size, D3D12_CPU_DESCRIPTOR_HANDLE srv) {

	D3D12_HEAP_PROPERTIES heap{};
	heap.Type = D3D12_HEAP_TYPE_DEFAULT;
	D3D12_RESOURCE_DESC texture{};
	texture.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	texture.Width = size;
	texture.Height = size;
	texture.DepthOrArraySize = DirectionalShadowCascadeCount;
	texture.MipLevels = 1;
	texture.Format = DXGI_FORMAT_R32_TYPELESS;
	texture.SampleDesc.Count = 1;
	texture.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;
	D3D12_CLEAR_VALUE clear{};
	clear.Format = DXGI_FORMAT_D32_FLOAT;
	clear.DepthStencil.Depth = 1;
	CoreUtilities::CheckHResult(device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &texture,
	                                                            D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, &clear,
	                                                            IID_PPV_ARGS(&m_texture)),
	                            "Create cascaded shadow texture");
	// 固定配置だけの深度を保持し、合成先へ精度を変えずに複写する。
	CoreUtilities::CheckHResult(device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &texture,
	                                                            D3D12_RESOURCE_STATE_COPY_SOURCE, &clear,
	                                                            IID_PPV_ARGS(&m_staticTexture)),
	                            "Create static shadow texture");
	InvalidateStatic();
	m_staticCasters.clear();
	D3D12_DESCRIPTOR_HEAP_DESC views{};
	views.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
	views.NumDescriptors = DirectionalShadowCascadeCount * 2;
	CoreUtilities::CheckHResult(device->CreateDescriptorHeap(&views, IID_PPV_ARGS(&m_depthViews)),
	                            "Create cascade DSV heap");
	const UINT stride = device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);
	for (UINT cascade = 0; cascade < DirectionalShadowCascadeCount; ++cascade) {

		D3D12_DEPTH_STENCIL_VIEW_DESC depth{};
		depth.Format = DXGI_FORMAT_D32_FLOAT;
		depth.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2DARRAY;
		depth.Texture2DArray.FirstArraySlice = cascade;
		depth.Texture2DArray.ArraySize = 1;
		m_handles[cascade] = m_depthViews->GetCPUDescriptorHandleForHeapStart();
		m_handles[cascade].ptr += static_cast<SIZE_T>(cascade) * stride;
		device->CreateDepthStencilView(m_texture.Get(), &depth, m_handles[cascade]);
		m_staticHandles[cascade] = m_handles[cascade];
		m_staticHandles[cascade].ptr += static_cast<SIZE_T>(DirectionalShadowCascadeCount) * stride;
		device->CreateDepthStencilView(m_staticTexture.Get(), &depth, m_staticHandles[cascade]);
		// 配列の寸法は共有し、中・遠景は左上の小さい領域だけへ描く。
		const UINT resolution = static_cast<UINT>(size * DirectionalShadowResolutionScales[cascade]);
		m_viewports[cascade] = {0, 0, static_cast<float>(resolution), static_cast<float>(resolution), 0, 1};
		m_scissors[cascade] = {0, 0, static_cast<LONG>(resolution), static_cast<LONG>(resolution)};

	}
	D3D12_SHADER_RESOURCE_VIEW_DESC read{};
	read.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	read.Format = DXGI_FORMAT_R32_FLOAT;
	read.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2DARRAY;
	read.Texture2DArray.MipLevels = 1;
	read.Texture2DArray.ArraySize = DirectionalShadowCascadeCount;
	device->CreateShaderResourceView(m_texture.Get(), &read, srv);

}

/// <summary>
/// 静止深度の複写、または空の深度から通常の影描画を始める。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
/// <param name="useStaticCache">静止影の深度を複写して使うか</param>
void CascadedShadowMap::Begin(ID3D12GraphicsCommandList *commands, bool useStaticCache) {

	m_usingStaticCache = useStaticCache;
	if (useStaticCache) {

		Transition(commands, m_texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		           D3D12_RESOURCE_STATE_COPY_DEST);
		commands->CopyResource(m_texture.Get(), m_staticTexture.Get());
		Transition(commands, m_texture.Get(), D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_DEPTH_WRITE);

	} else {

		Transition(commands, m_texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		           D3D12_RESOURCE_STATE_DEPTH_WRITE);

	}

}

/// <summary>
/// 深度描画先と投影行列のIndexを同じ段へ揃える。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
/// <param name="cascade">描画する段</param>
void CascadedShadowMap::Select(ID3D12GraphicsCommandList *commands, UINT cascade) {

	SelectTarget(commands, cascade, m_handles.at(cascade), !m_usingStaticCache);

}

/// <summary>
/// 全段の描画終了後に通常描画から参照できる状態へ戻す。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
void CascadedShadowMap::End(ID3D12GraphicsCommandList *commands) {

	Transition(commands, m_texture.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// 個別Sliceの間にはBarrierを増やさず、配列全体だけを切り替える。
/// </summary>
/// <param name="commands">記録先</param>
/// <param name="resource">静止影または合成先のResource</param>
/// <param name="before">変更前State</param>
/// <param name="after">変更後State</param>
void CascadedShadowMap::Transition(ID3D12GraphicsCommandList *commands, ID3D12Resource *resource,
                                   D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after) {

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = resource;
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = before;
	barrier.Transition.StateAfter = after;
	commands->ResourceBarrier(1, &barrier);

}

/// <summary>
/// 全段が毎Frame変わる移動中は通常描画へ戻し、余分な深度複写を避ける。
/// </summary>
/// <param name="projections">当Frameの各段の投影行列</param>
/// <returns>直前Frameと同じ投影が1段以上あればtrue</returns>
bool CascadedShadowMap::CanCacheStatic(
    const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &projections) {

	bool unchanged = false;
	for (UINT cascade = 0; cascade < DirectionalShadowCascadeCount; ++cascade) {

		DirectX::XMFLOAT4X4 projection{};
		DirectX::XMStoreFloat4x4(&projection, projections[cascade]);
		unchanged |= m_previousProjectionValid &&
		             std::memcmp(&projection, &m_previousProjections[cascade], sizeof(projection)) == 0;
		m_previousProjections[cascade] = projection;

	}
	m_previousProjectionValid = true;
	return unchanged;

}

/// <summary>
/// 投影と固定Casterの条件を前回値と正確に比較し、変更した段だけを更新対象にする。
/// </summary>
/// <param name="projections">当Frameの投影</param>
/// <param name="casters">固定配置の描画条件</param>
/// <returns>描き直す段</returns>
std::array<bool, DirectionalShadowCascadeCount> CascadedShadowMap::StaticUpdates(
    const std::array<DirectX::XMMATRIX, DirectionalShadowCascadeCount> &projections,
    const std::vector<std::uint8_t> &casters) {

	const bool changedCasters = casters != m_staticCasters;
	m_staticCasters = casters;
	std::array<bool, DirectionalShadowCascadeCount> updates{};
	for (UINT cascade = 0; cascade < DirectionalShadowCascadeCount; ++cascade) {

		DirectX::XMFLOAT4X4 projection{};
		DirectX::XMStoreFloat4x4(&projection, projections[cascade]);
		updates[cascade] = !m_staticValid[cascade] || changedCasters ||
		                   std::memcmp(&projection, &m_staticProjections[cascade], sizeof(projection)) != 0;
		m_staticProjections[cascade] = projection;
		m_staticValid[cascade] = true;

	}
	return updates;

}

/// <summary>
/// Resource再構築後に前回の静止深度を再利用しないようにする。
/// </summary>
void CascadedShadowMap::InvalidateStatic() {

	m_staticValid.fill(false);
	m_previousProjectionValid = false;

}

/// <summary>
/// 静止深度配列を更新可能にする。更新しないSliceの内容は維持する。
/// </summary>
/// <param name="commands">記録先</param>
void CascadedShadowMap::BeginStaticUpdate(ID3D12GraphicsCommandList *commands) {

	Transition(commands, m_staticTexture.Get(), D3D12_RESOURCE_STATE_COPY_SOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);

}

/// <summary>
/// 更新対象の段だけを初期化して固定配置の描画先へ選ぶ。
/// </summary>
/// <param name="commands">記録先</param>
/// <param name="cascade">更新する段</param>
void CascadedShadowMap::SelectStatic(ID3D12GraphicsCommandList *commands, UINT cascade) {

	SelectTarget(commands, cascade, m_staticHandles.at(cascade), true);

}

/// <summary>
/// 更新後の静止深度を次Frameでも複写できる状態へ戻す。
/// </summary>
/// <param name="commands">記録先</param>
void CascadedShadowMap::EndStaticUpdate(ID3D12GraphicsCommandList *commands) {

	Transition(commands, m_staticTexture.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_COPY_SOURCE);

}

/// <summary>
/// 通常影と静止影へ同じViewport・段番号を設定する。
/// </summary>
/// <param name="commands">記録先</param>
/// <param name="cascade">描画する段</param>
/// <param name="handle">深度の書き込み先</param>
/// <param name="clear">深度を消去するか</param>
void CascadedShadowMap::SelectTarget(ID3D12GraphicsCommandList *commands, UINT cascade,
                                     D3D12_CPU_DESCRIPTOR_HANDLE handle, bool clear) {

	commands->RSSetViewports(1, &m_viewports.at(cascade));
	commands->RSSetScissorRects(1, &m_scissors.at(cascade));
	commands->OMSetRenderTargets(0, nullptr, FALSE, &handle);
	if (clear) {

		commands->ClearDepthStencilView(handle, D3D12_CLEAR_FLAG_DEPTH, 1, 0, 0, nullptr);

	}
	commands->SetGraphicsRoot32BitConstant(13, cascade, 0);

}
