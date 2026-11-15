#pragma once

#include "RendererResources.h"

/// <summary>
/// SRV Heapの番号ごとにTextureを持ち、空いた番号の再利用と、Pathから番号を引く対応を管理する。
/// 番号はSRV Heapの位置と同じで、Vectorの添字とも一致させる。GPUを待つかどうかは呼出し側が決める。
/// </summary>
class TextureSlots final {
public:
	/// <summary>
	/// 使える番号を返す。解放済みの番号を先に使い、無ければ末尾の次の番号を使う。
	/// </summary>
	/// <param name="capacity">使ってよい番号の数（この値は含まない）</param>
	/// <returns>使える番号。どちらも無ければstd::nullopt</returns>
	[[nodiscard]] std::optional<UINT> TryAllocate(UINT capacity) const;
	/// <summary>
	/// 番号の位置へTextureを置く。TryAllocateが返した番号だけを渡す。
	/// </summary>
	/// <param name="textureIndex">置く番号</param>
	/// <param name="texture">置くTexture</param>
	void Store(UINT textureIndex, TextureResource &&texture);
	/// <summary>
	/// 番号のTextureを捨て、次の割り当てで再利用できるようにする。GPUが使い終わった後だけ呼ぶ。
	/// 範囲外や、既に空の番号は何もしない。
	/// </summary>
	/// <param name="textureIndex">捨てる番号</param>
	void Release(UINT textureIndex);
	/// <summary>
	/// Pathの番号を探す。
	/// </summary>
	/// <param name="cacheKey">正規化したPath</param>
	/// <returns>見つかった番号。無ければstd::nullopt</returns>
	[[nodiscard]] std::optional<UINT> FindPath(const std::wstring &cacheKey) const;
	/// <summary>
	/// Pathと番号を対応付ける。同じPathが既にあれば元の対応を残す。
	/// </summary>
	/// <param name="cacheKey">正規化したPath</param>
	/// <param name="textureIndex">対応付ける番号</param>
	void AddPath(const std::wstring &cacheKey, UINT textureIndex);
	/// <summary>
	/// 生きているPathに含まれない対応を外し、その番号を返す。Textureは捨てないので、呼出し側がReleaseする。
	/// </summary>
	/// <param name="liveTextureKeys">まだ使われているPath</param>
	/// <returns>対応を外した番号</returns>
	[[nodiscard]] std::vector<UINT> TakeUnreferencedPaths(const std::unordered_set<std::wstring> &liveTextureKeys);
	/// <summary>
	/// 番号のTextureのShaderから読むViewを返す。
	/// </summary>
	/// <param name="textureIndex">番号</param>
	/// <returns>ViewのGPU側の位置</returns>
	D3D12_GPU_DESCRIPTOR_HANDLE Srv(UINT textureIndex) const;
	/// <summary>
	/// 番号のTextureのResourceを返す。
	/// </summary>
	/// <param name="textureIndex">番号</param>
	/// <returns>Resource</returns>
	ID3D12Resource *Resource(UINT textureIndex) const;

private:
	// 番号ごとのTexture。解放した番号は空のまま残す。
	std::vector<TextureResource> m_textures;
	// 解放して再利用を待つ番号。後から解放したものを先に使う。
	std::vector<UINT> m_freeIndices;
	// 正規化したPathから番号を引く対応。
	std::unordered_map<std::wstring, UINT> m_pathIndices;

};
