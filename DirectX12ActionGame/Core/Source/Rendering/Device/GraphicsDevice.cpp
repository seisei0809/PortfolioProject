#include "pch.h"

#include "GraphicsDevice.h"
#include "CoreUtilities.h"

/// <summary>
/// Debug Layer（Debug Buildだけ）・Factory・Tearingの対応の確認・Device・Command Queueの順に作る。
/// </summary>
void GraphicsDevice::Create() {

	EnableDebugLayer();
	CreateFactory();
	CheckTearingSupport();
	CreateDevice();
	CreateCommandQueue();

}

/// <summary>
/// WindowへBack Bufferの組を作る。TearingできるならFlagを付け、Alt+Enterの全画面の切り替えはOSに任せない。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="width">Back Bufferの幅（pixel）</param>
/// <param name="height">Back Bufferの高さ（pixel）</param>
/// <param name="bufferCount">Back Bufferの数</param>
/// <returns>作ったSwap Chain</returns>
ComPtr<IDXGISwapChain3> GraphicsDevice::CreateSwapChain(HWND hwnd, UINT width, UINT height, UINT bufferCount) const {

	DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};
	swapChainDesc.Width = width;
	swapChainDesc.Height = height;
	swapChainDesc.Format = ColorBufferFormat;
	swapChainDesc.SampleDesc.Count = 1;
	swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
	swapChainDesc.BufferCount = bufferCount;
	swapChainDesc.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD;
	swapChainDesc.Flags = m_tearingSupported ? DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING : 0;

	ComPtr<IDXGISwapChain1> swapChain;
	CoreUtilities::CheckHResult(
	    m_factory->CreateSwapChainForHwnd(m_commandQueue.Get(), hwnd, &swapChainDesc, nullptr, nullptr, &swapChain),
	    "CreateSwapChainForHwnd");

	CoreUtilities::CheckHResult(m_factory->MakeWindowAssociation(hwnd, DXGI_MWA_NO_ALT_ENTER),
	                            "MakeWindowAssociation");
	ComPtr<IDXGISwapChain3> swapChain3;
	CoreUtilities::CheckHResult(swapChain.As(&swapChain3), "SwapChain As IDXGISwapChain3");
	return swapChain3;

}

/// <summary>
/// 全GPU資源を作るDeviceを返す。
/// </summary>
/// <returns>Device。作る前はnullptr</returns>
ID3D12Device *GraphicsDevice::Device() const {

	return m_device.Get();

}

/// <summary>
/// 描画と転送のCommand Listを実行するQueueを返す。
/// </summary>
/// <returns>Queue。作る前はnullptr</returns>
ID3D12CommandQueue *GraphicsDevice::Queue() const {

	return m_commandQueue.Get();

}

/// <summary>
/// 垂直同期を待たない表示（Tearing）ができるかを返す。
/// </summary>
/// <returns>できればtrue</returns>
bool GraphicsDevice::TearingSupported() const {

	return m_tearingSupported;

}

/// <summary>
/// Debug BuildでD3D12 Debug Layerを有効化する。
/// </summary>
void GraphicsDevice::EnableDebugLayer() {

#ifdef _DEBUG
	ComPtr<ID3D12Debug> debugController;
	if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))) {

		debugController->EnableDebugLayer();

	}
#endif
}

/// <summary>
/// DXGI Factoryを作る。Debug版を作れないPCでは通常版で続ける。
/// </summary>
void GraphicsDevice::CreateFactory() {

#ifdef _DEBUG
	// DXGIのDebug版は「グラフィックス ツール」が入っていないPCでは作れないため、
	// 失敗した場合は通常のFactoryで続行し、Debug BuildでもGraphics Toolsを必須にしない。
	if (SUCCEEDED(CreateDXGIFactory2(DXGI_CREATE_FACTORY_DEBUG, IID_PPV_ARGS(&m_factory)))) {

		return;

	}
#endif

	CoreUtilities::CheckHResult(CreateDXGIFactory2(0, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

}

/// <summary>
/// DXGI FactoryからVariable Refresh Rate Tearing対応可否を取得する。
/// </summary>
void GraphicsDevice::CheckTearingSupport() {

	BOOL allowTearing = FALSE;

	if (SUCCEEDED(m_factory->CheckFeatureSupport(DXGI_FEATURE_PRESENT_ALLOW_TEARING, &allowTearing,
	                                             sizeof(allowTearing)))) {

		m_tearingSupported = allowTearing == TRUE;

	}

}

/// <summary>
/// 性能の高い順にGPUを試し、使える機能Levelの一番高いDeviceを作る。無ければWARPを使う。
/// </summary>
void GraphicsDevice::CreateDevice() {

	for (UINT adapterIndex = 0;; ++adapterIndex) {

		ComPtr<IDXGIAdapter4> adapter;
		if (FAILED(m_factory->EnumAdapterByGpuPreference(adapterIndex, DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
		                                                 IID_PPV_ARGS(&adapter)))) {

			break;

		}

		DXGI_ADAPTER_DESC3 adapterDesc{};
		adapter->GetDesc3(&adapterDesc);

		if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0) {

			continue;

		}

		for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels) {

			if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))) {

				m_featureLevel = featureLevel;
				break;

			}

		}

		if (m_device != nullptr) {

			break;

		}

	}

	if (m_device == nullptr) {

		ComPtr<IDXGIAdapter> warpAdapter;
		CoreUtilities::CheckHResult(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

		for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels) {

			if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))) {

				m_featureLevel = featureLevel;
				break;

			}

		}

	}

	if (m_device == nullptr) {

		throw std::runtime_error("D3D12CreateDeviceに失敗しました。");

	}

}

/// <summary>
/// 描画用のCommand Queueを作る。
/// </summary>
void GraphicsDevice::CreateCommandQueue() {

	D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};
	commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

	CoreUtilities::CheckHResult(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)),
	                            "CreateCommandQueue");

}
