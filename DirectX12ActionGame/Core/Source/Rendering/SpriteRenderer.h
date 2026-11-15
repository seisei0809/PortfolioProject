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

	// 描くTextureのDescriptorの番号。
	UINT textureIndex = InvalidTextureIndex;
	// 画面の左上を原点にした位置（pixel）。
	DirectX::XMFLOAT2 position = {0.0f, 0.0f};
	// 描く大きさ（pixel）。
	DirectX::XMFLOAT2 size = {0.0f, 0.0f};
	// 回転と位置の基準点（大きさに対する割合）。
	DirectX::XMFLOAT2 origin = {0.0f, 0.0f};
	// Textureの使う範囲（左・上・右・下のUV）。
	DirectX::XMFLOAT4 uvRect = {0.0f, 0.0f, 1.0f, 1.0f};
	// 掛ける色（RGBA）。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// 回転（度）。
	float rotation = 0.0f;
	// 重ねる順。大きいほど手前。
	float layer = 0.0f;
	// 文字のSigned Distance Fieldを使って描くか。
	bool usesSignedDistanceField = false;
	// 円形に塗る割合で一部だけ描くか。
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

	// 描く文字列（UTF-8）。
	std::string text;
	// 画面の左上を原点にした位置（pixel）。
	DirectX::XMFLOAT2 position = {0.0f, 0.0f};
	// 文字の色（RGBA）。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// 文字の高さ（pixel）。
	float fontSize = 32.0f;
	// 重ねる順。大きいほど手前。
	float layer = 0.0f;
	// 横の揃え方。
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
	/// 今のFrameに描くSpriteと文字の一覧を空にする。
	/// </summary>
	/// <param name="viewportWidth">Viewportの幅（pixel）</param>
	/// <param name="viewportHeight">Viewportの高さ（pixel）</param>
	void BeginFrame(float viewportWidth, float viewportHeight);
	/// <summary>
	/// Spriteを描く一覧へ加える。
	/// </summary>
	/// <param name="drawData">drawへ適用するData</param>
	void DrawSprite(const SpriteDrawData &drawData);
	/// <summary>
	/// 文字列を、1文字ずつのSpriteとして描く一覧へ加える。
	/// </summary>
	/// <param name="font">Textが参照する共有Font Resource</param>
	/// <param name="fontTextureIndex">FontのAtlasのTextureの番号</param>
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
	/// <param name="frameIndex">今のBack Bufferの番号</param>
	void Upload(UINT frameIndex);
	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
	/// <param name="frameIndex">今のBack Bufferの番号</param>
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

		// 画面の位置（pixel）。
		float position[2];
		// 掛ける色（RGBA）。
		float color[4];
		// TextureのUV。
		float texcoord[2];
		// SDFの文字なら1、画像なら0。
		float signedDistanceField;
		// Radial Fill（x: 有効なら1、y: 表示割合）を保持する。
		float radialFill[2];

	};
	/// <summary>
	/// SpriteCommandで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SpriteCommand {

		// 描くSpriteの値。
		SpriteDrawData drawData;

	};
	/// <summary>
	/// SpriteBatchで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SpriteBatch {

		// 使うTextureのDescriptorの番号。
		UINT textureIndex = InvalidTextureIndex;
		// 頂点Bufferの中での最初の頂点の位置。
		UINT startVertex = 0;
		// 1回で描く頂点の数。
		UINT vertexCount = 0;

	};
	/// <summary>
	/// SpriteのRoot Signatureを作る。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	void CreateRootSignature(ID3D12Device *device);
	/// <summary>
	/// SpriteのPipeline Stateを作る。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	void CreatePipelineState(ID3D12Device *device, DXGI_FORMAT renderTargetFormat);
	/// <summary>
	/// Back BufferごとのSpriteの頂点Bufferを作る。
	/// </summary>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="frameCount">frameの要素数</param>
	/// <param name="maximumSpriteCount">maximumSpriteの要素数</param>
	void CreateVertexBuffers(ID3D12Device *device, UINT frameCount, UINT maximumSpriteCount);
	/// <summary>
	/// 描く一覧を、Textureごとにまとめた頂点にする。
	/// </summary>
	void BuildVertices();
	/// <summary>
	/// Sprite1枚の四角形の頂点を加える。
	/// </summary>
	/// <param name="drawData">drawへ適用するData</param>
	void AppendSpriteVertices(const SpriteDrawData &drawData);
	/// <summary>
	/// Line Widthを計測する。
	/// </summary>
	/// <param name="font">Textが参照する共有Font Resource</param>
	/// <param name="codePoints">SDF Atlasへ登録するUnicodeのコードポイント一覧</param>
	/// <param name="startIndex">描く範囲の始めの番号</param>
	/// <param name="endIndex">描く範囲の終わりの番号（含まない）</param>
	/// <param name="scale">PositionまたはSizeへ適用するScale</param>
	/// <returns>計測したLine Widthを返す。</returns>
	float MeasureLineWidth(const SdfFont &font, const std::u32string &codePoints, size_t startIndex, size_t endIndex,
	                       float scale) const;

	// SpriteのRoot Signature。
	Microsoft::WRL::ComPtr<ID3D12RootSignature> m_rootSignature;
	// SpriteのPipeline State。
	Microsoft::WRL::ComPtr<ID3D12PipelineState> m_pipelineState;
	// Back Bufferごとの頂点Buffer。
	std::vector<Microsoft::WRL::ComPtr<ID3D12Resource>> m_vertexBuffers;
	// Back Bufferごとの頂点Bufferの、CPUから書き込む先。
	std::vector<SpriteVertex *> m_mappedVertices;
	// Back Bufferごとの頂点BufferのView。
	std::vector<D3D12_VERTEX_BUFFER_VIEW> m_vertexBufferViews;
	// 今のFrameに受け取ったSprite。重ねる順に並べ替える。
	std::vector<SpriteCommand> m_commands;
	// 今のFrameに組み立てた頂点。
	std::vector<SpriteVertex> m_vertices;
	// Textureごとにまとめた描画の範囲。
	std::vector<SpriteBatch> m_batches;
	// 1Frameに描けるSpriteの数。
	UINT m_maximumSpriteCount = 0;
	// 画面の幅（pixel）。
	float m_viewportWidth = 0.0f;
	// 画面の高さ（pixel）。
	float m_viewportHeight = 0.0f;

};
