#pragma once

#include "RendererResources.h"

/// <summary>
/// DXGI FactoryとD3D12 Device・描画用のCommand Queueを作って所有し、Swap Chainを作る。
/// 性能の高いGPUを優先し、使えなければWARPで動かす。
/// </summary>
class GraphicsDevice final {
public:
	/// <summary>
	/// Debug Layer（Debug Buildだけ）・Factory・Tearingの対応の確認・Device・Command Queueの順に作る。
	/// </summary>
	void Create();
	/// <summary>
	/// WindowへBack Bufferの組を作る。
	/// </summary>
	/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
	/// <param name="width">Back Bufferの幅（pixel）</param>
	/// <param name="height">Back Bufferの高さ（pixel）</param>
	/// <param name="bufferCount">Back Bufferの数</param>
	/// <returns>作ったSwap Chain</returns>
	[[nodiscard]] ComPtr<IDXGISwapChain3> CreateSwapChain(HWND hwnd, UINT width, UINT height, UINT bufferCount) const;
	/// <summary>
	/// 全GPU資源を作るDeviceを返す。
	/// </summary>
	/// <returns>Device。作る前はnullptr</returns>
	ID3D12Device *Device() const;
	/// <summary>
	/// 描画と転送のCommand Listを実行するQueueを返す。
	/// </summary>
	/// <returns>Queue。作る前はnullptr</returns>
	ID3D12CommandQueue *Queue() const;
	/// <summary>
	/// 垂直同期を待たない表示（Tearing）ができるかを返す。
	/// </summary>
	/// <returns>できればtrue</returns>
	bool TearingSupported() const;

private:
	/// <summary>
	/// Debug BuildでD3D12 Debug Layerを有効化する。
	/// </summary>
	void EnableDebugLayer();
	/// <summary>
	/// DXGI Factoryを作る。Debug版を作れないPCでは通常版で続ける。
	/// </summary>
	void CreateFactory();
	/// <summary>
	/// Tearingの対応をFactoryへ問い合わせる。
	/// </summary>
	void CheckTearingSupport();
	/// <summary>
	/// 性能の高い順にGPUを試し、使える機能Levelの一番高いDeviceを作る。無ければWARPを使う。
	/// </summary>
	void CreateDevice();
	/// <summary>
	/// 描画用のCommand Queueを作る。
	/// </summary>
	void CreateCommandQueue();

	// GPUの列挙とSwap Chainの作成に使うDXGI Factory。
	ComPtr<IDXGIFactory6> m_factory;
	// 全GPU資源を作るDevice。
	ComPtr<ID3D12Device> m_device;
	// 描画と転送のCommand Listを実行するQueue。
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	// 作ったDeviceの機能Level。
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	// 垂直同期を待たない表示ができるか。
	bool m_tearingSupported = false;

};
