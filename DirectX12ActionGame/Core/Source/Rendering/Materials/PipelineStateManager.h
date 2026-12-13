#pragma once

#include "MeshTypes.h"
#include "PipelineVariant.h"

/// <summary>
/// ShaderとBlendの組み合わせごとにPipeline Stateを作り、同じ組み合わせは作り直さず使い回す。
/// </summary>
class PipelineStateManager {
public:
	/// <summary>
	/// Pipeline Stateの作成に使うRoot SignatureとShaderのCSO。
	/// </summary>
	struct BuildSettings {

		// Modelの描画のRoot Signatureを借りて保持する。Rendererが所有する。
		ID3D12RootSignature *rootSignature = nullptr;
		// 通常の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *vertexShaderData = nullptr;
		// 通常の頂点ShaderのCSOのバイト数。
		size_t vertexShaderSize = 0;
		// Instancingの頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *instancedVertexShaderData = nullptr;
		// Instancingの頂点ShaderのCSOのバイト数。
		size_t instancedVertexShaderSize = 0;
		// Skinningの頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *skinnedVertexShaderData = nullptr;
		// Skinningの頂点ShaderのCSOのバイト数。
		size_t skinnedVertexShaderSize = 0;
		// SkinningとInstancingの頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *skinnedInstancedVertexShaderData = nullptr;
		// SkinningとInstancingの頂点ShaderのCSOのバイト数。
		size_t skinnedInstancedVertexShaderSize = 0;
		// 影の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *shadowVertexShaderData = nullptr;
		// 影の頂点ShaderのCSOのバイト数。
		size_t shadowVertexShaderSize = 0;
		// Alphaを検査するShadow Pixel Shader Dataを保持する。
		const std::uint8_t *shadowPixelShaderData = nullptr;
		// Shadow Pixel ShaderのByte数を保持する。
		size_t shadowPixelShaderSize = 0;
		// Instancingの影の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *instancedShadowVertexShaderData = nullptr;
		// Instancingの影の頂点ShaderのCSOのバイト数。
		size_t instancedShadowVertexShaderSize = 0;
		// Skinningの影の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *skinnedShadowVertexShaderData = nullptr;
		// Skinningの影の頂点ShaderのCSOのバイト数。
		size_t skinnedShadowVertexShaderSize = 0;
		// SkinningとInstancingの影の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *skinnedInstancedShadowVertexShaderData = nullptr;
		// SkinningとInstancingの影の頂点ShaderのCSOのバイト数。
		size_t skinnedInstancedShadowVertexShaderSize = 0;
		// 全画面の三角形の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *fullscreenVertexShaderData = nullptr;
		// 全画面の三角形の頂点ShaderのCSOのバイト数。
		size_t fullscreenVertexShaderSize = 0;
		// 標準の照明のPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *pixelShaderData = nullptr;
		// 標準の照明のPixel ShaderのCSOのバイト数。
		size_t pixelShaderSize = 0;
		// 法線のDebug表示のPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *normalPixelShaderData = nullptr;
		// 法線のDebug表示のPixel ShaderのCSOのバイト数。
		size_t normalPixelShaderSize = 0;
		// 画面へ写すPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *fullscreenPixelShaderData = nullptr;
		// 画面へ写すPixel ShaderのCSOのバイト数。
		size_t fullscreenPixelShaderSize = 0;
		// 粒の頂点ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *particleVertexShaderData = nullptr;
		// 粒の頂点ShaderのCSOのバイト数。
		size_t particleVertexShaderSize = 0;
		// 粒のPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *particlePixelShaderData = nullptr;
		// 粒のPixel ShaderのCSOのバイト数。
		size_t particlePixelShaderSize = 0;
		// Bloomの抜き出しのPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *bloomExtractPixelShaderData = nullptr;
		// Bloomの抜き出しのPixel ShaderのCSOのバイト数。
		size_t bloomExtractPixelShaderSize = 0;
		// BloomのぼかしのPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *bloomBlurPixelShaderData = nullptr;
		// BloomのぼかしのPixel ShaderのCSOのバイト数。
		size_t bloomBlurPixelShaderSize = 0;
		// Bloomの合成のPixel ShaderのCSOの先頭。呼出し側が所有し、Initializeの間だけ借りる。
		const std::uint8_t *bloomCompositePixelShaderData = nullptr;
		// Bloomの合成のPixel ShaderのCSOのバイト数。
		size_t bloomCompositePixelShaderSize = 0;
		// 画面へ出すBack Bufferの形式。
		DXGI_FORMAT colorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
		// 場面を描くHDRの色の形式。
		DXGI_FORMAT sceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
		// 場面の深度Bufferの形式（深度とステンシル）。
		DXGI_FORMAT depthBufferFormat = DXGI_FORMAT_D32_FLOAT_S8X24_UINT;
		// 影の深度の形式。
		DXGI_FORMAT shadowDepthFormat = DXGI_FORMAT_D32_FLOAT;
		// 通常の頂点の入力の並びの先頭。Initializeで複製する。
		const D3D12_INPUT_ELEMENT_DESC *inputElements = nullptr;
		// 通常の頂点の入力の数。
		UINT inputElementCount = 0;
		// Instancingの頂点の入力の並びの先頭。Initializeで複製する。
		const D3D12_INPUT_ELEMENT_DESC *instancedInputElements = nullptr;
		// Instancingの頂点の入力の数。
		UINT instancedInputElementCount = 0;
		// Skinningの頂点の入力の並びの先頭。Initializeで複製する。
		const D3D12_INPUT_ELEMENT_DESC *skinnedInputElements = nullptr;
		// Skinningの頂点の入力の数。
		UINT skinnedInputElementCount = 0;
		// SkinningとInstancingの頂点の入力の並びの先頭。Initializeで複製する。
		const D3D12_INPUT_ELEMENT_DESC *skinnedInstancedInputElements = nullptr;
		// SkinningとInstancingの頂点の入力の数。
		UINT skinnedInstancedInputElementCount = 0;
		// 粒の頂点の入力の並びの先頭。Initializeで複製する。
		const D3D12_INPUT_ELEMENT_DESC *particleInputElements = nullptr;
		// 粒の頂点の入力の数。
		UINT particleInputElementCount = 0;

	};
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="device">Resourceを作るDevice</param>
	/// <param name="settings">Back Bufferの形式などの起動設定</param>
	void Initialize(ID3D12Device *device, const BuildSettings &settings);
	/// <summary>
	/// 合成方法に合う、Modelの通常のPipeline Stateを返す。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したPipeline Stateを返す。</returns>
	ID3D12PipelineState *GetPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// 合成方法に合う、InstancingのPipeline Stateを返す。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したInstanced Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// 合成方法に合う、SkinningのPipeline Stateを返す。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したSkinned Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// 合成方法に合う、SkinningとInstancingのPipeline Stateを返す。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>取得したSkinned Instanced Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const;
	/// <summary>
	/// 影のPipeline Stateを返す。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したShadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Instancingの影のPipeline Stateを返す。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したInstanced Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetInstancedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// Skinningの影のPipeline Stateを返す。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したSkinned Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// SkinningとInstancingの影のPipeline Stateを返す。
	/// </summary>
	/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
	/// <returns>取得したSkinned Instanced Shadow Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetSkinnedInstancedShadowPipelineState(bool alphaCutout = true) const;
	/// <summary>
	/// 画面へ写すPipeline Stateを返す。
	/// </summary>
	/// <returns>取得したFullscreen Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetFullscreenPipelineState() const;
	/// <summary>
	/// Bloomで明るい所を抜き出すPipeline Stateを返す。
	/// </summary>
	/// <returns>取得したBloom Extract Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomExtractPipelineState() const;
	/// <summary>
	/// Bloomのぼかしの、Pipeline Stateを返す。
	/// </summary>
	/// <returns>取得したBloom Blur Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomBlurPipelineState() const;
	/// <summary>
	/// Bloomを場面へ足すPipeline Stateを返す。
	/// </summary>
	/// <returns>取得したBloom Composite Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetBloomCompositePipelineState() const;
	/// <summary>
	/// 合成方法に合う、粒のPipeline Stateを返す。
	/// </summary>
	/// <returns>取得したParticle Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetParticlePipelineState() const;
	/// <summary>
	/// アルファ合成のParticle Pipeline Stateを取得する。
	/// </summary>
	/// <returns>取得したアルファ合成のParticle Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetParticleAlphaPipelineState() const;
	/// <summary>
	/// 物理のDebug線のPipeline Stateを返す。
	/// </summary>
	/// <returns>取得したPhysics Debug Pipeline Stateを返す。</returns>
	ID3D12PipelineState *GetPhysicsDebugPipelineState() const;
	/// <summary>
	/// Custom Shaderの全画面効果のPipeline Stateを作る。
	/// </summary>
	/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="hdrTarget">HDR SceneColorへ出力する場合はtrue</param>
	/// <param name="blendMode">出力先との合成方法</param>
	/// <returns>作ったPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateCustomFullscreenPipelineState(
	    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, bool hdrTarget = false,
	    BlendMode blendMode = BlendMode::Opaque) const;
	/// <summary>
	/// 影の深度だけを書く、Custom Pixel Shaderの影用Pipeline Stateを生成する。
	/// </summary>
	/// <param name="pixelShaderData">影用Pixel ShaderのByte列</param>
	/// <param name="pixelShaderSize">影用Pixel ShaderのByte数</param>
	/// <param name="useSkinning">Skinningする場合はtrue</param>
	/// <param name="useInstancing">Instancingする場合はtrue</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateCustomShadowPipelineState(const std::uint8_t *pixelShaderData,
	                                                                            size_t pixelShaderSize, bool useSkinning,
	                                                                            bool useInstancing) const;
	/// <summary>
	/// Custom ShaderのModelのPipeline Stateを作る。
	/// </summary>
	/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <param name="depthTest">深度テストをするならtrue。falseなら手前の物に隠れた所にも描き、深度も書かない</param>
	/// <returns>作ったPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateCustomModelPipelineState(const std::uint8_t *pixelShaderData,
	                                                                           size_t pixelShaderSize, bool useSkinning,
	                                                                           bool useInstancing,
	                                                                           BlendMode blendMode, bool depthTest) const;
	/// <summary>
	/// モデル単体の深度だけを書くPipeline Stateを作る。
	/// </summary>
	/// <param name="useSkinning">Skinningする場合はtrue</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateIsolatedDepthPipelineState(bool useSkinning) const;
	/// <summary>
	/// モデル単体の深度を読む画面処理のPipeline Stateを作る。場面の深度と比べ、深度は書かない。
	/// </summary>
	/// <param name="pixelShaderData">画面処理のPixel ShaderのByte列</param>
	/// <param name="pixelShaderSize">画面処理のPixel ShaderのByte数</param>
	/// <param name="hdrTarget">HDRの場面へ描く場合はtrue</param>
	/// <param name="blendMode">合成方法</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateModelScreenPipelineState(const std::uint8_t *pixelShaderData,
	                                                                       size_t pixelShaderSize, bool hdrTarget,
	                                                                       BlendMode blendMode) const;
	/// <summary>
	/// Modelを、描画先の形・ステンシル・頂点シェーダーを変えて描くPipeline Stateを作る。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <param name="useSkinning">Skinningする場合はtrue</param>
	/// <param name="useInstancing">Instancingする場合はtrue</param>
	/// <param name="blendMode">合成方法</param>
	/// <param name="pixelShaderData">独自のPixel Shader。nullなら標準</param>
	/// <param name="pixelShaderSize">独自のPixel Shaderのバイト数</param>
	/// <param name="depthTest">深度テストをするならtrue</param>
	/// <param name="variant">描画先の形・ステンシル・頂点シェーダー</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateModelVariantPipelineState(
	    RenderMode renderMode, bool useSkinning, bool useInstancing, BlendMode blendMode,
	    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, bool depthTest, const PipelineVariant &variant) const;
	/// <summary>
	/// 全画面のPixel Shaderを、描画先の形とステンシルに合わせて描くPipeline Stateを作る。
	/// </summary>
	/// <param name="pixelShaderData">Pixel ShaderのByte列</param>
	/// <param name="pixelShaderSize">Pixel ShaderのByte数</param>
	/// <param name="blendMode">合成方法</param>
	/// <param name="variant">描画先の形とステンシル（頂点シェーダーは使わない）</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateFullscreenVariantPipelineState(const std::uint8_t *pixelShaderData,
	                                                                             size_t pixelShaderSize, BlendMode blendMode,
	                                                                             const PipelineVariant &variant) const;
	/// <summary>
	/// モデル単体の深度を読む画面処理のPipeline Stateを、描画先の形に合わせて作る。
	/// </summary>
	/// <param name="pixelShaderData">画面処理のPixel ShaderのByte列</param>
	/// <param name="pixelShaderSize">画面処理のPixel ShaderのByte数</param>
	/// <param name="blendMode">合成方法</param>
	/// <param name="target">描画先の形</param>
	/// <returns>生成したPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateModelScreenPipelineState(const std::uint8_t *pixelShaderData,
	                                                                       size_t pixelShaderSize, BlendMode blendMode,
	                                                                       const RenderTargetLayout &target) const;
	/// <summary>
	/// Pipeline Stateの設定へ、描画先の形・ステンシル・頂点シェーダーを当てる。深度の無い描画先では深度とステンシルを使わない。
	/// </summary>
	/// <param name="desc">当てる先の設定</param>
	/// <param name="variant">当てる内容</param>
	static void ApplyVariant(D3D12_GRAPHICS_PIPELINE_STATE_DESC &desc, const PipelineVariant &variant);

private:
	// RenderMode（2種）とBlendMode（3種）ごとのPipeline Stateの表の型。
	using PipelineStateTable = std::array<std::array<Microsoft::WRL::ComPtr<ID3D12PipelineState>, 3>, 2>;

	/// <summary>
	/// Model・影・全画面効果・粒のPipeline Stateをすべて作る。
	/// </summary>
	void CreatePipelineStates();
	/// <summary>
	/// 影のPipeline Stateを作る。
	/// </summary>
	void CreateShadowPipelineState();
	/// <summary>
	/// Instancingの影のPipeline Stateを作る。
	/// </summary>
	void CreateInstancedShadowPipelineState();
	/// <summary>
	/// Skinningの影のPipeline Stateを作る。
	/// </summary>
	void CreateSkinnedShadowPipelineState();
	/// <summary>
	/// SkinningとInstancingの影のPipeline Stateを作る。
	/// </summary>
	void CreateSkinnedInstancedShadowPipelineState();
	/// <summary>
	/// 画面へ写すPipeline Stateを作る。
	/// </summary>
	void CreateFullscreenPipelineState();
	/// <summary>
	/// Bloomの抜き出し・ぼかし・合成のPipeline Stateを作る。
	/// </summary>
	void CreateBloomPipelineStates();
	/// <summary>
	/// 粒の合成方法ごとのPipeline Stateを作る。
	/// </summary>
	void CreateParticlePipelineState();
	/// <summary>
	/// 物理のDebug線のPipeline Stateを作る。
	/// </summary>
	void CreatePhysicsDebugPipelineState();
	/// <summary>
	/// 画面へ写すPipeline Stateを作る。
	/// </summary>
	/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
	/// <param name="pixelShaderSize">pixelShaderのSize</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	/// <param name="label">診断表示に使う項目名</param>
	/// <param name="blendMode">出力先との合成方法</param>
	/// <returns>作ったPipeline State</returns>
	Microsoft::WRL::ComPtr<ID3D12PipelineState> CreateFullscreenPipelineState(
	    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, DXGI_FORMAT renderTargetFormat, const char *label,
	    BlendMode blendMode = BlendMode::Opaque) const;
	/// <summary>
	/// 通常のModelのPipeline Stateの共通の設定を作る。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>共通部分を埋めたPipeline Stateの設定</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// InstancingのModelのPipeline Stateの共通の設定を作る。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>Instancing用の共通部分を埋めたPipeline Stateの設定</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateInstancedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// SkinningのModelのPipeline Stateの共通の設定を作る。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>Skinning用の共通部分を埋めたPipeline Stateの設定</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateSkinnedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// SkinningとInstancingのModelのPipeline Stateの共通の設定を作る。
	/// </summary>
	/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
	/// <returns>SkinningとInstancing用の共通部分を埋めたPipeline Stateの設定</returns>
	D3D12_GRAPHICS_PIPELINE_STATE_DESC CreateSkinnedInstancedBasePipelineStateDesc(RenderMode renderMode) const;
	/// <summary>
	/// 上書きで描く合成の設定を作る。
	/// </summary>
	/// <returns>不透明のBlend設定</returns>
	D3D12_BLEND_DESC CreateOpaqueBlendDesc() const;
	/// <summary>
	/// Alphaで重ねる合成の設定を作る。
	/// </summary>
	/// <returns>半透明のBlend設定</returns>
	D3D12_BLEND_DESC CreateTransparentBlendDesc() const;
	/// <summary>
	/// 色を足して光らせる合成の設定を作る。
	/// </summary>
	/// <returns>加算合成のBlend設定</returns>
	D3D12_BLEND_DESC CreateAdditiveBlendDesc() const;

	// Pipeline Stateを作るDevice。
	Microsoft::WRL::ComPtr<ID3D12Device> m_device;
	// 作る時に受け取った設定。入力の並びは複製した物を指す。
	BuildSettings m_settings{};
	// 通常の頂点の入力の並びの複製。Pipeline Stateを作り直す時にも使う。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_inputElements;
	// Instancingの頂点の入力の並びの複製。Pipeline Stateを作り直す時にも使う。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_instancedInputElements;
	// Skinningの頂点の入力の並びの複製。Pipeline Stateを作り直す時にも使う。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_skinnedInputElements;
	// SkinningとInstancingの頂点の入力の並びの複製。Pipeline Stateを作り直す時にも使う。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_skinnedInstancedInputElements;
	// 粒の頂点の入力の並びの複製。Pipeline Stateを作り直す時にも使う。
	std::vector<D3D12_INPUT_ELEMENT_DESC> m_particleInputElements;
	// 通常の頂点のPipeline Stateを、RenderModeとBlendModeの番号で保持する。
	PipelineStateTable m_pipelineStates{};
	// Instancingする頂点のPipeline Stateを、RenderModeとBlendModeの番号で保持する。
	PipelineStateTable m_instancedPipelineStates{};
	// Skinningする頂点のPipeline Stateを、RenderModeとBlendModeの番号で保持する。
	PipelineStateTable m_skinnedPipelineStates{};
	// SkinningとInstancingをする頂点のPipeline Stateを、RenderModeとBlendModeの番号で保持する。
	PipelineStateTable m_skinnedInstancedPipelineStates{};
	// 影を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_shadowPipelineState;
	// Instancingの影を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_instancedShadowPipelineState;
	// 切り抜きのない通常Meshの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueShadowPipelineState;
	// 切り抜きのないInstanced Meshの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueInstancedShadowPipelineState;
	// Skinningの影を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_skinnedShadowPipelineState;
	// SkinningとInstancingの影を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_skinnedInstancedShadowPipelineState;
	// 切り抜きを使わないSkinned Modelの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueSkinnedShadowPipelineState;
	// 切り抜きを使わないSkinned Instanceの深度専用PSOを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_opaqueSkinnedInstancedShadowPipelineState;
	// 場面を画面へ写すPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_fullscreenPipelineState;
	// Bloomの抜き出しのPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomExtractPipelineState;
	// BloomのぼかしのPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomBlurPipelineState;
	// Bloomの合成のPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_bloomCompositePipelineState;
	// 粒を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_particlePipelineState;
	// アルファ合成のParticle Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_particleAlphaPipelineState;
	// 物理のDebug線を描くPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_physicsDebugPipelineState;

};
