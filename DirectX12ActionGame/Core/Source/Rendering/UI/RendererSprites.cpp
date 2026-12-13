#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 画面に描くSpriteを作り、実行時IDを返す。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>作ったSpriteのID</returns>
std::uint64_t D3D12Renderer::CreateSprite(const std::filesystem::path &texturePath, const CoreSpriteData &spriteData) {

	RuntimeSprite sprite;
	sprite.id = m_nextRuntimeResourceId++;
	if (texturePath.empty()) {

		// Texture未指定Spriteは1x1 White TextureへColorを掛ける単色矩形として扱う。
		if (m_whiteTextureIndex == InvalidTextureIndex) {

			m_whiteTextureIndex = CreateWhiteTexture();

		}
		sprite.textureIndex = m_whiteTextureIndex;

	} else {

		sprite.textureCacheKey = NormalizeTextureCacheKey(texturePath);
		sprite.textureIndex = CreateTextureFromFile(texturePath);

	}
	const auto description = m_textureSlots.Resource(sprite.textureIndex)->GetDesc();
	sprite.textureSize = {static_cast<float>(description.Width), static_cast<float>(description.Height)};
	ValidateSpriteTexture(spriteData, sprite.textureSize);
	sprite.data = spriteData;
	m_runtimeSprites.push_back(sprite);
	return sprite.id;

}

/// <summary>
/// Spriteの位置・大きさ・色・塗る割合を変える。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void D3D12Renderer::SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData) {

	RuntimeSprite &sprite = FindRuntimeSprite(spriteId);
	ValidateSpriteTexture(spriteData, sprite.textureSize);
	sprite.data = spriteData;

}

/// <summary>
/// Spriteを描くPixel Shaderを差し替える。空なら標準へ戻す。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="shaderPath">Pixel ShaderのCSOのPack内のPath</param>
void D3D12Renderer::SetSpriteShader(std::uint64_t spriteId, const std::wstring &shaderPath) {

	FindRuntimeSprite(spriteId).customPipeline =
	    shaderPath.empty() ? nullptr : m_spriteRenderer.PrepareCustomPipeline(shaderPath);

}

/// <summary>
/// Spriteの差し替えたPixel Shaderへ渡す値を変える。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="values">float4を並べた値</param>
/// <param name="vectorCount">float4の数</param>
void D3D12Renderer::SetSpriteShaderParameters(std::uint64_t spriteId, const float *values, std::uint32_t vectorCount) {

	std::copy_n(values, static_cast<size_t>(vectorCount) * 4, FindRuntimeSprite(spriteId).shaderParameters.begin());

}

/// <summary>
/// Spriteを破棄する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
void D3D12Renderer::DestroySprite(std::uint64_t spriteId) {

	const auto iterator = FindRuntimeEntry(m_runtimeSprites, spriteId, "Sprite");
	m_runtimeSprites.erase(iterator);

}

/// <summary>
/// 準備済みのFontからGPUのAtlasを作り、実行時IDを返す。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>作ったFontのID</returns>
std::uint64_t D3D12Renderer::CreateFontResource(const CoreFontCreateData &fontData) {

	if (m_preparedAssets == nullptr) {

		throw std::runtime_error("PreparedAssetCacheは接続されていません。");

	}
	auto font = m_preparedAssets->GetFont(fontData);
	const auto fontId = m_nextRuntimeResourceId++;
	const UINT textureIndex = CreateTextureFromImage(font->atlasImage);
	m_textResources.AddFont(fontId, std::move(font), textureIndex);
	return fontId;

}

/// <summary>
/// Fontを破棄する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
void D3D12Renderer::DestroyFont(std::uint64_t fontId) {

	const UINT textureIndex = m_textResources.FontTextureForRemoval(fontId);
	WaitForGpu();
	m_textResources.RemoveFont(fontId);
	ReleaseTextureDescriptorIndex(textureIndex);

}

/// <summary>
/// Fontに対応するTextをStoreへ生成する。
/// </summary>
/// <param name="fontId">参照するFontのID</param>
/// <param name="text">表示する文字列</param>
/// <param name="textData">文字の表示設定</param>
/// <returns>生成したTextのID</returns>
std::uint64_t D3D12Renderer::CreateText(std::uint64_t fontId, std::string_view text, const CoreTextData &textData) {

	return m_textResources.CreateText(m_nextRuntimeResourceId++, fontId, text, textData);

}

/// <summary>
/// Textの文字列を更新する。
/// </summary>
/// <param name="textId">更新するText</param>
/// <param name="text">新しい文字列</param>
void D3D12Renderer::SetTextContent(std::uint64_t textId, std::string_view text) {

	m_textResources.SetTextContent(textId, text);

}

/// <summary>
/// Textの表示設定を更新する。
/// </summary>
/// <param name="textId">更新するText</param>
/// <param name="textData">新しい表示設定</param>
void D3D12Renderer::SetTextData(std::uint64_t textId, const CoreTextData &textData) {

	m_textResources.SetTextData(textId, textData);

}

/// <summary>
/// Textを破棄しFontへの参照を解除する。
/// </summary>
/// <param name="textId">破棄するText</param>
void D3D12Renderer::DestroyText(std::uint64_t textId) {

	m_textResources.DestroyText(textId);

}

/// <summary>
/// Runtime Spriteを検索する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <returns>検索したRuntime Spriteを返す。</returns>
RuntimeSprite &D3D12Renderer::FindRuntimeSprite(std::uint64_t spriteId) {

	const auto iterator = FindRuntimeEntry(m_runtimeSprites, spriteId, "Sprite");
	return *iterator;

}
