#include "pch.h"

#include "ResourceUploader.h"
#include "CoreUtilities.h"

/// <summary>
/// 転送用のCommand AllocatorとCommand Listを作る。
/// </summary>
/// <param name="device">作成に使うDevice</param>
/// <param name="queue">転送を実行するQueue。Rendererが所有する</param>
/// <param name="fence">完了を待つFence。Rendererが所有する</param>
void ResourceUploader::Create(ID3D12Device *device, ID3D12CommandQueue *queue, GpuFence &fence) {

	m_queue = queue;
	m_fence = &fence;
for (ResourceUploadContext &uploadContext : m_contexts) {

	CoreUtilities::CheckHResult(device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,
	                                                             IID_PPV_ARGS(&uploadContext.commandAllocator)),
	                            "CreateCommandAllocator ResourceUpload");
	CoreUtilities::CheckHResult(device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT,
	                                                        uploadContext.commandAllocator.Get(), nullptr,
	                                                        IID_PPV_ARGS(&uploadContext.commandList)),
	                            "CreateCommandList ResourceUpload");
	CoreUtilities::CheckHResult(uploadContext.commandList->Close(), "ResourceUpload CommandList Close");

}

}

/// <summary>
/// 一括の転送の途中かを返す。
/// </summary>
/// <returns>途中ならtrue</returns>
bool ResourceUploader::IsBatchActive() const {

	return m_batchActive;

}

/// <summary>
/// 複数の転送を1回の送信へまとめ始める。
/// </summary>
void ResourceUploader::BeginBatch() {

	if (m_batchActive) {

		return;

	}
	m_batchActive = true;
	BeginContext();

}

/// <summary>
/// まとめた転送をGPUへ送る。
/// </summary>
void ResourceUploader::EndBatch() {

	if (!m_batchActive) {

		return;

	}

	Submit();
	for (ResourceUploadContext &uploadContext : m_contexts) {

		if (uploadContext.fenceValue != 0) {

			m_fence->WaitForFenceValue(uploadContext.fenceValue);
			uploadContext.fenceValue = 0;

		}
		uploadContext.uploadBuffers.clear();

	}
	m_batchActive = false;

}

/// <summary>
/// 転送の命令を記録するCommand Listを返す。まとめが始まっていなければ始める。
/// </summary>
/// <returns>取得したResource Upload Command Listを返す。</returns>
ID3D12GraphicsCommandList *ResourceUploader::CommandList() {

	if (!m_batchActive) {

		BeginBatch();

	} else {

		BeginContext();

	}
	return m_contexts[m_activeIndex].commandList.Get();

}

/// <summary>
/// GPU Copy完了まで必要なUpload Bufferを現在Upload Contextへ保持する。
/// </summary>
/// <param name="uploadBuffer">CPUから書き込むUpload Buffer Resource</param>
void ResourceUploader::Keep(const ComPtr<ID3D12Resource> &uploadBuffer) {

	CommandList();
	m_contexts[m_activeIndex].uploadBuffers.push_back(uploadBuffer);

}

/// <summary>
/// 記録済みUpload Command ListをSubmitし、完了Fence値をContextへ保存する。
/// </summary>
void ResourceUploader::Submit() {

	if (m_activeIndex >= ResourceUploadContextCount) {

		return;

	}

	ResourceUploadContext &uploadContext = m_contexts[m_activeIndex];
	CoreUtilities::CheckHResult(uploadContext.commandList->Close(), "ResourceUpload CommandList Close");
	ID3D12CommandList *commandLists[] = {uploadContext.commandList.Get()};
	m_queue->ExecuteCommandLists(1, commandLists);
	uploadContext.fenceValue = m_fence->Signal();
	m_activeIndex = ResourceUploadContextCount;

}

/// <summary>
/// 送り終えてGPUの転送も終わった組の中間Bufferを、待たずに解放する。
/// 組は次に使う時まで中間Bufferを持ち続けるため、まとめて読み込んだ後に大きなBufferが残らないようにする。
/// </summary>
void ResourceUploader::ReleaseCompleted() {

	for (UINT index = 0; index < ResourceUploadContextCount; ++index) {

		ResourceUploadContext &uploadContext = m_contexts[index];
		if (index == m_activeIndex || uploadContext.fenceValue == 0 || !m_fence->IsCompleted(uploadContext.fenceValue)) {

			continue;

		}
		uploadContext.fenceValue = 0;
		uploadContext.uploadBuffers.clear();

	}

}
/// <summary>
/// 使い終わった転送の組を選んで開く。GPUが使用中なら待つ。
/// </summary>
void ResourceUploader::BeginContext() {

	if (m_activeIndex < ResourceUploadContextCount) {

		return;

	}

	ResourceUploadContext &uploadContext = m_contexts[m_nextIndex];
	if (uploadContext.fenceValue != 0) {

		m_fence->WaitForFenceValue(uploadContext.fenceValue);
		uploadContext.fenceValue = 0;

	}
	uploadContext.uploadBuffers.clear();
	CoreUtilities::CheckHResult(uploadContext.commandAllocator->Reset(), "ResourceUpload CommandAllocator Reset");
	CoreUtilities::CheckHResult(uploadContext.commandList->Reset(uploadContext.commandAllocator.Get(), nullptr),
	                            "ResourceUpload CommandList Reset");

	m_activeIndex = m_nextIndex;
	m_nextIndex = (m_nextIndex + 1) % ResourceUploadContextCount;

}
