#pragma once

#include <Core/CoreAPI.h>

struct ImageData;

// 復号済みの画像からGPUのTextureを作る処理。Effekseerの画像をRendererの転送で作り、余分な複製を持たせない。
using EffekseerTextureFactory = std::function<Microsoft::WRL::ComPtr<ID3D12Resource>(const ImageData &)>;

/// <summary>
/// Effekseer ManagerとEffekseerRendererDX12を所有し、Effect Assetの読込・再生・描画を行う。Effectと画像はGameAssets.packから読む。
/// 自前のParticleとは別系統で、EffekseerのHandleをそのまま再生Instance IDとして返す。
/// </summary>
class EffekseerSystem final {
public:
	/// <summary>
	/// 未初期化の状態で作る。描画の準備はInitializeで行う。
	/// </summary>
	EffekseerSystem();
	/// <summary>
	/// Effekseer Systemを破棄する。
	/// </summary>
	~EffekseerSystem();
	/// <summary>
	/// Effekseer SystemのCopyを禁止する。
	/// </summary>
	EffekseerSystem(const EffekseerSystem &) = delete;
	/// <summary>
	/// Effekseer SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	EffekseerSystem &operator=(const EffekseerSystem &) = delete;
	/// <summary>
	/// RendererのDeviceとCommand Queueを使ってManagerとRendererを構築する。
	/// </summary>
	/// <param name="device">Rendererと共有するD3D12 Device</param>
	/// <param name="commandQueue">Rendererと共有するDirect Command Queue</param>
	/// <param name="frameBufferCount">同時に飛ぶFrame数（Swap Chainのバッファ数）</param>
	/// <param name="colorFormat">描画先HDR Scene Colorの形式</param>
	/// <param name="depthFormat">Depth Testに使うDepth Bufferの形式</param>
	/// <param name="createTexture">Effectの画像からGPUのTextureを作る処理</param>
	/// <param name="maximumInstanceCount">同時に再生できるInstance数</param>
	void Initialize(ID3D12Device *device, ID3D12CommandQueue *commandQueue, std::uint32_t frameBufferCount,
	                DXGI_FORMAT colorFormat, DXGI_FORMAT depthFormat, EffekseerTextureFactory createTexture,
	                std::uint32_t maximumInstanceCount);
	/// <summary>
	/// 再生中のEffectとLoad済みAssetをすべて解放する。GPUが使い終わった後に呼ぶ。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// 初期化済みかどうかを確認する。
	/// </summary>
	/// <returns>初期化済みならtrue</returns>
	bool IsInitialized() const;
	/// <summary>
	/// Effect Assetを読み込む。同じPathはCacheを共有し、参照数だけ増やす。
	/// </summary>
	/// <param name="assetPath">Pack内のEffect File Path（.efkefcまたは.efk）</param>
	/// <param name="magnification">Effect全体へ掛ける読込時の拡大率</param>
	/// <returns>エフェクト素材の識別子</returns>
	std::uint32_t LoadEffect(const std::filesystem::path &assetPath, float magnification);
	/// <summary>
	/// Effect Assetの参照を1つ手放す。参照が無くなればCacheから外す。再生中のInstanceは終わるまで残る。
	/// </summary>
	/// <param name="effectId">LoadEffectで得たエフェクト素材の識別子</param>
	void ReleaseEffect(std::uint32_t effectId);
	/// <summary>
	/// Effectを再生する。
	/// </summary>
	/// <param name="effectId">LoadEffectで得たエフェクト素材の識別子</param>
	/// <param name="position">World空間の再生位置</param>
	/// <param name="rotationDegrees">X・Y・Z軸のEuler角（度）</param>
	/// <param name="scale">X・Y・Zの拡大率</param>
	/// <param name="speed">再生速度（1で通常）</param>
	/// <returns>再生Instance ID</returns>
	std::int32_t Play(std::uint32_t effectId, const DirectX::XMFLOAT3 &position,
	                  const DirectX::XMFLOAT3 &rotationDegrees, const DirectX::XMFLOAT3 &scale, float speed);
	/// <summary>
	/// 再生Instanceの位置を設定する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	/// <param name="position">World空間の位置</param>
	void SetLocation(std::int32_t instanceId, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// 再生InstanceのEuler角を設定する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	/// <param name="rotationDegrees">X・Y・Z軸のEuler角（度）</param>
	void SetRotation(std::int32_t instanceId, const DirectX::XMFLOAT3 &rotationDegrees);
	/// <summary>
	/// 再生Instanceの拡大率を設定する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	/// <param name="scale">X・Y・Zの拡大率</param>
	void SetScale(std::int32_t instanceId, const DirectX::XMFLOAT3 &scale);
	/// <summary>
	/// 再生Instanceの再生速度を設定する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	/// <param name="speed">再生速度（0で停止、1で通常）</param>
	void SetSpeed(std::int32_t instanceId, float speed);
	/// <summary>
	/// 再生Instanceがまだ存在するかを確認する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	/// <returns>再生中ならtrue</returns>
	bool IsPlaying(std::int32_t instanceId) const;
	/// <summary>
	/// 再生Instanceを即座に停止する。
	/// </summary>
	/// <param name="instanceId">Play で得た再生Instance ID</param>
	void Stop(std::int32_t instanceId);
	/// <summary>
	/// すべての再生Instanceを停止する。
	/// </summary>
	void StopAll();
	/// <summary>
	/// すべての再生Instanceの更新を一時停止または再開する（ヒットストップ用）。
	/// </summary>
	/// <param name="paused">一時停止する場合はtrue</param>
	void SetAllPaused(bool paused);
	/// <summary>
	/// Effectの時間を進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(float deltaSeconds);
	/// <summary>
	/// Scene Color Passの中でEffectをCommand Listへ描画する。
	/// </summary>
	/// <param name="commandList">Scene ColorとDepthが設定済みのCommand List</param>
	/// <param name="camera">描画に使うCamera</param>
	/// <param name="viewportWidth">Viewportの横幅</param>
	/// <param name="viewportHeight">Viewportの縦幅</param>
	/// <param name="frameIndex">GPU完了待ち済みのBack Buffer番号。対応する頂点・定数・Descriptorを再利用する</param>
	/// <returns>Effectを描画しCommand List状態を書き換えた場合はtrue</returns>
	bool Draw(ID3D12GraphicsCommandList *commandList, const CoreCameraData &camera, std::uint32_t viewportWidth,
	          std::uint32_t viewportHeight, std::uint32_t frameIndex);

private:
	struct Implementation;

	// Effekseerの管理・Frameごとの描画の資源・読み込んだEffectの実体。
	std::unique_ptr<Implementation> m_implementation;

};
