#include "pch.h"

#include "TextureSlots.h"

/// <summary>
/// 使える番号を返す。解放済みの番号を先に使い、無ければ末尾の次の番号を使う。
/// </summary>
/// <param name="capacity">使ってよい番号の数（この値は含まない）</param>
/// <returns>使える番号。どちらも無ければstd::nullopt</returns>
std::optional<UINT> TextureSlots::TryAllocate(UINT capacity) const {

	if (!m_freeIndices.empty()) {

		return m_freeIndices.back();

	}
	if (m_textures.size() < capacity) {

		return static_cast<UINT>(m_textures.size());

	}
	return std::nullopt;

}

/// <summary>
/// 番号の位置へTextureを置く。TryAllocateが返した番号だけを渡す。
/// </summary>
/// <param name="textureIndex">置く番号</param>
/// <param name="texture">置くTexture</param>
void TextureSlots::Store(UINT textureIndex, TextureResource &&texture) {

	// 空き番号を使った時は一覧から外し、末尾の次なら伸ばす。
	if (!m_freeIndices.empty() && m_freeIndices.back() == textureIndex) {

		m_freeIndices.pop_back();

	}
	if (textureIndex == m_textures.size()) {

		m_textures.push_back(std::move(texture));
		return;

	}
	if (textureIndex > m_textures.size()) {

		throw std::out_of_range("割り当てていないテクスチャの番号へ置こうとしました。");

	}
	m_textures[textureIndex] = std::move(texture);

}

/// <summary>
/// 番号のTextureを捨て、次の割り当てで再利用できるようにする。GPUが使い終わった後だけ呼ぶ。
/// 範囲外や、既に空の番号は何もしない。
/// </summary>
/// <param name="textureIndex">捨てる番号</param>
void TextureSlots::Release(UINT textureIndex) {

	if (textureIndex >= m_textures.size() || m_textures[textureIndex].resource == nullptr) {

		return;

	}
	m_textures[textureIndex] = TextureResource{};
	m_freeIndices.push_back(textureIndex);

}

/// <summary>
/// Pathの番号を探す。
/// </summary>
/// <param name="cacheKey">正規化したPath</param>
/// <returns>見つかった番号。無ければstd::nullopt</returns>
std::optional<UINT> TextureSlots::FindPath(const std::wstring &cacheKey) const {

	const auto found = m_pathIndices.find(cacheKey);
	if (found == m_pathIndices.end()) {

		return std::nullopt;

	}
	return found->second;

}

/// <summary>
/// Pathと番号を対応付ける。同じPathが既にあれば元の対応を残す。
/// </summary>
/// <param name="cacheKey">正規化したPath</param>
/// <param name="textureIndex">対応付ける番号</param>
void TextureSlots::AddPath(const std::wstring &cacheKey, UINT textureIndex) {

	m_pathIndices.emplace(cacheKey, textureIndex);

}

/// <summary>
/// 生きているPathに含まれない対応を外し、その番号を返す。Textureは捨てないので、呼出し側がReleaseする。
/// </summary>
/// <param name="liveTextureKeys">まだ使われているPath</param>
/// <returns>対応を外した番号</returns>
std::vector<UINT> TextureSlots::TakeUnreferencedPaths(const std::unordered_set<std::wstring> &liveTextureKeys) {

	std::vector<UINT> released;
	for (auto iterator = m_pathIndices.begin(); iterator != m_pathIndices.end();) {

		if (liveTextureKeys.contains(iterator->first)) {

			++iterator;
			continue;

		}
		released.push_back(iterator->second);
		iterator = m_pathIndices.erase(iterator);

	}
	return released;

}

/// <summary>
/// 番号のTextureのShaderから読むViewを返す。
/// </summary>
/// <param name="textureIndex">番号</param>
/// <returns>ViewのGPU側の位置</returns>
D3D12_GPU_DESCRIPTOR_HANDLE TextureSlots::Srv(UINT textureIndex) const {

	return m_textures[textureIndex].srvGpuHandle;

}

/// <summary>
/// 番号のTextureのResourceを返す。
/// </summary>
/// <param name="textureIndex">番号</param>
/// <returns>Resource</returns>
ID3D12Resource *TextureSlots::Resource(UINT textureIndex) const {

	return m_textures[textureIndex].resource.Get();

}
