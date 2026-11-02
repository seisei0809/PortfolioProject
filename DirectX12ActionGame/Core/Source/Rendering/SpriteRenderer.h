#pragma once

#include "SdfFont.h"

/// <summary>
/// TextHorizontalAlignmentで使用する列挙値を定義する。
/// </summary>
enum class TextHorizontalAlignment {

	Left,
	Center,
	Right

};

/// <summary>
/// SpriteDrawDataで受け渡すDataをまとめる構造体。
/// </summary>
struct SpriteDrawData {

	// Texture Indexを保持する。
	UINT textureIndex = InvalidTextureIndex;
	// Positionを保持する。
	DirectX::XMFLOAT2 position = {0.0f, 0.0f};
	// Sizeを保持する。
	DirectX::XMFLOAT2 size = {0.0f, 0.0f};
	// Originを保持する。
	DirectX::XMFLOAT2 origin = {0.0f, 0.0f};
	// Uv Rectを保持する。
	DirectX::XMFLOAT4 uvRect = {0.0f, 0.0f, 1.0f, 1.0f};
	// Colorを保持する。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// Rotationを保持する。
	float rotation = 0.0f;
	// Layerを保持する。
	float layer = 0.0f;
	// Uses Signed Distance Fieldかどうかを保持する。
	bool usesSignedDistanceField = false;
	// Uses Radial Fillかどうかを保持する。
	bool usesRadialFill = false;
	// Radial Fillで表示する割合（0から1）を保持する。12時を0として時計回りに測る。
	float radialFill = 1.0f;
	// 元画像を9分割し、端を保って中央を伸縮させるかを保持する。
	bool sliced = false;
	// 元画像のPixel寸法を保持する。
	DirectX::XMFLOAT2 textureSize = {1.0f, 1.0f};
	// 元画像の固定領域の左・上・右・下のPixel幅を保持する。
	DirectX::XMFLOAT4 sliceBorders = {0.0f, 0.0f, 0.0f, 0.0f};
	// 元画像1 Pixelに対する画面上の縦横の倍率を保持する。
	DirectX::XMFLOAT2 sliceScale = {1.0f, 1.0f};

};

/// <summary>
/// TextDrawDataで受け渡すDataをまとめる構造体。
/// </summary>
struct TextDrawData {

	// Textを保持する。
	std::string text;
	// Positionを保持する。
	DirectX::XMFLOAT2 position = {0.0f, 0.0f};
	// Colorを保持する。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// Font Sizeを保持する。
	float fontSize = 32.0f;
	// Layerを保持する。
	float layer = 0.0f;
	// Alignmentを保持する。
	TextHorizontalAlignment alignment = TextHorizontalAlignment::Left;

};

/// <summary>
/// SpriteRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
class SpriteRenderer {
public:
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	/// <param name="frameCount">frameの要素数</param>
	/// <param name="maximumSpriteCount">maximumSpriteの要素数</param>
	void Initialize(ID3D12Device *device, DXGI_FORMAT renderTargetFormat, UINT frameCount, UINT maximumSpriteCount);
	/// <summary>
	/// Frameを開始する。
	/// </summary>
	/// <param name="viewportWidth">Viewportの幅（pixel）</param>
	/// <param name="viewportHeight">Viewportの高さ（pixel）</param>
	void BeginFrame(float viewportWidth, float viewportHeight);
	/// <summary>
	/// Spriteを描画する。
	/// </summary>
	/// <param name="drawData">drawへ適用するData</param>
	void DrawSprite(const SpriteDrawData &drawData);
	/// <summary>
	/// Textを描画する。
	/// </summary>
	/// <param name="font">Textが参照する共有Font Resource</param>
	/// <param name="fontTextureIndex">fontTextureの0始まりIndex</param>
	/// <param name="drawData">drawへ適用するData</param>
	void DrawText(const SdfFont &font, UINT fontTextureIndex, const TextDrawData &drawData);
	/// <summary>
	/// Textを計測する。
	/// </summary>
	/// <param name="font">Textが参照する共有Font Resource</param>
	/// <param name="text">設定または変換する文字列</param>
	/// <param name="fontSize">fontのSize</param>
	/// <returns>計測したTextを返す。</returns>
	DirectX::XMFLOAT2 MeasureText(const SdfFont &font, const std::string &text, float fontSize) const;
	/// <summary>
	/// 対象をGPUへ転送する。
	/// </summary>
	/// <param name="frameIndex">frameの0始まりIndex</param>
	void Upload(UINT frameIndex);
	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
	/// <param name="frameIndex">frameの0始まりIndex</param>
	/// <param name="textureDescriptorHeap">シェーダーから参照するテクスチャ用のSRV記述子ヒープ</param>
	/// <param name="textureHeapStart">Texture SRV領域のCPU/GPU Heap先頭Handle</param>
	/// <param name="textureDescriptorSize">textureDescriptorのSize</param>
	void Render(ID3D12GraphicsCommandList *commandList, UINT frameIndex, ID3D12DescriptorHeap *textureDescriptorHeap,
	            D3D12_GPU_DESCRIPTOR_HANDLE textureHeapStart, UINT textureDescriptorSize);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();

private:
	/// <summary>
	/// 9分割した各矩形を、共通のSprite描画Queueへ追加する。
	/// </summary>
	/// <param name="drawData">画像寸法と固定領域を含む描画設定</param>
	void DrawSlicedSprite(const SpriteDrawData &drawData);
	/// <summary>
	/// SpriteVertexで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SpriteVertex {

		// Positionを保持する。
		float position[2];
		// Colorを保持する。
		float color[4];
		// Texcoordを保持する。
		float texcoord[2];
		// Signed Distance Fieldを保持する。
		float signedDistanceField;
		// Radial Fill（x: 有効なら1、y: 表示割合）を保持する。
		float radialFill[2];

	};
	/// <summary>
	/// SpriteCommandで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SpriteCommand {

		// Draw Dataを保持する。
		SpriteDrawData drawData;

	};
	/// <summary>
	/// SpriteBatchで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SpriteBatch {

		// Texture Indexを保持する。
		UINT textureIndex = InvalidTextureIndex;
		// Start Vertexを保持する。
		UINT startVertex = 0;
		// Vertex Countを保持する。
		UINT vertexCount = 0;

	};
	/// <summary>
	/// Root Signatureを生成する。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	void CreateRootSignature(ID3D12Device *device);
	/// <summary>
	/// Pipeline Stateを生成する。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	void CreatePipelineState(ID3D12Device *device, DXGI_FORMAT renderTargetFormat);
	/// <summary>
	/// Vertex Buffersを生成する。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="frameCount">frameの要素数</param>
	/// <param name="maximumSpriteCount">maximumSpriteの要素数</param>
	void CreateVertexBuffers(ID3D12Device *device, UINT frameCount, UINT maximumSpriteCount);
	/// <summary>
	/// Verticesを構築する。
	/// </summary>
	void BuildVertices();
	/// <summary>
	/// Sprite Verticesを追加する。
	/// </summary>
	/// <param name="drawData">drawへ適用するData</param>
	void AppendSpriteVertices(const SpriteDrawData &drawData);
	/// <summary>
	/// Line Widthを計測する。
	/// </summary>
	/// <param name="font">Textが参照する共有Font Resource</param>
	/// <param name="codePoints">SDF Atlasへ登録するUnicodeのコードポイント一覧</param>
	/// <param name="startIndex">startの0始まりIndex</param>
	/// <param name="endIndex">endの0始まりIndex</param>
	/// <param name="scale">PositionまたはSizeへ適用するScale</param>
	/// <returns>計測したLine Widthを返す。</returns>
	float MeasureLineWidth(const SdfFont &font, const std::u32string &codePoints, size_t startIndex, size_t endIndex,
	                       float scale) const;

	// Root Signatureを保持する。
	Microsoft::WRL::ComPtr<ID3D12RootSignature> m_rootSignature;
	// Pipeline Stateを保持する。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_pipelineState;
	// Vertex Buffersを保持する。
	std::vector<Microsoft::WRL::ComPtr<ID3D12Resource>> m_vertexBuffers;
	// Mapped Verticesを保持する。
	std::vector<SpriteVertex *> m_mappedVertices;
	// Vertex Buffer Viewsを保持する。
	std::vector<D3D12_VERTEX_BUFFER_VIEW> m_vertexBufferViews;
	// Commandsを保持する。
	std::vector<SpriteCommand> m_commands;
	// Verticesを保持する。
	std::vector<SpriteVertex> m_vertices;
	// Batchesを保持する。
	std::vector<SpriteBatch> m_batches;
	// Maximum Sprite Countを保持する。
	UINT m_maximumSpriteCount = 0;
	// Viewport Widthを保持する。
	float m_viewportWidth = 0.0f;
	// Viewport Heightを保持する。
	float m_viewportHeight = 0.0f;

};
