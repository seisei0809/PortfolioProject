#include <Windows.h>

#include <d3d12.h>
#include <dxgi1_6.h>
#include <wrl/client.h>

#include <array>
#include <cstdint>
#include <sstream>
#include <stdexcept>
#include <string>

#pragma comment(lib, "d3d12.lib")
#pragma comment(lib, "dxgi.lib")

using Microsoft::WRL::ComPtr;

constexpr wchar_t WindowClassName[] = L"DirectX12ActionGameWindowClass";
constexpr wchar_t WindowTitle[] = L"DirectX12 Test";
constexpr int ClientWidth = 1280;
constexpr int ClientHeight = 720;
constexpr uint32_t FrameBufferCount = 2;
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

	D3D_FEATURE_LEVEL_12_2,
	D3D_FEATURE_LEVEL_12_1,
	D3D_FEATURE_LEVEL_12_0,
	D3D_FEATURE_LEVEL_11_1,
	D3D_FEATURE_LEVEL_11_0

};

void CheckHResult(HRESULT result, const char* message){

	// HRESULTが失敗を表していたら、例外にして初期化失敗をすぐ見つけられるようにする。
	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

#ifdef _DEBUG
#define ThrowIfFailed(result, message) CheckHResult((result), (message))
#else
#define ThrowIfFailed(result, message) (result)
#endif

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam){

	switch (message){

	case WM_DESTROY:
		// ウィンドウが破棄されたら、メインループへ終了要求を送る。
		PostQuitMessage(0);
		return 0;
	default:
		// 今回処理しないメッセージは、Windows標準の処理に任せる。
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

}

HWND CreateMainWindow(){

	// 現在実行中のexe自身を表すインスタンスハンドルを取得する。
	HINSTANCE instance = GetModuleHandle(nullptr);

	// ウィンドウクラスは、ウィンドウを作るための設計図。
	WNDCLASSEX windowClass{};

	// 構造体のサイズをWindowsへ伝える。
	windowClass.cbSize = sizeof(WNDCLASSEX);

	// 横幅や高さが変わったときに再描画する設定。
	windowClass.style = CS_HREDRAW | CS_VREDRAW;

	// このウィンドウに届いたメッセージを処理する関数を登録する。
	windowClass.lpfnWndProc = WindowProc;

	// このウィンドウクラスを登録するexeを指定する。
	windowClass.hInstance = instance;

	// ウィンドウ上に表示するマウスカーソルを指定する。
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);

	// ウィンドウクラスの名前を指定する。
	windowClass.lpszClassName = WindowClassName;

	// 作成したウィンドウクラスをWindowsに登録する。
	RegisterClassEx(&windowClass);

	// DirectX12で描画したいクライアント領域のサイズを指定する。
	RECT windowRect{ 0, 0, ClientWidth, ClientHeight };

	// タイトルバーや枠を含めた実際のウィンドウサイズを計算する。
	AdjustWindowRect(&windowRect, WS_OVERLAPPEDWINDOW, FALSE);

	// CreateWindowExに渡す実際のウィンドウ幅を計算する。
	const int windowWidth = windowRect.right - windowRect.left;

	// CreateWindowExに渡す実際のウィンドウ高さを計算する。
	const int windowHeight = windowRect.bottom - windowRect.top;

	// ウィンドウを作成し、DirectX12のSwapChain作成で使うHWNDを受け取る。
	return CreateWindowEx(
		0,
		WindowClassName,
		WindowTitle,
		WS_OVERLAPPEDWINDOW,
		CW_USEDEFAULT,
		CW_USEDEFAULT,
		windowWidth,
		windowHeight,
		nullptr,
		nullptr,
		instance,
		nullptr);

}

class D3D12Renderer{

public:
	void Initialize(HWND hwnd){

#ifdef _DEBUG
		// Debug構成ではDirectX12のDebugLayerを有効化する。
		// リソースの使い方を間違えたときに、Visual Studioの出力へ警告を出してくれる。
		ComPtr<ID3D12Debug> debugController;
		if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))){

			debugController->EnableDebugLayer();

		}
#endif

		// DebugLayerを使う場合は、DXGI FactoryにもDebugフラグを渡す。
		UINT factoryFlags = 0;

#ifdef _DEBUG
		// Debug構成ではDXGI側のデバッグ情報も有効にする。
		factoryFlags = DXGI_CREATE_FACTORY_DEBUG;
#endif

		// GPUアダプタやSwapChainを作るためのDXGI Factoryを作成する。
		ThrowIfFailed(CreateDXGIFactory2(factoryFlags, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

		// 高性能GPUを優先してAdapterを列挙する。
		for (UINT adapterIndex = 0; ; ++adapterIndex){

			ComPtr<IDXGIAdapter4> adapter;

			// 高性能順にAdapterを取得する。
			if (FAILED(m_factory->EnumAdapterByGpuPreference(
				adapterIndex,
				DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
				IID_PPV_ARGS(&adapter)))){

				break;

			}

			DXGI_ADAPTER_DESC3 adapterDesc{};

			// Adapterの情報を取得する。
			adapter->GetDesc3(&adapterDesc);

			// ソフトウェアAdapterは通常GPU選択では使わない。
			if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0){

				continue;

			}

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				// FeatureLevelを高い順に試して、最初に成功したものを使う。
				if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

			// Device作成に成功したらGPU選択を終了する。
			if (m_device != nullptr){

				break;

			}

		}

		// 通常GPUでDeviceを作れなかった場合は、WARPというソフトウェアGPUを試す。
		if (m_device == nullptr){

			ComPtr<IDXGIAdapter> warpAdapter;
			ThrowIfFailed(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				// WARPでもFeatureLevelを高い順に試す。
				if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

		}

		// 通常GPUでもWARPでもDeviceを作れなければ初期化失敗にする。
		if (m_device == nullptr){

			throw std::runtime_error("D3D12CreateDevice failed.");

		}

		// CommandQueueは、GPUへコマンドリストを送るためのキュー。
		D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};

		// まずは通常の描画用であるDirectキューを使う。
		commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

		// CommandQueueを作成する。
		ThrowIfFailed(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)), "CreateCommandQueue");

		// SwapChainは、画面へ表示するバックバッファを管理する。
		DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};

		// バックバッファの幅をクライアント領域に合わせる。
		swapChainDesc.Width = ClientWidth;

		// バックバッファの高さをクライアント領域に合わせる。
		swapChainDesc.Height = ClientHeight;

		// 今回は一般的な8bit RGBAフォーマットを使う。
		swapChainDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;

		// 1ピクセルにつき1サンプルの通常描画にする。
		swapChainDesc.SampleDesc.Count = 1;

		// バックバッファをRenderTargetとして使う。
		swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;

		// ダブルバッファリングにする。
		swapChainDesc.BufferCount = FrameBufferCount;

		// 現代のDXGIで推奨されるFlipモデルを使う。
		swapChainDesc.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD;

		// 指定したHWNDへ表示するSwapChainを作成する。
		ComPtr<IDXGISwapChain1> swapChain;
		ThrowIfFailed(m_factory->CreateSwapChainForHwnd(
			m_commandQueue.Get(),
			hwnd,
			&swapChainDesc,
			nullptr,
			nullptr,
			&swapChain), "CreateSwapChainForHwnd");

		// Alt+Enterによるフルスクリーン切り替えをDXGIに任せない。
		ThrowIfFailed(m_factory->MakeWindowAssociation(hwnd, DXGI_MWA_NO_ALT_ENTER), "MakeWindowAssociation");

		// IDXGISwapChain1からIDXGISwapChain3へ変換する。
		ThrowIfFailed(swapChain.As(&m_swapChain), "SwapChain As IDXGISwapChain3");

		// 現在表示対象になっているバックバッファ番号を取得する。
		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

		// RTV用DescriptorHeapの設定を作る。
		D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};

		// RTVはRenderTargetViewのこと。
		rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;

		// SwapChainのバックバッファ数ぶんRTVを作る。
		rtvHeapDesc.NumDescriptors = FrameBufferCount;

		// RTV DescriptorHeapを作成する。
		ThrowIfFailed(m_device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)), "CreateDescriptorHeap RTV");

		// RTV Descriptorの1個ぶんのサイズを取得する。
		m_rtvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

		// DescriptorHeapの先頭CPUハンドルを取得する。
		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		for (uint32_t i = 0; i < FrameBufferCount; ++i){

			// SwapChainからi番目のバックバッファを取得する。
			ThrowIfFailed(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])), "SwapChain GetBuffer");

			// 取得したバックバッファに対応するRTVを作成する。
			m_device->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);

			// 次のRTVを書き込む位置へCPUハンドルを進める。
			rtvHandle.ptr += m_rtvDescriptorSize;

		}

		// CommandAllocatorは、CommandListが記録したコマンドのメモリを管理する。
		ThrowIfFailed(m_device->CreateCommandAllocator(
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			IID_PPV_ARGS(&m_commandAllocator)), "CreateCommandAllocator");

		// CommandListは、GPUに実行させる命令を記録する。
		ThrowIfFailed(m_device->CreateCommandList(
			0,
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			m_commandAllocator.Get(),
			nullptr,
			IID_PPV_ARGS(&m_commandList)), "CreateCommandList");

		// 作成直後のCommandListは記録中なので、使う前に一度閉じる。
		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		// Fenceは、CPUとGPUの同期に使う。
		ThrowIfFailed(m_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");

		// 次にSignalするときのFence値を1から始める。
		m_fenceValue = 1;

		// GPU完了待ちで使うイベントを作成する。
		m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);

		// イベント作成に失敗した場合は初期化失敗にする。
		if (m_fenceEvent == nullptr){

			throw std::runtime_error("CreateEvent failed.");

		}

	}

	void Render(){

		// 初回は分かりやすさ優先で、毎フレームGPU完了を待つ。
		// そのためCommandAllocatorを1個だけ使い回せる。
		ThrowIfFailed(m_commandAllocator->Reset(), "CommandAllocator Reset");

		// CommandListへ新しい描画コマンドを記録できる状態にする。
		ThrowIfFailed(m_commandList->Reset(m_commandAllocator.Get(), nullptr), "CommandList Reset");

		// 現在のバックバッファをPresent状態からRenderTarget状態へ変更する。
		D3D12_RESOURCE_BARRIER barrierToRenderTarget{};

		// ResourceBarrierの種類として、状態遷移を指定する。
		barrierToRenderTarget.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;

		// 状態遷移する対象リソースを指定する。
		barrierToRenderTarget.Transition.pResource = m_renderTargets[m_frameIndex].Get();

		// すべてのSubresourceをまとめて遷移する。
		barrierToRenderTarget.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;

		// 遷移前は画面表示用のPresent状態。
		barrierToRenderTarget.Transition.StateBefore = D3D12_RESOURCE_STATE_PRESENT;

		// 遷移後は描画先として使うRenderTarget状態。
		barrierToRenderTarget.Transition.StateAfter = D3D12_RESOURCE_STATE_RENDER_TARGET;

		// バックバッファの状態遷移をCommandListに記録する。
		m_commandList->ResourceBarrier(1, &barrierToRenderTarget);

		// 現在のバックバッファに対応するRTVハンドルを計算する。
		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		// m_frameIndex番目のRTVへ移動する。
		rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;

		// 今から描画するRenderTargetをCommandListへ設定する。
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);

		// 画面を塗りつぶす色を指定する。
		const float clearColor[] = { 0.05f, 0.08f, 0.14f, 1.0f };

		// 指定した色でRenderTargetをクリアする。
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);

		// 描画が終わったので、バックバッファをRenderTarget状態からPresent状態へ戻す。
		D3D12_RESOURCE_BARRIER barrierToPresent{};

		// ResourceBarrierの種類として、状態遷移を指定する。
		barrierToPresent.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;

		// 状態遷移する対象リソースを指定する。
		barrierToPresent.Transition.pResource = m_renderTargets[m_frameIndex].Get();

		// すべてのSubresourceをまとめて遷移する。
		barrierToPresent.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;

		// 遷移前は描画先として使っていたRenderTarget状態。
		barrierToPresent.Transition.StateBefore = D3D12_RESOURCE_STATE_RENDER_TARGET;

		// 遷移後は画面表示用のPresent状態。
		barrierToPresent.Transition.StateAfter = D3D12_RESOURCE_STATE_PRESENT;

		// バックバッファの状態遷移をCommandListに記録する。
		m_commandList->ResourceBarrier(1, &barrierToPresent);

		// CommandListへの記録を終了する。
		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		// GPUへ送るCommandList配列を用意する。
		ID3D12CommandList* commandLists[] = { m_commandList.Get() };

		// CommandQueueへCommandListを送って、GPUに実行させる。
		m_commandQueue->ExecuteCommandLists(1, commandLists);

		// 描画したバックバッファを画面へ表示する。
		ThrowIfFailed(m_swapChain->Present(1, 0), "SwapChain Present");

		// 次のフレームで使うバックバッファ番号を更新する。
		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

		// 初回実装では、毎フレームGPUの完了を待って安全に進める。
		WaitForGpu();

	}

	void Shutdown(){

		// 初期化途中で失敗した場合は、同期オブジェクトがまだ存在しない可能性がある。
		if (m_commandQueue != nullptr && m_fence != nullptr && m_fenceEvent != nullptr){

			// GPUが実行中のコマンドを完了するまで待つ。
			WaitForGpu();

		}

		// Fence待ち用イベントを閉じる。
		if (m_fenceEvent != nullptr){

			CloseHandle(m_fenceEvent);
			m_fenceEvent = nullptr;

		}

	}

private:
	void WaitForGpu(){

		// GPUに現在のFence値をSignalとして送る。
		const uint64_t signalValue = m_fenceValue;
		ThrowIfFailed(m_commandQueue->Signal(m_fence.Get(), signalValue), "CommandQueue Signal");

		// 次回Signal用にFence値を進める。
		++m_fenceValue;

		// GPUがまだsignalValueまで処理していなければ待つ。
		if (m_fence->GetCompletedValue() < signalValue){

			// FenceがsignalValueへ到達したらイベントを発火するよう設定する。
			ThrowIfFailed(m_fence->SetEventOnCompletion(signalValue, m_fenceEvent), "Fence SetEventOnCompletion");

			// GPU完了イベントが来るまでCPUを待機させる。
			WaitForSingleObject(m_fenceEvent, INFINITE);

		}

	}

	ComPtr<IDXGIFactory6> m_factory;
	ComPtr<ID3D12Device> m_device;
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	ComPtr<IDXGISwapChain3> m_swapChain;
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_renderTargets;
	ComPtr<ID3D12CommandAllocator> m_commandAllocator;
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	ComPtr<ID3D12Fence> m_fence;
	HANDLE m_fenceEvent = nullptr;
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	UINT m_rtvDescriptorSize = 0;
	UINT m_frameIndex = 0;
	uint64_t m_fenceValue = 0;

};

int Run(int commandShow){

	// Win32ウィンドウを作成する。
	HWND hwnd = CreateMainWindow();

	// ウィンドウ作成に失敗したらアプリを終了する。
	if (hwnd == nullptr){

		return -1;

	}

	// ウィンドウを表示する。
	ShowWindow(hwnd, commandShow);

	// ウィンドウへ初回描画要求を送る。
	UpdateWindow(hwnd);

	D3D12Renderer renderer;

#ifdef _DEBUG
	try{

#endif
		// DirectX12のDevice、SwapChain、RTVなどを初期化する。
		renderer.Initialize(hwnd);

		MSG message{};
		while (message.message != WM_QUIT){

			// Windowsメッセージがあれば処理する。
			if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)){

				// キーボード入力などを通常の文字メッセージへ変換する。
				TranslateMessage(&message);

				// メッセージをWindowProcへ渡す。
				DispatchMessage(&message);

			}
			else{

				// メッセージがない間はゲームの更新と描画を進める。
				renderer.Render();

			}

		}

		// 終了前にGPU処理を完了させる。
		renderer.Shutdown();

		// WM_QUITに入っていた終了コードを返す。
		return static_cast<int>(message.wParam);
#ifdef _DEBUG

	}
	catch (const std::exception& exception){

		// 例外が出た場合も、作成済みのGPU処理があれば完了を待つ。
		renderer.Shutdown();

		// Windows標準のエラーダイアログで、発生した例外内容を表示する。
		MessageBoxA(nullptr, exception.what(), "Application Error", MB_OK | MB_ICONERROR);

		// エラー終了として戻り値を返す。
		return -1;

	}
#endif

}

#ifdef _DEBUG
int main(){

	// Debug構成はコンソール付きなので、通常のmainから開始する。
	return Run(SW_SHOWDEFAULT);

}
#else
int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int commandShow){

	// Release構成はコンソールなしなので、Windowsアプリ用のwWinMainから開始する。
	return Run(commandShow);

}
#endif

