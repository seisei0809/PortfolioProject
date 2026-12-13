#pragma once

#include "GpuFence.h"
#include "RendererResources.h"

/// <summary>
/// Texture / MeshのGPUへの転送に使うCommand Listを交互に使い回し、転送が終わるまで中間Bufferを持つ。
/// 一括の転送（Batch）の間は、送ったCommand Listの完了をBatchの終わりにまとめて待つ。
/// </summary>
class ResourceUploader final {
public:
	/// <summary>
	/// 転送用のCommand AllocatorとCommand Listを作る。
	/// </summary>
	/// <param name="device">作成に使うDevice</param>
	/// <param name="queue">転送を実行するQueue。Rendererが所有する</param>
	/// <param name="fence">完了を待つFence。Rendererが所有する</param>
	void Create(ID3D12Device *device, ID3D12CommandQueue *queue, GpuFence &fence);
	/// <summary>
	/// 一括の転送を始める。始まっていれば何もしない。
	/// </summary>
	void BeginBatch();
	/// <summary>
	/// 記録中の転送を送り、すべての転送の完了を待って中間Bufferを解放する。
	/// </summary>
	void EndBatch();
	/// <summary>
	/// 一括の転送の途中かを返す。
	/// </summary>
	/// <returns>途中ならtrue</returns>
	bool IsBatchActive() const;
	/// <summary>
	/// 転送の命令を記録するCommand Listを返す。一括の転送が始まっていなければ始める。
	/// </summary>
	/// <returns>記録中のCommand List</returns>
	ID3D12GraphicsCommandList *CommandList();
	/// <summary>
	/// 転送が終わるまで中間Bufferを持つ。
	/// </summary>
	/// <param name="uploadBuffer">転送元の中間Buffer</param>
	void Keep(const ComPtr<ID3D12Resource> &uploadBuffer);
	/// <summary>
	/// 記録中のCommand Listを閉じてQueueへ送る。記録中でなければ何もしない。
	/// </summary>
	void Submit();
	/// <summary>
	/// 送り終えてGPUの転送も終わった組の中間Bufferを、待たずに解放する。毎Frameの始めに呼ぶ。
	/// </summary>
	void ReleaseCompleted();

private:
	/// <summary>
	/// 次のCommand Listを、前の使用の完了を待ってから記録できる状態にする。
	/// </summary>
	void BeginContext();

	// 交互に使う転送用のCommand Listと中間Bufferを保持する。
	std::array<ResourceUploadContext, ResourceUploadContextCount> m_contexts;
	// 転送を実行するQueueを借りて保持する。Rendererが所有し、Rendererより長く生きない。
	ID3D12CommandQueue *m_queue = nullptr;
	// 完了を待つFenceを借りて保持する。Rendererが所有する。
	GpuFence *m_fence = nullptr;
	// 記録中のCommand Listの番号を保持する。記録中でなければ要素数。
	UINT m_activeIndex = ResourceUploadContextCount;
	// 次に使うCommand Listの番号を保持する。
	UINT m_nextIndex = 0;
	// 一括の転送の途中かを保持する。
	bool m_batchActive = false;

};
