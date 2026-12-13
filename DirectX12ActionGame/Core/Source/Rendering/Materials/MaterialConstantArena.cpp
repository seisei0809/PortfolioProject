#include "pch.h"
#include "MaterialConstantArena.h"
#include "CoreUtilities.h"

/// <summary>
/// Frameごとの定数をGPUが参照し終わるまで独立して保持する。
/// </summary>
/// <param name="device">使用するDevice</param>
/// <param name="frameCount">Back Buffer数</param>
void MaterialConstantArena::Initialize(ID3D12Device *device, UINT frameCount) {

	static_assert(sizeof(MaterialConstants) <= ConstantStride);
	if (frameCount == 0 || frameCount > m_buffers.size()) {

		throw std::invalid_argument("マテリアル定数のフレーム数が不正です。");

	}
	D3D12_HEAP_PROPERTIES heap{};
	heap.Type = D3D12_HEAP_TYPE_UPLOAD;
	D3D12_RESOURCE_DESC description{};
	description.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	description.Width = static_cast<UINT64>(ConstantStride) * DrawCapacity;
	description.Height = 1;
	description.DepthOrArraySize = 1;
	description.MipLevels = 1;
	description.SampleDesc.Count = 1;
	description.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	for (UINT index = 0; index < frameCount; ++index) {

		CoreUtilities::CheckHResult(device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &description,
		                                                            D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                                            IID_PPV_ARGS(&m_buffers[index])),
		                            "Create material constant upload");
		D3D12_RANGE noRead{0, 0};
		CoreUtilities::CheckHResult(m_buffers[index]->Map(0, &noRead, reinterpret_cast<void **>(&m_mapped[index])),
		                            "Map material constant upload");

	}

}

/// <summary>
/// Fenceを待ち終えたFrameの領域を再利用する。
/// </summary>
/// <param name="frameIndex">Back Buffer番号</param>
void MaterialConstantArena::BeginFrame(UINT frameIndex) {

	if (frameIndex >= m_buffers.size() || !m_buffers[frameIndex]) {

		throw std::out_of_range("マテリアル定数のフレーム領域が確保されていません。");

	}
	m_frameIndex = frameIndex;
	m_drawCount = 0;

}

/// <summary>
/// 1 Draw分を未使用領域へ固定し、実行中Frameの定数を上書きしない。
/// </summary>
/// <param name="commands">記録先Command List</param>
/// <param name="constants">転送するMaterial値</param>
void MaterialConstantArena::Bind(ID3D12GraphicsCommandList *commands, const MaterialConstants &constants) {

	BindData(commands, &constants, sizeof(constants));

}

/// <summary>
/// 描画ごとに異なる定数をFrame別Upload領域へ保存する。
/// </summary>
/// <param name="commands">記録先Command List</param>
/// <param name="data">転送元</param>
/// <param name="size">転送Byte数</param>
/// <param name="rootParameter">定数を設定するRoot Parameter番号</param>
void MaterialConstantArena::BindData(ID3D12GraphicsCommandList *commands, const void *data, size_t size,
                                     UINT rootParameter) {

	if (data == nullptr || size == 0 || size > ConstantStride) {

		throw std::invalid_argument("描画定数の大きさは1バイトから256バイトにしてください。");

	}
	if (m_drawCount >= DrawCapacity) {

		throw std::runtime_error("マテリアルの描画定数の容量を超えました。");

	}
	const UINT offset = m_drawCount++ * ConstantStride;
	std::memcpy(m_mapped[m_frameIndex] + offset, data, size);
	commands->SetGraphicsRootConstantBufferView(rootParameter,
	                                            m_buffers[m_frameIndex]->GetGPUVirtualAddress() + offset);

}

/// <summary>
/// 256 Byteより大きい定数も、連続した未使用領域へ写してGPU位置を返す。
/// </summary>
/// <param name="data">複写元</param>
/// <param name="size">複写するByte数</param>
/// <returns>写した先のGPU位置</returns>
D3D12_GPU_VIRTUAL_ADDRESS MaterialConstantArena::Upload(const void *data, size_t size) {

	if (data == nullptr || size == 0) {

		throw std::invalid_argument("描画定数の複写元と大きさを指定してください。");

	}
	const UINT slots = static_cast<UINT>((size + ConstantStride - 1) / ConstantStride);
	if (m_drawCount + slots > DrawCapacity) {

		throw std::runtime_error("マテリアルの描画定数の容量を超えました。");

	}
	const UINT offset = m_drawCount * ConstantStride;
	m_drawCount += slots;
	std::memcpy(m_mapped[m_frameIndex] + offset, data, size);
	return m_buffers[m_frameIndex]->GetGPUVirtualAddress() + offset;

}
