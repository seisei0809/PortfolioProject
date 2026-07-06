#pragma once

#include "GameTypes.h"

#include <d3d12.h>
#include <wrl/client.h>

#include <array>
#include <cstddef>
#include <cstdint>
#include <vector>

class PipelineStateManager{

public:
	struct BuildSettings{

		ID3D12RootSignature* rootSignature = nullptr;
		const std::uint8_t* vertexShaderData = nullptr;
		size_t vertexShaderSize = 0;
		const std::uint8_t* instancedVertexShaderData = nullptr;
		size_t instancedVertexShaderSize = 0;
		const std::uint8_t* shadowVertexShaderData = nullptr;
		size_t shadowVertexShaderSize = 0;
		const std::uint8_t* instancedShadowVertexShaderData = nullptr;
		size_t instancedShadowVertexShaderSize = 0;
		const std::uint8_t* fullscreenVertexShaderData = nullptr;
		size_t fullscreenVertexShaderSize = 0;
		const std::uint8_t* pixelShaderData = nullptr;
		size_t pixelShaderSize = 0;
		const std::uint8_t* normalPixelShaderData = nullptr;
		size_t normalPixelShaderSize = 0;
		const std::uint8_t* fullscreenPixelShaderData = nullptr;
		size_t fullscreenPixelShaderSize = 0;
		const std::uint8_t* particleVertexShaderData = nullptr;
		size_t particleVertexShaderSize = 0;
		const std::uint8_t* particlePixelShaderData = nullptr;
		size_t particlePixelShaderSize = 0;
		const std::uint8_t* bloomExtractPixelShaderData = nullptr;
		size_t bloomExtractPixelShaderSize = 0;
		const std::uint8_t* bloomBlurPixelShaderData = nullptr;
		size_t bloomBlurPixelShaderSize = 0;
		const std::uint8_t* bloomCompositePixelShaderData = nullptr;
		size_t bloomCompositePixelShaderSize = 0;
		DXGI_FORMAT colorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
		DXGI_FORMAT sceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
		DXGI_FORMAT depthBufferFormat = DXGI_FORMAT_D32_FLOAT;
		const D3D12_INPUT_ELEMENT_DESC* inputElements = nullptr;
		UINT inputElementCount = 0;
		const D3D12_INPUT_ELEMENT_DESC* instancedInputElements = nullptr;
		UINT instancedInputElementCount = 0;
		const D3D12_INPUT_ELEMENT_DESC* particleInputElements = nullptr;
		UINT particleInputElementCount = 0;

	};

	void Initialize(ID3D12Device* device, const BuildSettings& settings);

	ID3D12PipelineState* GetPipelineState(RenderMode renderMode, BlendMode blendMode) const;

	ID3D12PipelineState* GetInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const;

	ID3D12PipelineState* GetShadowPipelineState() const;

	ID3D12PipelineState* GetInstancedShadowPipelineState() const;

	ID3D12PipelineState* GetFullscreenPipelineState() const;

	ID3D12PipelineState* GetBloomExtractPipelineState() const;

	ID3D12PipelineState* GetBloomBlurPipelineState() const;

	ID3D12PipelineState* GetBloomCompositePipelineState() const;

	ID3D12PipelineState* GetParticlePipelineState() const;

private:
	void CreatePipelineStates();

	void CreateShadowPipelineState();

	void CreateInstancedShadowPipelineState();

	void CreateFullscreenPipelineState();

	void CreateBloomPipelineStates();

	void CreateParticlePipelineState();

	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateFullscreenPipelineState(
		const std::uint8_t* pixelShaderData,
		size_t pixelShaderSize,
		DXGI_FORMAT renderTargetFormat,
		const char* label) const;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateBasePipelineStateDesc(RenderMode renderMode) const;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateInstancedBasePipelineStateDesc(RenderMode renderMode) const;

	D3D12_BLEND_DESC CreateOpaqueBlendDesc() const;

	D3D12_BLEND_DESC CreateTransparentBlendDesc() const;

	D3D12_BLEND_DESC CreateAdditiveBlendDesc() const;

	Microsoft::WRL::ComPtr<ID3D12Device> m_device;
	BuildSettings m_settings{};
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_inputElements;
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_instancedInputElements;
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_particleInputElements;
	std::array<
		std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 2>,
		2> m_pipelineStates{};
	std::array<
		std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 2>,
		2> m_instancedPipelineStates{};
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_shadowPipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_instancedShadowPipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_fullscreenPipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomExtractPipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomBlurPipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomCompositePipelineState;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_particlePipelineState;

};


