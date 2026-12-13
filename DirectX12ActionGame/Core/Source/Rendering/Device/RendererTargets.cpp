#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// Back BufferのRender Target Viewを作る。
/// </summary>
void D3D12Renderer::CreateRenderTargetViews() {

	D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
	rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
	rtvHeapDesc.NumDescriptors = MaximumFrameBufferCount + 7;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)),
	                            "CreateDescriptorHeap RTV");

	m_rtvDescriptorSize = m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

	D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

	for (UINT i = 0; i < m_frameBufferCount; ++i) {

		CoreUtilities::CheckHResult(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])),
		                            "SwapChain GetBuffer");

		m_graphics.Device()->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
		rtvHandle.ptr += m_rtvDescriptorSize;

	}

}

/// <summary>
/// 場面を描くHDRの色の描画先を作る。
/// </summary>
void D3D12Renderer::CreateSceneColorTexture() {

	CreateScreenTarget(m_sceneColor, SceneColorRtvIndex, ReservedSrvIndex(SceneColorSrvSlot),
	                   "CreateCommittedResource SceneColorTexture", SceneColorFormat, { 0.0f, 0.0f, 0.1f, 1.0f });

}

/// <summary>
/// Bloomの抜き出し・横のぼかし・縦のぼかしの描画先を作る。
/// </summary>
void D3D12Renderer::CreateBloomTextures() {

	CreateScreenTarget(m_bloomExtract, BloomExtractRtvIndex, ReservedSrvIndex(BloomExtractSrvSlot),
	                   "CreateCommittedResource BloomExtractTexture", SceneColorFormat);

	CreateScreenTarget(m_bloomHorizontalBlur, BloomHorizontalBlurRtvIndex, ReservedSrvIndex(BloomHorizontalBlurSrvSlot),
	                   "CreateCommittedResource BloomHorizontalBlurTexture", SceneColorFormat);

	CreateScreenTarget(m_bloomVerticalBlur, BloomVerticalBlurRtvIndex, ReservedSrvIndex(BloomVerticalBlurSrvSlot),
	                   "CreateCommittedResource BloomVerticalBlurTexture", SceneColorFormat);

}

/// <summary>
/// SceneColorと同じHDR FormatのFog合成先を作る。
/// </summary>
void D3D12Renderer::CreateFogColorTexture() {

	CreateScreenTarget(m_fogColor, FogColorRtvIndex, ReservedSrvIndex(FogColorSrvSlot),
	                   "CreateCommittedResource FogColorTexture", SceneColorFormat);

}

/// <summary>
/// 画面と同じ大きさの描画先Textureを作り、RTVとSRVを決まった位置へ作る。
/// </summary>
/// <param name="target">作った描画先を受け取る組</param>
/// <param name="rtvIndex">RTV Heapの中の位置</param>
/// <param name="srvIndex">SRV Heapの中の位置</param>
/// <param name="createResourceLabel">作成に失敗した時の診断名</param>
/// <param name="format">Textureの形式</param>
/// <param name="clearColor">最適化されたClearの色（RGBA）</param>
void D3D12Renderer::CreateScreenTarget(ScreenTarget &target, UINT rtvIndex, UINT srvIndex, const char *createResourceLabel,
                                       DXGI_FORMAT format, const std::array<float, 4> &clearColor) {

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = m_clientWidth;
	resourceDesc.Height = m_clientHeight;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = format;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;

	D3D12_CLEAR_VALUE clearValue{};
	clearValue.Format = format;
	for (size_t channel = 0; channel < clearColor.size(); ++channel) {

		clearValue.Color[channel] = clearColor[channel];

	}

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc,
	                                                              D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                                                              &clearValue, IID_PPV_ARGS(&target.texture)),
	                            createResourceLabel);

	target.rtv = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
	target.rtv.ptr += static_cast<SIZE_T>(rtvIndex) * m_rtvDescriptorSize;
	m_graphics.Device()->CreateRenderTargetView(target.texture.Get(), nullptr, target.rtv);

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Format = format;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	srvDesc.Texture2D.MipLevels = 1;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(srvIndex) * m_srvDescriptorSize;

	target.srv = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	target.srv.ptr += static_cast<UINT64>(srvIndex) * m_srvDescriptorSize;

	m_graphics.Device()->CreateShaderResourceView(target.texture.Get(), &srvDesc, srvCpuHandle);

}

/// <summary>
/// 場面の深度Bufferと、Decalを受ける面の深度の写しを作る。
/// </summary>
void D3D12Renderer::CreateDepthBuffer() {

	// DSVはDepthStencilViewのこと。
	// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
	D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
	dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
	dsvHeapDesc.NumDescriptors = 3;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&m_dsvHeap)),
	                            "CreateDescriptorHeap DSV");

	// DepthBufferはGPUが深度を書き込むので、Default Heapに作る。
	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	// DepthBufferは画面サイズと同じ2Dテクスチャとして作る。
	// RenderTargetではなくDepthStencilとして使うので、ALLOW_DEPTH_STENCILを指定する。
	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = m_clientWidth;
	resourceDesc.Height = m_clientHeight;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DepthResourceFormat;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

	// DepthBufferをクリアするときの値。
	// 深度は1.0でクリアして、これから描くものが手前なら通るようにする。
	D3D12_CLEAR_VALUE clearValue{};
	clearValue.Format = DepthBufferFormat;
	clearValue.DepthStencil.Depth = 1.0f;
	clearValue.DepthStencil.Stencil = 0;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_DEPTH_WRITE,
	                                                              &clearValue, IID_PPV_ARGS(&m_depthBuffer)),
	                            "CreateCommittedResource DepthBuffer");

	// 作成したDepthBufferをDepthStencilとして見るためのViewを作る。
	D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
	dsvDesc.Format = DepthBufferFormat;
	dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

	m_graphics.Device()->CreateDepthStencilView(m_depthBuffer.Get(), &dsvDesc,
	                                 m_dsvHeap->GetCPUDescriptorHandleForHeapStart());
	// 深度をShaderから読みながらステンシルを比べる全画面の描画のために、読み取り専用のViewも作る。
	D3D12_DEPTH_STENCIL_VIEW_DESC readOnlyDsv = dsvDesc;
	readOnlyDsv.Flags = D3D12_DSV_FLAG_READ_ONLY_DEPTH | D3D12_DSV_FLAG_READ_ONLY_STENCIL;
	auto readOnlyDsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	readOnlyDsvHandle.ptr += static_cast<SIZE_T>(SceneDepthReadOnlyDsvIndex) *
	                         m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);
	m_graphics.Device()->CreateDepthStencilView(m_depthBuffer.Get(), &readOnlyDsv, readOnlyDsvHandle);
	D3D12_SHADER_RESOURCE_VIEW_DESC depthSrv{};
	depthSrv.Format = DepthReadFormat;
	depthSrv.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	depthSrv.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	depthSrv.Texture2D.MipLevels = 1;
	auto depthCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	depthCpu.ptr += static_cast<SIZE_T>(ReservedSrvIndex(SceneDepthSrvSlot)) * m_srvDescriptorSize;
	m_sceneDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_sceneDepthSrvGpuHandle.ptr += static_cast<UINT64>(ReservedSrvIndex(SceneDepthSrvSlot)) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_depthBuffer.Get(), &depthSrv, depthCpu);
	// 画面処理で使う体だけの深度を、場面の深度と同じ形式で作る。
	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(
	                                &heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
	                                D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, &clearValue, IID_PPV_ARGS(&m_isolatedDepth)),
	                            "Create isolated depth");
	auto isolatedDsv = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	isolatedDsv.ptr += m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);
	m_graphics.Device()->CreateDepthStencilView(m_isolatedDepth.Get(), &dsvDesc, isolatedDsv);
	auto isolatedCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	isolatedCpu.ptr += static_cast<SIZE_T>(ReservedSrvIndex(IsolatedDepthSrvSlot)) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_isolatedDepth.Get(), &depthSrv, isolatedCpu);
	m_isolatedDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_isolatedDepthSrvGpuHandle.ptr += static_cast<UINT64>(ReservedSrvIndex(IsolatedDepthSrvSlot)) * m_srvDescriptorSize;
	// 段ごとのレイヤーの深度（各段までの不透明面の深度）を、場面の深度と同じ精度で保存する。SRVは段の順に並べる。
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
	m_layerDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_layerDepthSrvGpuHandle.ptr += static_cast<UINT64>(ReservedSrvIndex(LayerDepthSrvSlot)) * m_srvDescriptorSize;
	for (UINT stage = 0; stage < MaxLayerDepths; ++stage) {

		CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
		                                                              &resourceDesc,
		                                                              D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                                                              nullptr, IID_PPV_ARGS(&m_layerDepths[stage])),
		                            "Create layer depth");
		auto layerCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		layerCpu.ptr += static_cast<SIZE_T>(ReservedSrvIndex(LayerDepthSrvSlot) + stage) * m_srvDescriptorSize;
		m_graphics.Device()->CreateShaderResourceView(m_layerDepths[stage].Get(), &depthSrv, layerCpu);

	}

}

/// <summary>
/// Back BufferごとのCommand Allocatorと、描画のCommand List・転送の準備を作る。
/// </summary>
void D3D12Renderer::CreateCommandObjects() {

	for (FrameContext &frameContext : m_frameContexts) {

		CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,
		                                                             IID_PPV_ARGS(&frameContext.commandAllocator)),
		                            "CreateCommandAllocator");

	}

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT,
	                                                        m_frameContexts[m_frameIndex].commandAllocator.Get(),
	                                                        nullptr, IID_PPV_ARGS(&m_commandList)),
	                            "CreateCommandList");

	CoreUtilities::CheckHResult(m_commandList->Close(), "CommandList Close");

	m_uploader.Create(m_graphics.Device(), m_graphics.Queue(), m_gpuFence);

}

/// <summary>
/// GPUの完了を待つFenceを作る。
/// </summary>
void D3D12Renderer::CreateFence() {

	m_gpuFence.Initialize(m_graphics.Device(), m_graphics.Queue(), *m_windowSystem);

}

/// <summary>
/// 影の3段のMapと、それを読むViewを作る。
/// </summary>
void D3D12Renderer::CreateShadowMap() {

	auto srv = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srv.ptr += static_cast<SIZE_T>(ReservedSrvIndex(ShadowMapSrvSlot)) * m_srvDescriptorSize;
	m_shadowMapSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_shadowMapSrvGpuHandle.ptr += static_cast<UINT64>(ReservedSrvIndex(ShadowMapSrvSlot)) * m_srvDescriptorSize;
	m_cascadedShadowMap.Initialize(m_graphics.Device(), m_shadowMapSize, srv);

}
