#pragma once

#include "GameTypes.h"

/// <summary>
/// PipelineStateManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class PipelineStateManager {
public:
	/// <summary>
	/// BuildSettingsで受け渡すDataをまとめる構造体。
	/// </summary>
	struct BuildSettings {

		// Root Signatureを保持する。
		ID3D12RootSignature *rootSignature = nullptr;
		// Vertex Shader Dataを保持する。
		const std::uint8_t *vertexShaderData = nullptr;
		// Vertex Shader Sizeを保持する。
		size_t vertexShaderSize = 0;
		// Instanced Vertex Shader Dataを保持する。
		const std::uint8_t *instancedVertexShaderData = nullptr;
		// Instanced Vertex Shader Sizeを保持する。
		size_t instancedVertexShaderSize = 0;
		// Skinned Vertex Shader Dataを保持する。
		const std::uint8_t *skinnedVertexShaderData = nullptr;
		// Skinned Vertex Shader Sizeを保持する。
		size_t skinnedVertexShaderSize = 0;
		// Skinned Instanced Vertex Shader Dataを保持する。
		const std::uint8_t *skinnedInstancedVertexShaderData = nullptr;
		// Skinned Instanced Vertex Shader Sizeを保持する。
		size_t skinnedInstancedVertexShaderSize = 0;
		// Shadow Vertex Shader Dataを保持する。
		const std::uint8_t *shadowVertexShaderData = nullptr;
		// Shadow Vertex Shader Sizeを保持する。
		size_t shadowVertexShaderSize = 0;
		// Alphaを検査するShadow Pixel Shader Dataを保持する。
		const std::uint8_t *shadowPixelShaderData = nullptr;
		// Shadow Pixel ShaderのByte数を保持する。
		size_t shadowPixelShaderSize = 0;
		// Instanced Shadow Vertex Shader Dataを保持する。
		const std::uint8_t *instancedShadowVertexShaderData = nullptr;
		// Instanced Shadow Vertex Shader Sizeを保持する。
		size_t instancedShadowVertexShaderSize = 0;
		// Skinned Shadow Vertex Shader Dataを保持する。
		const std::uint8_t *skinnedShadowVertexShaderData = nullptr;
		// Skinned Shadow Vertex Shader Sizeを保持する。
		size_t skinnedShadowVertexShaderSize = 0;
		// Skinned Instanced Shadow Vertex Shader Dataを保持する。
		const std::uint8_t *skinnedInstancedShadowVertexShaderData = nullptr;
		// Skinned Instanced Shadow Vertex Shader Sizeを保持する。
		size_t skinnedInstancedShadowVertexShaderSize = 0;
		// Fullscreen Vertex Shader Dataを保持する。
		const std::uint8_t *fullscreenVertexShaderData = nullptr;
		// Fullscreen Vertex Shader Sizeを保持する。
		size_t fullscreenVertexShaderSize = 0;
		// Pixel Shader Dataを保持する。
		const std::uint8_t *pixelShaderData = nullptr;
		// Pixel Shader Sizeを保持する。
		size_t pixelShaderSize = 0;
		// Normal Pixel Shader Dataを保持する。
		const std::uint8_t *normalPixelShaderData = nullptr;
		// Normal Pixel Shader Sizeを保持する。
		size_t normalPixelShaderSize = 0;
		// Fullscreen Pixel Shader Dataを保持する。
		const std::uint8_t *fullscreenPixelShaderData = nullptr;
		// Fullscreen Pixel Shader Sizeを保持する。
		size_t fullscreenPixelShaderSize = 0;
		// Particle Vertex Shader Dataを保持する。
		const std::uint8_t *particleVertexShaderData = nullptr;
		// Particle Vertex Shader Sizeを保持する。
		size_t particleVertexShaderSize = 0;
		// Particle Pixel Shader Dataを保持する。
		const std::uint8_t *particlePixelShaderData = nullptr;
		// Particle Pixel Shader Sizeを保持する。
		size_t particlePixelShaderSize = 0;
		// Bloom Extract Pixel Shader Dataを保持する。
		const std::uint8_t *bloomExtractPixelShaderData = nullptr;
		// Bloom Extract Pixel Shader Sizeを保持する。
		size_t bloomExtractPixelShaderSize = 0;
		// Bloom Blur Pixel Shader Dataを保持する。
		const std::uint8_t *bloomBlurPixelShaderData = nullptr;
		// Bloom Blur Pixel Shader Sizeを保持する。
		size_t bloomBlurPixelShaderSize = 0;
		// Bloom Composite Pixel Shader Dataを保持する。
		const std::uint8_t *bloomCompositePixelShaderData = nullptr;
		// Bloom Composite Pixel Shader Sizeを保持する。
		size_t bloomCompositePixelShaderSize = 0;
		// Color Buffer Formatを保持する。
		DXGI_FORMAT colorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
		// Scene Color Formatを保持する。
		DXGI_FORMAT sceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
		// Depth Buffer Formatを保持する。
		DXGI_FORMAT depthBufferFormat = DXGI_FORMAT_D32_FLOAT;
		// Input Elementsを保持する。
		const D3D12_INPUT_ELEMENT_DESC *inputElements = nullptr;
		// Input Element Countを保持する。
		UINT inputElementCount = 0;
		// Instanced Input Elementsを保持する。
		const D3D12_INPUT_ELEMENT_DESC *instancedInputElements = nullptr;
		// Instanced Input Element Countを保持する。
		UINT instancedInputElementCount = 0;
		// Skinned Input Elementsを保持する。
		const D3D12_INPUT_ELEMENT_DESC *skinnedInputElements = nullptr;
		// Skinned Input Element Countを保持する。
		UINT skinnedInputElementCount = 0;
		// Skinned Instanced Input Elementsを保持する。
		const D3D12_INPUT_ELEMENT_DESC *skinnedInstancedInputElements = nullptr;
		// Skinned Instanced Input Element Countを保持する。
		UINT skinnedInstancedInputElementCount = 0;
		// Particle Input Elementsを保持する。
		const D3D12_INPUT_ELEMENT_DESC *particleInputElements = nullptr;
		// Particle Input Element Countを保持する。
		UINT particleInputElementCount = 0;

	};
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="settings">Initializeへ適用する設定Data</param>
	void Initialize(ID3D12Device *device, const BuildSettings &settings);
	/// <summary>
	/// Pipeline Stateを取得する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したPipeline Stateを返す。</returns>
	ID3D12PipelineState *GetPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// Instanced Pipeline Stateを取得する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したInstanced Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// Skinned Pipeline Stateを取得する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したSkinned Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// Skinned Instanced Pipeline Stateを取得する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したSkinned Instanced Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// Shadow Pipeline Stateを取得する。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したShadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Instanced Shadow Pipeline Stateを取得する。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したInstanced Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetInstancedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Skinned Shadow Pipeline Stateを取得する。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したSkinned Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Skinned Instanced Shadow Pipeline Stateを取得する。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したSkinned Instanced Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedInstancedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Fullscreen Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したFullscreen Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetFullscreenPipelineState() const;
	/// <summary>
	/// Bloom Extract Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したBloom Extract Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomExtractPipelineState() const;
	/// <summary>
	/// Bloom Blur Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したBloom Blur Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomBlurPipelineState() const;
	/// <summary>
	/// Bloom Composite Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したBloom Composite Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomCompositePipelineState() const;
	/// <summary>
	/// Particle Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したParticle Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetParticlePipelineState() const;
	/// <summary>
	/// アルファ合成のParticle Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したアルファ合成のParticle Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetParticleAlphaPipelineState() const;
	/// <summary>
	/// Physics Debug Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したPhysics Debug Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetPhysicsDebugPipelineState() const;
	/// <summary>
	/// Custom Fullscreen Pipeline Stateを生成する。
	/// </summary>
	/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="hdrTarget">HDR SceneColorへ出力する場合はtrue</param>
	/// <param name="blendMode">出力先との合成方法</param>
	/// <returns>生成したPipeline Stateを返す。</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateCustomFullscreenPipelineState(
	    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, bool hdrTarget = false,
	    BlendMode blendMode = BlendMode::Opaque) const;
	/// <summary>
	/// Custom Model Pipeline Stateを生成する。
	/// </summary>
	/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>生成したPipeline Stateを返す。</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateCustomModelPipelineState(const std::uint8_t *pixelShaderData,
	                                                                           size_t pixelShaderSize, bool useSkinning,
	                                                                           bool useInstancing,
	                                                                           BlendMode blendMode) const;

private:
	/// <summary>
	/// Pipeline Statesを生成する。
	/// </summary>
	void CreatePipelineStates();
	/// <summary>
	/// Shadow Pipeline Stateを生成する。
	/// </summary>
	void CreateShadowPipelineState();
	/// <summary>
	/// Instanced Shadow Pipeline Stateを生成する。
	/// </summary>
	void CreateInstancedShadowPipelineState();
	/// <summary>
	/// Skinned Shadow Pipeline Stateを生成する。
	/// </summary>
	void CreateSkinnedShadowPipelineState();
	/// <summary>
	/// Skinned Instanced Shadow Pipeline Stateを生成する。
	/// </summary>
	void CreateSkinnedInstancedShadowPipelineState();
	/// <summary>
	/// Fullscreen Pipeline Stateを生成する。
	/// </summary>
	void CreateFullscreenPipelineState();
	/// <summary>
	/// Bloom Pipeline Statesを生成する。
	/// </summary>
	void CreateBloomPipelineStates();
	/// <summary>
	/// Particle Pipeline Stateを生成する。
	/// </summary>
	void CreateParticlePipelineState();
	/// <summary>
	/// Physics Debug Pipeline Stateを生成する。
	/// </summary>
	void CreatePhysicsDebugPipelineState();
	/// <summary>
	/// Fullscreen Pipeline Stateを生成する。
	/// </summary>
	/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	/// <param name="label">診断表示に使う項目名</param>
	/// <param name="blendMode">出力先との合成方法</param>
	/// <returns>生成したPipeline Stateを返す。</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateFullscreenPipelineState(
	    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, DXGI_FORMAT renderTargetFormat, const char *label,
	    BlendMode blendMode = BlendMode::Opaque) const;
	/// <summary>
	/// Base Pipeline State Descを生成する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>生成したBase Pipeline State Descを返す。</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// Instanced Base Pipeline State Descを生成する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>生成したInstanced Base Pipeline State Descを返す。</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateInstancedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// Skinned Base Pipeline State Descを生成する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>生成したSkinned Base Pipeline State Descを返す。</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateSkinnedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// Skinned Instanced Base Pipeline State Descを生成する。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>生成したSkinned Instanced Base Pipeline State Descを返す。</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateSkinnedInstancedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// Opaque Blend Descを生成する。
	/// </summary>
	/// <returns>生成したOpaque Blend Descを返す。</returns>
	D3D12_BLEND_DESC CreateOpaqueBlendDesc() const;
	/// <summary>
	/// Transparent Blend Descを生成する。
	/// </summary>
	/// <returns>生成したTransparent Blend Descを返す。</returns>
	D3D12_BLEND_DESC CreateTransparentBlendDesc() const;
	/// <summary>
	/// Additive Blend Descを生成する。
	/// </summary>
	/// <returns>生成したAdditive Blend Descを返す。</returns>
	D3D12_BLEND_DESC CreateAdditiveBlendDesc() const;

	// Deviceを保持する。
	Microsoft::WRL::ComPtr<ID3D12Device> m_device;
	// Settingsを保持する。
	BuildSettings m_settings{};
	// Input Elementsを保持する。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_inputElements;
	// Instanced Input Elementsを保持する。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_instancedInputElements;
	// Skinned Input Elementsを保持する。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_skinnedInputElements;
	// Skinned Instanced Input Elementsを保持する。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_skinnedInstancedInputElements;
	// Particle Input Elementsを保持する。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_particleInputElements;
	std::array<std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 3>,
	           // Pipeline Statesを保持する。
	           2>
	    m_pipelineStates{};
	std::array<std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 3>,
	           // Instanced Pipeline Statesを保持する。
	           2>
	    m_instancedPipelineStates{};
	std::array<std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 3>,
	           // Skinned Pipeline Statesを保持する。
	           2>
	    m_skinnedPipelineStates{};
	std::array<std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 3>,
	           // Skinned Instanced Pipeline Statesを保持する。
	           2>
	    m_skinnedInstancedPipelineStates{};
	// Shadow Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_shadowPipelineState;
	// Instanced Shadow Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_instancedShadowPipelineState;
	// 切り抜きのない通常Meshの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueShadowPipelineState;
	// 切り抜きのないInstanced Meshの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueInstancedShadowPipelineState;
	// Skinned Shadow Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_skinnedShadowPipelineState;
	// Skinned Instanced Shadow Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_skinnedInstancedShadowPipelineState;
	// 切り抜きを使わないSkinned Modelの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueSkinnedShadowPipelineState;
	// 切り抜きを使わないSkinned Instanceの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueSkinnedInstancedShadowPipelineState;
	// Fullscreen Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_fullscreenPipelineState;
	// Bloom Extract Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomExtractPipelineState;
	// Bloom Blur Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomBlurPipelineState;
	// Bloom Composite Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomCompositePipelineState;
	// Particle Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_particlePipelineState;
	// アルファ合成のParticle Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_particleAlphaPipelineState;
	// Physics Debug Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_physicsDebugPipelineState;

};
