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
		const std::uint8_t* pixelShaderData = nullptr;
		size_t pixelShaderSize = 0;
		DXGI_FORMAT colorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
		DXGI_FORMAT depthBufferFormat = DXGI_FORMAT_D32_FLOAT;
		const D3D12_INPUT_ELEMENT_DESC* inputElements = nullptr;
		UINT inputElementCount = 0;

	};

	void Initialize(ID3D12Device* device, const BuildSettings& settings);

	ID3D12PipelineState* GetPipelineState(BlendMode blendMode) const;

private:
	void CreatePipelineStates();

	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateBasePipelineStateDesc() const;

	D3D12_BLEND_DESC CreateOpaqueBlendDesc() const;

	D3D12_BLEND_DESC CreateTransparentBlendDesc() const;

	Microsoft::WRL::ComPtr<ID3D12Device> m_device;
	BuildSettings m_settings{};
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_inputElements;
	std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 2> m_pipelineStates{};

};
