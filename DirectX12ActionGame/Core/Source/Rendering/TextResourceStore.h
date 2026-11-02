#pragma once

#include "GameTypes.h"

class SpriteRenderer;
struct SdfFont;

/// <summary>
/// FontとTextのCPU状態・参照関係を所有し、GPU Atlasの確定と解放はRendererへ返す。
/// </summary>
class TextResourceStore {
private:
	/// <summary>
	/// RuntimeFontで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimeFont {

		// idを保持する。
		std::uint64_t id = 0;
		// fontを保持する。
		std::shared_ptr<const SdfFont> font;
		// texture Indexを保持する。
		UINT textureIndex = InvalidTextureIndex;

	};
	/// <summary>
	/// RuntimeTextで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimeText {

		// idを保持する。
		std::uint64_t id = 0;
		// fontを保持する。
		std::shared_ptr<const SdfFont> font;
		// font Texture Indexを保持する。
		UINT fontTextureIndex = InvalidTextureIndex;
		// textを保持する。
		std::string text;
		// dataを保持する。
		CoreTextData data{};

	};

public:
	/// <summary>
	/// 確定済みのFontとGPU Atlasを登録する。
	/// </summary>
	/// <param name="id">Rendererが割り当てたID</param>
	/// <param name="font">共有するFontのCPU Data</param>
	/// <param name="textureIndex">GPU AtlasのIndex</param>
	void AddFont(std::uint64_t id, std::shared_ptr<const SdfFont> font, UINT textureIndex);
	/// <summary>
	/// 子Textが無いことを確かめ、解放対象のAtlasを取得する。
	/// </summary>
	/// <param name="fontId">破棄するFont</param>
	/// <returns>GPU側で解放するAtlas Index</returns>
	UINT FontTextureForRemoval(std::uint64_t fontId) const;
	/// <summary>
	/// Fence確認後にFontのCPU参照を解除する。
	/// </summary>
	/// <param name="fontId">破棄するFont</param>
	void RemoveFont(std::uint64_t fontId);
	/// <summary>
	/// 有効な文字の描画要求を今FrameのBatchへ渡す。
	/// </summary>
	/// <param name="renderer">文字描画の送り先</param>
	void AppendDraws(SpriteRenderer &renderer) const;
	/// <summary>
	/// Textを生成する。
	/// </summary>
	/// <param name="textId">生成するTextのRuntime ID</param>
	/// <param name="fontId">対象FontのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	/// <returns>生成したTextを返す。</returns>
	std::uint64_t CreateText(std::uint64_t textId, std::uint64_t fontId, std::string_view text,
	                         const CoreTextData &textData);
	/// <summary>
	/// Text Contentを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	void SetTextContent(std::uint64_t textId, std::string_view text);
	/// <summary>
	/// Text Dataを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	void SetTextData(std::uint64_t textId, const CoreTextData &textData);
	/// <summary>
	/// Textを破棄する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	void DestroyText(std::uint64_t textId);

private:
	/// <summary>
	/// Runtime Fontを検索する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	/// <returns>検索したRuntime Fontを返す。</returns>
	const RuntimeFont &FindRuntimeFont(std::uint64_t fontId) const;
	/// <summary>
	/// Runtime Textを検索する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <returns>検索したRuntime Textを返す。</returns>
	RuntimeText &FindRuntimeText(std::uint64_t textId);
	/// <summary>
	/// Text Dataを検証する。
	/// </summary>
	/// <param name="textData">Textへ適用する描画Data</param>
	void ValidateTextData(const CoreTextData &textData);

	// 登録済みFontとAtlasの対応を保持する。
	std::vector<RuntimeFont> m_runtimeFonts;
	// Fontを共有するTextとその表示状態を保持する。
	std::vector<RuntimeText> m_runtimeTexts;

};
