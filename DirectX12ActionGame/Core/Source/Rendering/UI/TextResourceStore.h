#pragma once

#include <Core/CoreAPI.h>
#include "MaterialTypes.h"

class SpriteRenderer;
struct SdfFont;

/// <summary>
/// FontとTextのCPU状態・参照関係を所有し、GPU Atlasの確定と解放はRendererへ返す。
/// </summary>
class TextResourceStore {
private:
	/// <summary>
	/// C APIへ渡したFont1つ。字形とAtlasのTextureを持つ。
	/// </summary>
	struct RuntimeFont {

		// C APIへ返した実行時ID。
		std::uint64_t id = 0;
		// 字形とAtlas。同じFontを使う文字列と共有する。
		std::shared_ptr<const SdfFont> font;
		// AtlasのTextureのDescriptorの番号。
		UINT textureIndex = InvalidTextureIndex;

	};
	/// <summary>
	/// C APIへ渡した文字列1つ。使うFontと描く値を持つ。
	/// </summary>
	struct RuntimeText {

		// C APIへ返した実行時ID。
		std::uint64_t id = 0;
		// 使うFont。Fontを消しても文字列が生きている間は残す。
		std::shared_ptr<const SdfFont> font;
		// 使うFontのAtlasのTextureのDescriptorの番号。
		UINT fontTextureIndex = InvalidTextureIndex;
		// 描く文字列（UTF-8）。
		std::string text;
		// 位置・色・大きさ・揃え方などの表示の値。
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
	/// Fontと文字列から表示する文字を作り、実行時IDを返す。
	/// </summary>
	/// <param name="textId">生成するTextのRuntime ID</param>
	/// <param name="fontId">対象FontのRuntime ID</param>
	/// <param name="text">表示する文字列（UTF-8）</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	/// <returns>作ったTextのID</returns>
	std::uint64_t CreateText(std::uint64_t textId, std::uint64_t fontId, std::string_view text,
	                         const CoreTextData &textData);
	/// <summary>
	/// 表示する文字列を差し替える。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="text">表示する文字列（UTF-8）</param>
	void SetTextContent(std::uint64_t textId, std::string_view text);
	/// <summary>
	/// 文字の位置・大きさ・色・揃えを変える。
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
	/// 文字の位置・色・大きさ・層が有限の値で、大きさが正・揃えが範囲内かを確かめる。
	/// </summary>
	/// <param name="textData">Textへ適用する描画Data</param>
	void ValidateTextData(const CoreTextData &textData);

	// 登録済みFontとAtlasの対応を保持する。
	std::vector<RuntimeFont> m_runtimeFonts;
	// Fontを共有するTextとその表示状態を保持する。
	std::vector<RuntimeText> m_runtimeTexts;

};
