#include "pch.h"
#include "GpuFence.h"

#include "CoreUtilities.h"
#include "WindowSystem.h"

// 待機中にDeviceの状態を再確認する間隔（ms）を保持する。
constexpr DWORD GpuWaitCheckMilliseconds = 100;

/// <summary>
/// 所有するEventとFenceを解放する。
/// </summary>
GpuFence::~GpuFence() {

	Reset();

}
/// <summary>
/// FenceとEventを生成して待機先へ接続する。
/// </summary>
/// <param name="device">生成元のDevice</param>
/// <param name="queue">Signal先のQueue</param>
/// <param name="window">Message処理を続けるWindow</param>
void GpuFence::Initialize(ID3D12Device *device, ID3D12CommandQueue *queue, WindowSystem &window) {

	if (device == nullptr || queue == nullptr || IsReady()) {

		throw std::invalid_argument("GpuFenceには未使用のインスタンスとデバイス、キューが必要です。");

	}
	m_device = device;
	m_commandQueue = queue;
	m_windowSystem = &window;
	CoreUtilities::CheckHResult(device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");
	m_nextFenceValue = 1;
	m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);
	if (m_fenceEvent == nullptr) {

		throw std::runtime_error("CreateEventに失敗しました。");

	}

}
/// <summary>
/// FenceとEventが接続されているかを取得する。
/// </summary>
/// <returns>接続済みならtrue</returns>
bool GpuFence::IsReady() const {

	return m_fence != nullptr && m_fenceEvent != nullptr;

}
/// <summary>
/// 所有するEventを閉じ、DeviceとQueueへの参照も解除する。
/// </summary>
void GpuFence::Reset() {

	if (m_fenceEvent != nullptr) {

		CloseHandle(m_fenceEvent);
		m_fenceEvent = nullptr;

	}
	m_fence.Reset();
	m_commandQueue.Reset();
	m_device.Reset();
	m_windowSystem = nullptr;

}
/// <summary>
/// Command QueueへFence Signalを発行し、今回のFence値を返す。
/// </summary>
/// <returns>SignalしたFence値を返す。</returns>
uint64_t GpuFence::Signal() {

	const uint64_t fenceValue = m_nextFenceValue;
	CoreUtilities::CheckHResult(m_commandQueue->Signal(m_fence.Get(), fenceValue), "CommandQueue Signal");

	++m_nextFenceValue;

	return fenceValue;

}

/// <summary>
/// 指定のFence値までGPUが終わったかを、待たずに調べる。
/// </summary>
/// <param name="fenceValue">調べるFence値</param>
/// <returns>終わっていればtrue</returns>
bool GpuFence::IsCompleted(uint64_t fenceValue) const {

	return m_fence != nullptr && m_fence->GetCompletedValue() >= fenceValue;

}

/// <summary>
/// Message処理とDevice切断の確認を続けながらFence完了を待つ。
/// </summary>
/// <param name="fenceValue">GPU完了待ちの対象Fence値</param>
void GpuFence::WaitForFenceValue(uint64_t fenceValue) {

	uint64_t completedValue = m_fence->GetCompletedValue();
	if (completedValue == std::numeric_limits<uint64_t>::max()) {

		// Device切断時のUINT64_MAXを、GPUが全作業を完了した値と扱わない。
		CoreUtilities::CheckHResult(m_device->GetDeviceRemovedReason(), "GPU fence device removed");
		throw std::runtime_error("GPUフェンスが不正な完了値を返しました。");

	}
	if (completedValue >= fenceValue) {

		return;

	}

	CoreUtilities::CheckHResult(m_fence->SetEventOnCompletion(fenceValue, m_fenceEvent), "Fence SetEventOnCompletion");
	while (completedValue < fenceValue) {

		// Frame待ち・Upload・Resize・終了処理で同じ待ち方を使う。
		// TimeoutはAllocatorの再利用許可ではなく、Device確認のためだけに使う。
		m_windowSystem->WaitForEvent(m_fenceEvent, GpuWaitCheckMilliseconds);
		CoreUtilities::CheckHResult(m_device->GetDeviceRemovedReason(), "GPU fence wait device removed");
		completedValue = m_fence->GetCompletedValue();

	}

}
