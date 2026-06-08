#include <Windows.h>

#include <DirectXMath.h>
#include <d3d12.h>
#include <dxgi1_6.h>
#include <wrl/client.h>

#include "FpsCounter.h"
#include "InputManager.h"
#include "TimeManager.h"

#include <array>
#include <chrono>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <sstream>
#include <stdexcept>
#include <vector>

#pragma comment(lib, "d3d12.lib")
#pragma comment(lib, "dxgi.lib")

using Microsoft::WRL::ComPtr;

constexpr wchar_t WindowClassName[] = L"DirectX12ActionGameWindowClass";
constexpr wchar_t WindowTitle[] = L"DirectX12 Test";
constexpr int ClientWidth = 1280;
constexpr int ClientHeight = 720;
constexpr uint32_t FrameBufferCount = 2;
constexpr uint32_t CubeIndexCount = 36;
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

	D3D_FEATURE_LEVEL_12_2,
	D3D_FEATURE_LEVEL_12_1,
	D3D_FEATURE_LEVEL_12_0,
	D3D_FEATURE_LEVEL_11_1,
	D3D_FEATURE_LEVEL_11_0

};

struct Vertex{

	float position[3];
	float color[4];

};

struct SceneConstantBuffer{

	DirectX::XMFLOAT4X4 worldViewProjection;

};

struct Transform{

	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 rotation = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 scale = { 1.0f, 1.0f, 1.0f };

};

struct Camera{

	DirectX::XMFLOAT3 eye = { -1.2f, 1.0f, -3.2f };
	DirectX::XMFLOAT3 target = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 up = { 0.0f, 1.0f, 0.0f };
	float fovY = 60.0f;
	float nearZ = 0.1f;
	float farZ = 100.0f;

};

void CheckHResult(HRESULT result, const char* message){

	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

std::vector<uint8_t> LoadBinaryFile(const std::filesystem::path& path){

	// CSOファイルは文字列ではなくバイナリなので、binary指定で開く。
	// ateを付けると、開いた直後に末尾へ移動するため、ファイルサイズを取りやすい。
	std::ifstream file(path, std::ios::binary | std::ios::ate);
	if (!file){

		throw std::runtime_error("Failed to open file: " + path.string());

	}

	// tellgで現在位置を取得する。
	// ateで末尾にいるため、この値がそのままファイルサイズになる。
	const std::streamsize fileSize = file.tellg();
	if (fileSize <= 0){

		throw std::runtime_error("File is empty: " + path.string());

	}

	// CSOを丸ごと保持するためのバッファを用意する。
	// PipelineState作成時に、このバッファの先頭アドレスとサイズを渡す。
	std::vector<uint8_t> buffer(static_cast<size_t>(fileSize));

	// 読み込み位置を先頭へ戻してから、ファイル全体を読む。
	file.seekg(0, std::ios::beg);

	if (!file.read(reinterpret_cast<char*>(buffer.data()), fileSize)){

		throw std::runtime_error("Failed to read file: " + path.string());

	}

	return buffer;

}

#ifdef _DEBUG
#define ThrowIfFailed(result, message) CheckHResult((result), (message))
#else
#define ThrowIfFailed(result, message) (result)
#endif

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam){

	switch (message){

	case WM_DESTROY:
		PostQuitMessage(0);
		return 0;
	default:
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

}

HWND CreateMainWindow(){

	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = WindowClassName;

	RegisterClassEx(&windowClass);

	RECT windowRect{ 0, 0, ClientWidth, ClientHeight };
	AdjustWindowRect(&windowRect, WS_OVERLAPPEDWINDOW, FALSE);

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;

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

		EnableDebugLayer();
		CreateFactory();
		CreateDevice();
		CreateCommandQueue();
		CreateSwapChain(hwnd);
		CreateRenderTargetViews();
		CreateDepthBuffer();
		CreateCommandObjects();
		CreateFence();
		CreateMeshPipeline();
		CreateMeshBuffers();
		CreateConstantBuffer();

	}

	void Update(double deltaSeconds){

		// フレーム時間を使って回転角を進める。
		// FPSが変わっても、1秒あたりの回転量が大きく変わらないようにする。
		const double rotationSpeed = DirectX::XMConvertToRadians(60.0f);
		m_cubeTransform.rotation.y += static_cast<float>(rotationSpeed * deltaSeconds);

		UpdateCamera(deltaSeconds);
		UpdateConstantBuffer();

	}

	void Render(){

		ThrowIfFailed(m_commandAllocator->Reset(), "CommandAllocator Reset");
		ThrowIfFailed(m_commandList->Reset(m_commandAllocator.Get(), m_pipelineState.Get()), "CommandList Reset");

		D3D12_RESOURCE_BARRIER barrierToRenderTarget{};
		barrierToRenderTarget.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrierToRenderTarget.Transition.pResource = m_renderTargets[m_frameIndex].Get();
		barrierToRenderTarget.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrierToRenderTarget.Transition.StateBefore = D3D12_RESOURCE_STATE_PRESENT;
		barrierToRenderTarget.Transition.StateAfter = D3D12_RESOURCE_STATE_RENDER_TARGET;
		m_commandList->ResourceBarrier(1, &barrierToRenderTarget);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;

		const float clearColor[] = { 0.05f, 0.08f, 0.14f, 1.0f };
		D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();

		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, &dsvHandle);
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);

		// DepthBufferは前フレームの深度値が残るので、毎フレーム1.0でクリアする。
		// DirectX12では、1.0が一番奥、0.0が一番手前として扱われる。
		m_commandList->ClearDepthStencilView(
			dsvHandle,
			D3D12_CLEAR_FLAG_DEPTH,
			1.0f,
			0,
			0,
			nullptr);

		// ここから今回追加したメッシュ描画の設定。
		// PipelineStateはReset時に指定済みなので、ここではシェーダーが参照するRootSignatureを設定する。
		m_commandList->SetGraphicsRootSignature(m_rootSignature.Get());

		// 頂点シェーダーで使う行列用ConstantBufferをRootSignatureの0番に渡す。
		m_commandList->SetGraphicsRootConstantBufferView(0, m_constantBuffer->GetGPUVirtualAddress());

		// 描画結果を画面のどの範囲へ出すかを指定する。
		m_commandList->RSSetViewports(1, &m_viewport);

		// 描画してよい範囲を指定する。
		// 今回は画面全体を許可している。
		m_commandList->RSSetScissorRects(1, &m_scissorRect);

		// 頂点3つを1つの三角形として扱う。
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

		// InputAssemblerにVertexBufferを渡す。
		// ここで渡したデータがInputLayoutに従って頂点シェーダーへ入る。
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

		// IndexBufferを渡す。
		// DrawIndexedInstancedは、ここで指定したIndexBufferの順番で頂点を読む。
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

		// Index36個、インスタンス1つでキューブを描画する。
		m_commandList->DrawIndexedInstanced(CubeIndexCount, 1, 0, 0, 0);

		D3D12_RESOURCE_BARRIER barrierToPresent{};
		barrierToPresent.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrierToPresent.Transition.pResource = m_renderTargets[m_frameIndex].Get();
		barrierToPresent.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrierToPresent.Transition.StateBefore = D3D12_RESOURCE_STATE_RENDER_TARGET;
		barrierToPresent.Transition.StateAfter = D3D12_RESOURCE_STATE_PRESENT;
		m_commandList->ResourceBarrier(1, &barrierToPresent);

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		ID3D12CommandList* commandLists[] = { m_commandList.Get() };
		m_commandQueue->ExecuteCommandLists(1, commandLists);

		ThrowIfFailed(m_swapChain->Present(1, 0), "SwapChain Present");

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();
		WaitForGpu();

	}

	void Shutdown(){

		if (m_commandQueue != nullptr && m_fence != nullptr && m_fenceEvent != nullptr){

			WaitForGpu();

		}

		if (m_fenceEvent != nullptr){

			CloseHandle(m_fenceEvent);
			m_fenceEvent = nullptr;

		}

	}

private:
	void EnableDebugLayer(){

#ifdef _DEBUG
		ComPtr<ID3D12Debug> debugController;
		if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))){

			debugController->EnableDebugLayer();

		}
#endif

	}

	void CreateFactory(){

		UINT factoryFlags = 0;

#ifdef _DEBUG
		factoryFlags = DXGI_CREATE_FACTORY_DEBUG;
#endif

		ThrowIfFailed(CreateDXGIFactory2(factoryFlags, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

	}

	void CreateDevice(){

		for (UINT adapterIndex = 0; ; ++adapterIndex){

			ComPtr<IDXGIAdapter4> adapter;
			if (FAILED(m_factory->EnumAdapterByGpuPreference(
				adapterIndex,
				DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
				IID_PPV_ARGS(&adapter)))){

				break;

			}

			DXGI_ADAPTER_DESC3 adapterDesc{};
			adapter->GetDesc3(&adapterDesc);

			if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0){

				continue;

			}

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

			if (m_device != nullptr){

				break;

			}

		}

		if (m_device == nullptr){

			ComPtr<IDXGIAdapter> warpAdapter;
			ThrowIfFailed(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

		}

		if (m_device == nullptr){

			throw std::runtime_error("D3D12CreateDevice failed.");

		}

	}

	void CreateCommandQueue(){

		D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};
		commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

		ThrowIfFailed(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)), "CreateCommandQueue");

	}

	void CreateSwapChain(HWND hwnd){

		DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};
		swapChainDesc.Width = ClientWidth;
		swapChainDesc.Height = ClientHeight;
		swapChainDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
		swapChainDesc.SampleDesc.Count = 1;
		swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
		swapChainDesc.BufferCount = FrameBufferCount;
		swapChainDesc.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD;

		ComPtr<IDXGISwapChain1> swapChain;
		ThrowIfFailed(m_factory->CreateSwapChainForHwnd(
			m_commandQueue.Get(),
			hwnd,
			&swapChainDesc,
			nullptr,
			nullptr,
			&swapChain), "CreateSwapChainForHwnd");

		ThrowIfFailed(m_factory->MakeWindowAssociation(hwnd, DXGI_MWA_NO_ALT_ENTER), "MakeWindowAssociation");
		ThrowIfFailed(swapChain.As(&m_swapChain), "SwapChain As IDXGISwapChain3");

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

	}

	void CreateRenderTargetViews(){

		D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
		rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
		rtvHeapDesc.NumDescriptors = FrameBufferCount;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)), "CreateDescriptorHeap RTV");

		m_rtvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		for (uint32_t i = 0; i < FrameBufferCount; ++i){

			ThrowIfFailed(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])), "SwapChain GetBuffer");

			m_device->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
			rtvHandle.ptr += m_rtvDescriptorSize;

		}

	}

	void CreateDepthBuffer(){

		// DSVはDepthStencilViewのこと。
		// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
		D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
		dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
		dsvHeapDesc.NumDescriptors = 1;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&m_dsvHeap)), "CreateDescriptorHeap DSV");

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
		resourceDesc.Width = ClientWidth;
		resourceDesc.Height = ClientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_D32_FLOAT;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

		// DepthBufferをクリアするときの値。
		// 深度は1.0でクリアして、これから描くものが手前なら通るようにする。
		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = DXGI_FORMAT_D32_FLOAT;
		clearValue.DepthStencil.Depth = 1.0f;
		clearValue.DepthStencil.Stencil = 0;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_DEPTH_WRITE,
			&clearValue,
			IID_PPV_ARGS(&m_depthBuffer)), "CreateCommittedResource DepthBuffer");

		// 作成したDepthBufferをDepthStencilとして見るためのViewを作る。
		D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
		dsvDesc.Format = DXGI_FORMAT_D32_FLOAT;
		dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

		m_device->CreateDepthStencilView(
			m_depthBuffer.Get(),
			&dsvDesc,
			m_dsvHeap->GetCPUDescriptorHandleForHeapStart());

	}

	void CreateCommandObjects(){

		ThrowIfFailed(m_device->CreateCommandAllocator(
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			IID_PPV_ARGS(&m_commandAllocator)), "CreateCommandAllocator");

		ThrowIfFailed(m_device->CreateCommandList(
			0,
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			m_commandAllocator.Get(),
			nullptr,
			IID_PPV_ARGS(&m_commandList)), "CreateCommandList");

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

	}

	void CreateFence(){

		ThrowIfFailed(m_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");

		m_fenceValue = 1;
		m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);

		if (m_fenceEvent == nullptr){

			throw std::runtime_error("CreateEvent failed.");

		}

	}

	void CreateMeshPipeline(){

		// ビルド時に作ったCSOを、相対パスでShadersフォルダから読む。
		// Visual Studio実行時はプロジェクト側、exe直接実行時は出力先側のShadersを見る想定。
		m_vertexShader = LoadBinaryFile(L"Shaders/VertexShader.cso");
		m_pixelShader = LoadBinaryFile(L"Shaders/PixelShader.cso");

		// 頂点シェーダーへ行列用ConstantBufferを渡すためのRootParameterを作る。
		D3D12_ROOT_PARAMETER rootParameters[1]{};
		rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
		rootParameters[0].Descriptor.ShaderRegister = 0;
		rootParameters[0].Descriptor.RegisterSpace = 0;
		rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

		// RootSignatureには、シェーダーへ渡すリソースの受け口を登録する。
		// 今回はb0のConstantBufferと、InputLayoutの使用を設定する。
		D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
		rootSignatureDesc.NumParameters = _countof(rootParameters);
		rootSignatureDesc.pParameters = rootParameters;
		rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

		// RootSignatureはDescから直接作れない。
		// まずバイナリ形式へシリアライズしてからCreateRootSignatureへ渡す。
		ComPtr<ID3DBlob> rootSignatureBlob;
		ComPtr<ID3DBlob> errorBlob;
		HRESULT serializeResult = D3D12SerializeRootSignature(
			&rootSignatureDesc,
			D3D_ROOT_SIGNATURE_VERSION_1,
			&rootSignatureBlob,
			&errorBlob);

		if (FAILED(serializeResult)){

			// シリアライズ失敗時は、DirectX側が出した説明文を優先して表示する。
			if (errorBlob != nullptr){

				throw std::runtime_error(static_cast<const char*>(errorBlob->GetBufferPointer()));

			}

			CheckHResult(serializeResult, "D3D12SerializeRootSignature");

		}

		// シリアライズ済みRootSignatureから、実際にGPUで使うRootSignatureを作る。
		ThrowIfFailed(m_device->CreateRootSignature(
			0,
			rootSignatureBlob->GetBufferPointer(),
			rootSignatureBlob->GetBufferSize(),
			IID_PPV_ARGS(&m_rootSignature)), "CreateRootSignature");

		// Vertex構造体の中身を、頂点シェーダーの入力セマンティクスへ対応させる。
		// POSITIONはfloat3なので12バイト、COLORはその直後から始まる。
		D3D12_INPUT_ELEMENT_DESC inputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, 0, D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, 12, D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		// Rasterizerは、三角形をどう画面上のピクセルへ変換するかの設定。
		// 今回はまず見えることを優先して、裏面カリングは無効にしている。
		D3D12_RASTERIZER_DESC rasterizerDesc{};
		rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
		rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
		rasterizerDesc.DepthClipEnable = TRUE;

		// Blendは、描画先にすでにある色と今回描く色をどう混ぜるかの設定。
		// 今回は透明表現を使わないので、ブレンドは無効にしてそのまま書き込む。
		D3D12_BLEND_DESC blendDesc{};
		blendDesc.AlphaToCoverageEnable = FALSE;
		blendDesc.IndependentBlendEnable = FALSE;
		blendDesc.RenderTarget[0].BlendEnable = FALSE;
		blendDesc.RenderTarget[0].LogicOpEnable = FALSE;
		blendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_ONE;
		blendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_ZERO;
		blendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
		blendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
		blendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_ZERO;
		blendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;
		blendDesc.RenderTarget[0].LogicOp = D3D12_LOGIC_OP_NOOP;
		blendDesc.RenderTarget[0].RenderTargetWriteMask = D3D12_COLOR_WRITE_ENABLE_ALL;

		// PipelineStateに、シェーダー、入力形式、描画状態、出力先形式をまとめる。
		// DirectX12では描画中に細かく状態を組み替えるのではなく、この単位で状態を作る。
		D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
		pipelineStateDesc.pRootSignature = m_rootSignature.Get();

		// 事前ビルド済みのCSOバイナリをシェーダーとして指定する。
		pipelineStateDesc.VS = { m_vertexShader.data(), m_vertexShader.size() };
		pipelineStateDesc.PS = { m_pixelShader.data(), m_pixelShader.size() };
		pipelineStateDesc.BlendState = blendDesc;
		pipelineStateDesc.SampleMask = UINT_MAX;
		pipelineStateDesc.RasterizerState = rasterizerDesc;

		// DepthBufferを使うので、深度テストと深度書き込みを有効にする。
		pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
		pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
		pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
		pipelineStateDesc.InputLayout = { inputElements, _countof(inputElements) };
		pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
		pipelineStateDesc.NumRenderTargets = 1;
		pipelineStateDesc.RTVFormats[0] = DXGI_FORMAT_R8G8B8A8_UNORM;
		pipelineStateDesc.DSVFormat = DXGI_FORMAT_D32_FLOAT;
		pipelineStateDesc.SampleDesc.Count = 1;

		// ここでRootSignatureとシェーダーの組み合わせが合っているかもチェックされる。
		ThrowIfFailed(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_pipelineState)), "CreateGraphicsPipelineState");

		// Viewportは、クリップ空間から変換された結果を画面のどこへ出すかを決める。
		m_viewport.TopLeftX = 0.0f;
		m_viewport.TopLeftY = 0.0f;
		m_viewport.Width = static_cast<float>(ClientWidth);
		m_viewport.Height = static_cast<float>(ClientHeight);
		m_viewport.MinDepth = 0.0f;
		m_viewport.MaxDepth = 1.0f;

		// ScissorRectは、実際に描画してよい範囲を決める。
		// Viewportが変換先、ScissorRectが切り抜き範囲というイメージ。
		m_scissorRect.left = 0;
		m_scissorRect.top = 0;
		m_scissorRect.right = ClientWidth;
		m_scissorRect.bottom = ClientHeight;

	}

	void CreateMeshBuffers(){

		// 今回はキューブを8頂点と36個のIndexで描画する。
		// 同じ頂点をIndexBufferで再利用することで、頂点データの重複を減らす。
		const Vertex vertices[] = {

			{ { -0.5f, 0.5f, -0.5f }, { 1.0f, 0.0f, 0.0f, 1.0f } },
			{ { 0.5f, 0.5f, -0.5f }, { 0.0f, 1.0f, 0.0f, 1.0f } },
			{ { 0.5f, -0.5f, -0.5f }, { 0.0f, 0.0f, 1.0f, 1.0f } },
			{ { -0.5f, -0.5f, -0.5f }, { 1.0f, 1.0f, 0.0f, 1.0f } },
			{ { -0.5f, 0.5f, 0.5f }, { 1.0f, 0.0f, 1.0f, 1.0f } },
			{ { 0.5f, 0.5f, 0.5f }, { 0.0f, 1.0f, 1.0f, 1.0f } },
			{ { 0.5f, -0.5f, 0.5f }, { 1.0f, 0.5f, 0.0f, 1.0f } },
			{ { -0.5f, -0.5f, 0.5f }, { 0.5f, 0.5f, 1.0f, 1.0f } }

		};

		const uint16_t indices[] = {

			0, 1, 2,
			0, 2, 3,
			4, 6, 5,
			4, 7, 6,
			4, 5, 1,
			4, 1, 0,
			3, 2, 6,
			3, 6, 7,
			1, 5, 6,
			1, 6, 2,
			4, 0, 3,
			4, 3, 7

		};

		const UINT vertexBufferSize = sizeof(vertices);
		const UINT indexBufferSize = sizeof(indices);

		// Upload HeapはCPUから書き込みやすいメモリ。
		// 最初の実装では簡単さを優先して、VertexBufferとIndexBufferをここに直接作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// VertexBufferは通常のバッファリソースとして作る。
		// テクスチャではないので、DimensionはBUFFER、FormatはUNKNOWNにする。
		D3D12_RESOURCE_DESC vertexResourceDesc{};
		vertexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		vertexResourceDesc.Alignment = 0;
		vertexResourceDesc.Width = vertexBufferSize;
		vertexResourceDesc.Height = 1;
		vertexResourceDesc.DepthOrArraySize = 1;
		vertexResourceDesc.MipLevels = 1;
		vertexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		vertexResourceDesc.SampleDesc.Count = 1;
		vertexResourceDesc.SampleDesc.Quality = 0;
		vertexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		vertexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		// Heapの設定とResourceの設定をまとめて渡し、VertexBuffer用のリソースを作る。
		// Upload Heapなので、初期状態はCPUから読めるGENERIC_READにしている。
		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&vertexResourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&m_vertexBuffer)), "CreateCommittedResource VertexBuffer");

		// Mapすると、CPU側からGPUリソースの中身へ書き込める。
		// 今回は頂点データを一度コピーしたら終わりなので、コピー後にUnmapする。
		void* mappedData = nullptr;
		ThrowIfFailed(m_vertexBuffer->Map(0, nullptr, &mappedData), "VertexBuffer Map");
		std::memcpy(mappedData, vertices, vertexBufferSize);
		m_vertexBuffer->Unmap(0, nullptr);

		// 描画時にVertexBufferをCommandListへ渡すためのViewを作る。
		// BufferLocationはGPUから見たバッファの先頭アドレス。
		m_vertexBufferView.BufferLocation = m_vertexBuffer->GetGPUVirtualAddress();
		m_vertexBufferView.SizeInBytes = vertexBufferSize;
		m_vertexBufferView.StrideInBytes = sizeof(Vertex);

		// IndexBufferも通常のバッファリソースとして作る。
		// uint16_tのIndexを使うので、描画時のFormatはR16_UINTにする。
		D3D12_RESOURCE_DESC indexResourceDesc{};
		indexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		indexResourceDesc.Alignment = 0;
		indexResourceDesc.Width = indexBufferSize;
		indexResourceDesc.Height = 1;
		indexResourceDesc.DepthOrArraySize = 1;
		indexResourceDesc.MipLevels = 1;
		indexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		indexResourceDesc.SampleDesc.Count = 1;
		indexResourceDesc.SampleDesc.Quality = 0;
		indexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		indexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&indexResourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&m_indexBuffer)), "CreateCommittedResource IndexBuffer");

		mappedData = nullptr;
		ThrowIfFailed(m_indexBuffer->Map(0, nullptr, &mappedData), "IndexBuffer Map");
		std::memcpy(mappedData, indices, indexBufferSize);
		m_indexBuffer->Unmap(0, nullptr);

		// 描画時にIndexBufferをCommandListへ渡すためのViewを作る。
		m_indexBufferView.BufferLocation = m_indexBuffer->GetGPUVirtualAddress();
		m_indexBufferView.SizeInBytes = indexBufferSize;
		m_indexBufferView.Format = DXGI_FORMAT_R16_UINT;

	}

	void CreateConstantBuffer(){

		// ConstantBufferは256バイト境界に合わせる必要がある。
		// 今回の行列データは64バイトだが、Resource自体は256バイトに切り上げて作る。
		const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;

		// CPUから毎フレーム行列を書き込むので、Upload Heapに作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// ConstantBufferもBufferリソースとして作る。
		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = constantBufferSize;
		resourceDesc.Height = 1;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&m_constantBuffer)), "CreateCommittedResource ConstantBuffer");

	}

	DirectX::XMMATRIX CreateWorldMatrix() const{

		// Transformのscale、rotation、positionをWorld行列にまとめる。
		// 今回はキューブ1つだけだが、今後モデルごとにTransformを持たせるための形にしておく。
		const DirectX::XMMATRIX scale = DirectX::XMMatrixScaling(
			m_cubeTransform.scale.x,
			m_cubeTransform.scale.y,
			m_cubeTransform.scale.z);

		const DirectX::XMMATRIX rotation = DirectX::XMMatrixRotationRollPitchYaw(
			m_cubeTransform.rotation.x,
			m_cubeTransform.rotation.y,
			m_cubeTransform.rotation.z);

		const DirectX::XMMATRIX translation = DirectX::XMMatrixTranslation(
			m_cubeTransform.position.x,
			m_cubeTransform.position.y,
			m_cubeTransform.position.z);

		return scale * rotation * translation;

	}

	DirectX::XMMATRIX CreateViewMatrix() const{

		// Cameraの位置、注視点、上方向からView行列を作る。
		// LookAtなので、eyeを動かしてもtargetを見続ける。
		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

		return DirectX::XMMatrixLookAtLH(eye, target, up);

	}

	DirectX::XMMATRIX CreateProjectionMatrix() const{

		// 画面の縦横比に合わせて透視投影行列を作る。
		const float aspectRatio = static_cast<float>(ClientWidth) / static_cast<float>(ClientHeight);

		return DirectX::XMMatrixPerspectiveFovLH(
			DirectX::XMConvertToRadians(m_camera.fovY),
			aspectRatio,
			m_camera.nearZ,
			m_camera.farZ);

	}

	void UpdateCamera(double deltaSeconds){

		const float moveSpeed = static_cast<float>(2.0 * deltaSeconds);
		DirectX::XMFLOAT3 move{};

		if (InputManager::IsKeyDown('W')){

			move.z += moveSpeed;

		}

		if (InputManager::IsKeyDown('S')){

			move.z -= moveSpeed;

		}

		if (InputManager::IsKeyDown('A')){

			move.x -= moveSpeed;

		}

		if (InputManager::IsKeyDown('D')){

			move.x += moveSpeed;

		}

		if (InputManager::IsKeyDown('Q')){

			move.y += moveSpeed;

		}

		if (InputManager::IsKeyDown('E')){

			move.y -= moveSpeed;

		}

		m_camera.eye.x += move.x;
		m_camera.eye.y += move.y;
		m_camera.eye.z += move.z;
		m_camera.target.x += move.x;
		m_camera.target.y += move.y;
		m_camera.target.z += move.z;

	}

	void UpdateConstantBuffer(){

		const DirectX::XMMATRIX world = CreateWorldMatrix();
		const DirectX::XMMATRIX view = CreateViewMatrix();
		const DirectX::XMMATRIX projection = CreateProjectionMatrix();

		// HLSLへ渡す前に転置する。
		// DirectXMathの行列とHLSLの行列の並び方を合わせるため。
		SceneConstantBuffer constantBuffer{};
		DirectX::XMStoreFloat4x4(
			&constantBuffer.worldViewProjection,
			DirectX::XMMatrixTranspose(world * view * projection));

		void* mappedData = nullptr;
		ThrowIfFailed(m_constantBuffer->Map(0, nullptr, &mappedData), "ConstantBuffer Map");
		std::memcpy(mappedData, &constantBuffer, sizeof(constantBuffer));
		m_constantBuffer->Unmap(0, nullptr);

	}

	void WaitForGpu(){

		const uint64_t signalValue = m_fenceValue;
		ThrowIfFailed(m_commandQueue->Signal(m_fence.Get(), signalValue), "CommandQueue Signal");

		++m_fenceValue;

		if (m_fence->GetCompletedValue() < signalValue){

			ThrowIfFailed(m_fence->SetEventOnCompletion(signalValue, m_fenceEvent), "Fence SetEventOnCompletion");
			WaitForSingleObject(m_fenceEvent, INFINITE);

		}

	}

	ComPtr<IDXGIFactory6> m_factory;
	ComPtr<ID3D12Device> m_device;
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	ComPtr<IDXGISwapChain3> m_swapChain;
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	ComPtr<ID3D12DescriptorHeap> m_dsvHeap;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_renderTargets;
	ComPtr<ID3D12Resource> m_depthBuffer;
	ComPtr<ID3D12CommandAllocator> m_commandAllocator;
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	ComPtr<ID3D12Fence> m_fence;
	ComPtr<ID3D12RootSignature> m_rootSignature;
	ComPtr<ID3D12PipelineState> m_pipelineState;
	ComPtr<ID3D12Resource> m_vertexBuffer;
	ComPtr<ID3D12Resource> m_indexBuffer;
	ComPtr<ID3D12Resource> m_constantBuffer;
	std::vector<uint8_t> m_vertexShader;
	std::vector<uint8_t> m_pixelShader;
	D3D12_VERTEX_BUFFER_VIEW m_vertexBufferView{};
	D3D12_INDEX_BUFFER_VIEW m_indexBufferView{};
	D3D12_VIEWPORT m_viewport{};
	D3D12_RECT m_scissorRect{};
	Transform m_cubeTransform;
	Camera m_camera;
	HANDLE m_fenceEvent = nullptr;
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	UINT m_rtvDescriptorSize = 0;
	UINT m_frameIndex = 0;
	uint64_t m_fenceValue = 0;

};

int Run(int commandShow){

	HWND hwnd = CreateMainWindow();
	if (hwnd == nullptr){

		return -1;

	}

	D3D12Renderer renderer;

#ifdef _DEBUG
	try{

#endif
		renderer.Initialize(hwnd);

		ShowWindow(hwnd, commandShow);

		using Clock = std::chrono::steady_clock;
		TimeManager::Reset();
		TimeManager::SetFixedDeltaTime(1.0 / 60.0);

		auto previousTime = Clock::now();
		FpsCounter fpsCounter;

		MSG message{};
		while (message.message != WM_QUIT){

			if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)){

				TranslateMessage(&message);
				DispatchMessage(&message);

			}
			else{

				const auto currentTime = Clock::now();
				const auto deltaTime = currentTime - previousTime;
				previousTime = currentTime;

				const auto deltaTimeNs = std::chrono::duration_cast<std::chrono::nanoseconds>(deltaTime);
				const double deltaSeconds = std::chrono::duration<double>(deltaTimeNs).count();

				TimeManager::Update(deltaSeconds);
				InputManager::Update();

				if (InputManager::IsKeyPressed(VK_ESCAPE)){

					PostQuitMessage(0);
					continue;

				}

				renderer.Update(TimeManager::DeltaTime());
				renderer.Render();

				if (fpsCounter.Update(TimeManager::DeltaTime())){

					std::wstringstream titleStream;
					titleStream
						<< WindowTitle
						<< L" FPS: "
						<< static_cast<int>(fpsCounter.Fps());

					SetWindowTextW(hwnd, titleStream.str().c_str());

				}

			}

		}

		renderer.Shutdown();

		return static_cast<int>(message.wParam);
#ifdef _DEBUG

	}
	catch (const std::exception& exception){

		renderer.Shutdown();
		MessageBoxA(nullptr, exception.what(), "Application Error", MB_OK | MB_ICONERROR);
		return -1;

	}
#endif

}

#ifdef _DEBUG
int main(){

	return Run(SW_SHOWDEFAULT);

}
#else
int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int commandShow){

	return Run(commandShow);

}
#endif














