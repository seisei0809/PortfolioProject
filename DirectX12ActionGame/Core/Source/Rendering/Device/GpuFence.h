#pragma once

class WindowSystem;

/// <summary>
/// QueueのFence値と待機Eventを所有し、Frame・Upload・Resize・終了で同じGPU待機を使う。
/// </summary>
class GpuFence {
public:
	/// <summary>
	/// 途中で初期化が失敗した場合もEventを解放する。
	/// </summary>
	~GpuFence();
	/// <summary>
	/// DeviceとQueueへFenceを作り、Message処理の送り先を接続する。
	/// </summary>
	/// <param name="device">Fenceを作るDevice</param>
	/// <param name="queue">Signalを実行するQueue</param>
	/// <param name="window">待機中もMessageを処理するWindow</param>
	void Initialize(ID3D12Device *device, ID3D12CommandQueue *queue, WindowSystem &window);
	/// <summary>
	/// FenceとEventを正常に生成できたかを取得する。
	/// </summary>
	/// <returns>待機を実行できるならtrue</returns>
	bool IsReady() const;
	/// <summary>
	/// Queueへ次のFence値を記録する。
	/// </summary>
	/// <returns>記録したFence値</returns>
	uint64_t Signal();
	/// <summary>
	/// Device状態とMessageを確認しながら指定Fence値を待つ。
	/// </summary>
	/// <param name="fenceValue">完了を待つFence値</param>
	void WaitForFenceValue(uint64_t fenceValue);
	/// <summary>
	/// 指定のFence値までGPUが終わったかを、待たずに調べる。
	/// </summary>
	/// <param name="fenceValue">調べるFence値</param>
	/// <returns>終わっていればtrue</returns>
	bool IsCompleted(uint64_t fenceValue) const;
	/// <summary>
	/// EventとFenceへの参照を解放する。Queueの完了は呼出し側で先に待つ。
	/// </summary>
	void Reset();

private:
	// Fenceを生成したDeviceへの参照を保持する。
	Microsoft::WRL::ComPtr<ID3D12Device> m_device;
	// Signalを送るQueueへの参照を保持する。
	Microsoft::WRL::ComPtr<ID3D12CommandQueue> m_commandQueue;
	// Queueの完了値を保持するFenceを所有する。
	Microsoft::WRL::ComPtr<ID3D12Fence> m_fence;
	// GPU待機中にMessageを処理するWindowを参照する。
	WindowSystem *m_windowSystem = nullptr;
	// 完了通知用Eventを所有する。
	HANDLE m_fenceEvent = nullptr;
	// 次にQueueへ送るFence値を保持する。
	uint64_t m_nextFenceValue = 1;

};
