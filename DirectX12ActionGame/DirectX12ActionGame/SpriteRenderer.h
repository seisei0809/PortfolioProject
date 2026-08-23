#pragma once

#include "BitmapFont.h"

#include <d3d12.h>
#include <wrl/client.h>

#include <cstddef>
#include <cstdint>
#include <string>
#include <vector>

enum class TextHorizontalAlignment{

	Left,
	Center,
	Right

};

struct SpriteDrawData{

	UINT textureIndex = InvalidTextureIndex;
	DirectX::XMFLOAT2 position = { 0.0f, 0.0f };
	DirectX::XMFLOAT2 size = { 0.0f, 0.0f };
	DirectX::XMFLOAT2 origin = { 0.0f, 0.0f };
	DirectX::XMFLOAT4 uvRect = { 0.0f, 0.0f, 1.0f, 1.0f };
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	float rotation = 0.0f;
	float layer = 0.0f;

};

struct TextDrawData{

	std::string text;
	DirectX::XMFLOAT2 position = { 0.0f, 0.0f };
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	float scale = 1.0f;
	float layer = 0.0f;
	TextHorizontalAlignment alignment = TextHorizontalAlignment::Left;

};

class SpriteRenderer{

public:
	void Initialize(
		ID3D12Device* device,
		DXGI_FORMAT renderTargetFormat,
		UINT frameCount,
		UINT maximumSpriteCount);

	void BeginFrame(float viewportWidth, float viewportHeight);

	void DrawSprite(const SpriteDrawData& drawData);

	void DrawText(
		const BitmapFont& font,
		UINT fontTextureIndex,
		const TextDrawData& drawData);

	DirectX::XMFLOAT2 MeasureText(
		const BitmapFont& font,
		const std::string& text,
		float scale) const;

	void Upload(UINT frameIndex);

	void Render(
		ID3D12GraphicsCommandList* commandList,
		UINT frameIndex,
		ID3D12DescriptorHeap* textureDescriptorHeap,
		D3D12_GPU_DESCRIPTOR_HANDLE textureHeapStart,
		UINT textureDescriptorSize);

	void Shutdown();

private:
	struct SpriteVertex{

		float position[2];
		float color[4];
		float texcoord[2];

	};

	struct SpriteCommand{

		SpriteDrawData drawData;

	};

	struct SpriteBatch{

		UINT textureIndex = InvalidTextureIndex;
		UINT startVertex = 0;
		UINT vertexCount = 0;

	};

	void CreateRootSignature(ID3D12Device* device);

	void CreatePipelineState(
		ID3D12Device* device,
		DXGI_FORMAT renderTargetFormat);

	void CreateVertexBuffers(
		ID3D12Device* device,
		UINT frameCount,
		UINT maximumSpriteCount);

	void BuildVertices();

	void AppendSpriteVertices(const SpriteDrawData& drawData);

	float MeasureLineWidth(
		const BitmapFont& font,
		const std::u32string& codePoints,
		size_t startIndex,
		size_t endIndex,
		float scale) const;

	Microsoft::WRL::ComPtr<ID3D12RootSignature> m_rootSignature;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_pipelineState;
	std::vector<Microsoft::WRL::ComPtr<ID3D12Resource>> m_vertexBuffers;
	std::vector<SpriteVertex*> m_mappedVertices;
	std::vector<D3D12_VERTEX_BUFFER_VIEW> m_vertexBufferViews;
	std::vector<SpriteCommand> m_commands;
	std::vector<SpriteVertex> m_vertices;
	std::vector<SpriteBatch> m_batches;
	UINT m_maximumSpriteCount = 0;
	float m_viewportWidth = 0.0f;
	float m_viewportHeight = 0.0f;

};
