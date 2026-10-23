#include "pch.h"
#include "CascadedShadowMap.h"
#include "CoreUtilities.h"

/// <summary>
/// 描画用の単一Slice DSVと参照用の配列SRVを同じResourceへ作る。
/// </summary>
/// <param name="device">DirectX12 Device</param>
/// <param name="size">各段の解像度</param>
/// <param name="srv">共有Shader Visible Heapの予約Slot</param>
void CascadedShadowMap::Initialize(ID3D12Device* device, UINT size, D3D12_CPU_DESCRIPTOR_HANDLE srv) {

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
		D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, &clear, IID_PPV_ARGS(&m_texture)), "Create cascaded shadow texture");
	D3D12_DESCRIPTOR_HEAP_DESC views{};
	views.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
	views.NumDescriptors = DirectionalShadowCascadeCount;
	CoreUtilities::CheckHResult(device->CreateDescriptorHeap(&views, IID_PPV_ARGS(&m_depthViews)), "Create cascade DSV heap");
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
		// 配列の寸法は共有し、中・遠景は左上の小さい領域だけへ描く。
		const UINT resolution = static_cast<UINT>(size * DirectionalShadowResolutionScales[cascade]);
		m_viewports[cascade] = { 0, 0, static_cast<float>(resolution), static_cast<float>(resolution), 0, 1 };
		m_scissors[cascade] = { 0, 0, static_cast<LONG>(resolution), static_cast<LONG>(resolution) };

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
/// 読み込みから深度描画へ遷移する。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
void CascadedShadowMap::Begin(ID3D12GraphicsCommandList* commands) {

	Transition(commands, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);

}

/// <summary>
/// 深度描画先と投影行列のIndexを同じ段へ揃える。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
/// <param name="cascade">描画する段</param>
void CascadedShadowMap::Select(ID3D12GraphicsCommandList* commands, UINT cascade) {

	const auto handle = m_handles.at(cascade);
	commands->RSSetViewports(1, &m_viewports.at(cascade));
	commands->RSSetScissorRects(1, &m_scissors.at(cascade));
	commands->OMSetRenderTargets(0, nullptr, FALSE, &handle);
	commands->ClearDepthStencilView(handle, D3D12_CLEAR_FLAG_DEPTH, 1, 0, 0, nullptr);
	commands->SetGraphicsRoot32BitConstant(13, cascade, 0);

}

/// <summary>
/// 全段の描画終了後に通常描画から参照できる状態へ戻す。
/// </summary>
/// <param name="commands">現在FrameのCommand List</param>
void CascadedShadowMap::End(ID3D12GraphicsCommandList* commands) {

	Transition(commands, D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// 個別Sliceの間にはBarrierを増やさず、配列全体だけを切り替える。
/// </summary>
/// <param name="commands">記録先</param>
/// <param name="before">変更前State</param>
/// <param name="after">変更後State</param>
void CascadedShadowMap::Transition(ID3D12GraphicsCommandList* commands, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after) {

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = m_texture.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = before;
	barrier.Transition.StateAfter = after;
	commands->ResourceBarrier(1, &barrier);

}
