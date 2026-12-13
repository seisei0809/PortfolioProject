#pragma once

#include "MaterialTypes.h"

/// <summary>
/// FrameのFence完了後だけ再利用するMaterial定数のUpload領域を所有する。
/// </summary>
class MaterialConstantArena final {
public:
	/// <summary>
	/// Back Bufferごとに独立したUpload Bufferを確保する。
	/// </summary>
	/// <param name="device">Resourceを作るDevice</param>
	/// <param name="frameCount">同時に進行できるFrame数</param>
	void Initialize(ID3D12Device *device, UINT frameCount);
	/// <summary>
	/// Fence完了済みFrameの書き込み位置を先頭へ戻す。
	/// </summary>
	/// <param name="frameIndex">再利用が許可されたFrame番号</param>
	void BeginFrame(UINT frameIndex);
	/// <summary>
	/// 描画ごとの定数を別の256 Byte領域へ書き、b1へ設定する。
	/// </summary>
	/// <param name="commands">現在の描画Command List</param>
	/// <param name="constants">この描画で固定するMaterial値</param>
	void Bind(ID3D12GraphicsCommandList *commands, const MaterialConstants &constants);
	/// <summary>
	/// 256 Byte以内の描画定数を専用の未使用領域へ固定する。
	/// </summary>
	/// <param name="commands">描画Command List</param>
	/// <param name="data">複写元</param>
	/// <param name="size">複写するByte数</param>
	/// <param name="rootParameter">定数を設定するRoot Parameter番号</param>
	void BindData(ID3D12GraphicsCommandList *commands, const void *data, size_t size, UINT rootParameter = 7);
	/// <summary>
	/// 256 Byteより大きい定数も、連続した未使用領域へ写してGPU位置を返す。
	/// </summary>
	/// <param name="data">複写元</param>
	/// <param name="size">複写するByte数</param>
	/// <returns>写した先のGPU位置</returns>
	D3D12_GPU_VIRTUAL_ADDRESS Upload(const void *data, size_t size);

private:
	// Upload Buffer内の1定数のByte間隔を保持する。
	static constexpr UINT ConstantStride = D3D12_CONSTANT_BUFFER_DATA_PLACEMENT_ALIGNMENT;
	// Frameごとの上書きを防ぐ最大描画数を保持する。
	static constexpr UINT DrawCapacity = 4096;
	// 最大3 Frameの独立したUpload Resourceを保持する。
	std::array<Microsoft::WRL::ComPtr<ID3D12Resource>, 3> m_buffers;
	// Resourceの生存期間中Mapした書き込み先を保持する。
	std::array<std::uint8_t *, 3> m_mapped{};
	// 現在使用するBack Buffer番号を保持する。
	UINT m_frameIndex = 0;
	// このFrameですでに使用した定数の数を保持する。
	UINT m_drawCount = 0;

};
