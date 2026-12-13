#include "pch.h"
#include "EffekseerSystem.h"

#include "AssetPack.h"
#include "ImageLoader.h"

namespace {

// Effekseerの再生速度は「1フレーム=1/60秒」基準なので、秒をフレームへ換算する係数を保持する。
constexpr float EffekseerFramesPerSecond = 60.0f;
// 1回のUpdateで進める最大秒数を保持する。長いFrame落ちでEffectが飛ばないようにする。
constexpr float MaximumUpdateSeconds = 0.1f;
// 1回の描画で扱うSprite数の上限を保持する。
constexpr int MaximumSpriteCount = 8000;

/// <summary>
/// Effekseerが渡すUTF-16 PathをAssetStoreのLogical Pathへ変換する。
/// </summary>
/// <param name="path">UTF-16のPath</param>
/// <returns>Pack内のLogical Path</returns>
std::filesystem::path ToLogicalPath(const char16_t *path) {

	return std::filesystem::path(reinterpret_cast<const wchar_t *>(path));

}

/// <summary>
/// Pack内のByte列を読むEffekseer File Readerを表す。Memoryはpackが所有するため複製しない。
/// </summary>
class PackFileReader final : public Effekseer::FileReader {
public:
	/// <summary>
	/// Pack内Dataを指すReaderを構築する。
	/// </summary>
	/// <param name="view">Pack内のData範囲</param>
	explicit PackFileReader(const AssetView &view) : m_view(view) {

	}
	/// <summary>
	/// 現在位置からDataを読む。
	/// </summary>
	/// <param name="buffer">読み込み先</param>
	/// <param name="size">読み込みたいByte数</param>
	/// <returns>実際に読めたByte数</returns>
	size_t Read(void *buffer, size_t size) override {

		const size_t remaining = m_view.size - m_position;
		const size_t readSize = std::min(size, remaining);
		if (readSize > 0) {

			std::memcpy(buffer, m_view.data + m_position, readSize);
			m_position += readSize;

		}
		return readSize;

	}
	/// <summary>
	/// 読み取り位置を移動する。
	/// </summary>
	/// <param name="position">先頭からのByte位置</param>
	void Seek(int position) override {

		m_position = std::clamp<size_t>(static_cast<size_t>(std::max(position, 0)), 0, m_view.size);

	}
	/// <summary>
	/// 現在の読み取り位置を返す。
	/// </summary>
	/// <returns>先頭からのByte位置</returns>
	int GetPosition() const override {

		return static_cast<int>(m_position);

	}
	/// <summary>
	/// Dataの長さを返す。
	/// </summary>
	/// <returns>全体のByte数</returns>
	size_t GetLength() const override {

		return m_view.size;

	}

private:
	// Pack内のData範囲を保持する。
	AssetView m_view;
	// 現在の読み取り位置を保持する。
	size_t m_position = 0;

};

/// <summary>
/// Texture・Model・Material・CurveのLoaderへ渡す、AssetStoreを読むFile Interfaceを表す。
/// </summary>
class PackFileInterface final : public Effekseer::FileInterface {
public:
	/// <summary>
	/// Pack内のFileを開く。無ければnullptrを返す。
	/// </summary>
	/// <param name="path">UTF-16のLogical Path</param>
	/// <returns>見つかったFileのReader</returns>
	Effekseer::FileReaderRef OpenRead(const char16_t *path) override {

		return TryOpenRead(path);

	}
	/// <summary>
	/// Pack内のFileを開く。失敗しても例外にせずnullptrを返す。
	/// </summary>
	/// <param name="path">UTF-16のLogical Path</param>
	/// <returns>見つかったFileのReader</returns>
	Effekseer::FileReaderRef TryOpenRead(const char16_t *path) override {

		try {

			const std::filesystem::path logicalPath = ToLogicalPath(path);
			if (!AssetStore::Contains(logicalPath)) {

				return nullptr;

			}
			return Effekseer::MakeRefPtr<PackFileReader>(AssetStore::Read(logicalPath));

		} catch (...) {

			return nullptr;

		}

	}
	/// <summary>
	/// Packは読み取り専用なので書き込みは常に拒否する。
	/// </summary>
	/// <param name="path">UTF-16のPath</param>
	/// <returns>常にnullptr</returns>
	Effekseer::FileWriterRef OpenWrite(const char16_t *path) override {

		(void)path;
		return nullptr;

	}

};

/// <summary>
/// Effectの画像をRendererの転送でGPUへ送り、そのTextureをEffekseerへ渡す。標準のLoaderは画像ごとに転送用のBufferとCPU側の複製を持ち続けるため使わない。
/// 縮小版（Mipmap）は作らない。外部のCommand Listへ描くと粗い段が選ばれて大きな板がぼやけるため。読めない画像は内側の標準Loaderへ任せる。
/// </summary>
class UploadedTextureLoader final : public Effekseer::TextureLoader {
public:
	/// <summary>
	/// 内側のLoader・GPUのDevice・Textureを作る処理を受け取って構築する。
	/// </summary>
	/// <param name="inner">読めない画像を任せる標準のLoader</param>
	/// <param name="graphicsDevice">Effekseerの描画Device</param>
	/// <param name="createTexture">復号済みの画像からGPUのTextureを作る処理</param>
	UploadedTextureLoader(Effekseer::TextureLoaderRef inner, Effekseer::Backend::GraphicsDeviceRef graphicsDevice,
	                      EffekseerTextureFactory createTexture)
	    : m_inner(std::move(inner)), m_graphicsDevice(std::move(graphicsDevice)), m_createTexture(std::move(createTexture)) {

	}
	/// <summary>
	/// Pack内の画像を復号してGPUへ送り、Effekseerの画像として返す。
	/// </summary>
	/// <param name="path">UTF-16のPath</param>
	/// <param name="textureType">Textureの種類</param>
	/// <returns>読み込んだTexture。失敗時はnullptr</returns>
	Effekseer::TextureRef Load(const char16_t *path, Effekseer::TextureType textureType) override {

		const std::filesystem::path logicalPath = ToLogicalPath(path);
		if (!AssetStore::Contains(logicalPath)) {

			return m_inner != nullptr ? m_inner->Load(path, textureType) : nullptr;

		}

		// 画素は転送後に捨て、GPUのTextureだけを残す。
		Microsoft::WRL::ComPtr<ID3D12Resource> resource = m_createTexture(ImageLoader::LoadImage(logicalPath));
		Effekseer::Backend::TextureRef backend = EffekseerRendererDX12::CreateTexture(m_graphicsDevice, resource.Get());
		if (backend == nullptr) {

			return nullptr;

		}
		auto texture = Effekseer::MakeRefPtr<Effekseer::Texture>();
		texture->SetBackend(backend);
		m_resources.emplace(texture.Get(), std::move(resource));
		return texture;

	}
	/// <summary>
	/// Memory上のDataは標準のLoaderでMipmapなしに読み込む。
	/// </summary>
	/// <param name="data">画像Data</param>
	/// <param name="size">DataのByte数</param>
	/// <param name="textureType">Textureの種類</param>
	/// <param name="isMipMapEnabled">無視され、常にfalseとして扱う</param>
	/// <returns>読み込んだTexture</returns>
	Effekseer::TextureRef Load(const void *data, int32_t size, Effekseer::TextureType textureType,
	                           bool isMipMapEnabled) override {

		(void)isMipMapEnabled;
		return m_inner != nullptr ? m_inner->Load(data, size, textureType, false) : nullptr;

	}
	/// <summary>
	/// 自分で作ったTextureは保持を外し、それ以外は標準のLoaderへ任せる。
	/// </summary>
	/// <param name="data">破棄するTexture</param>
	void Unload(Effekseer::TextureRef data) override {

		if (data != nullptr && m_resources.erase(data.Get()) > 0) {

			return;

		}
		if (m_inner != nullptr) {

			m_inner->Unload(std::move(data));

		}

	}

private:
	// 読めない画像を任せる標準のLoaderを保持する。
	Effekseer::TextureLoaderRef m_inner;
	// Effekseerの描画Deviceを保持する。
	Effekseer::Backend::GraphicsDeviceRef m_graphicsDevice;
	// 復号済みの画像からGPUのTextureを作る処理を保持する。
	EffekseerTextureFactory m_createTexture;
	// 自分で作ったTextureのGPU Resourceを、Effekseerの画像ごとに保持する。
	std::unordered_map<const Effekseer::Texture *, Microsoft::WRL::ComPtr<ID3D12Resource>> m_resources;

};

/// <summary>
/// 内側のTexture Loaderを包み、Mipmapを常に無効にして読み込むLoaderを表す。
/// </summary>
class NoMipTextureLoader final : public Effekseer::TextureLoader {
public:
	/// <summary>
	/// 内側のLoaderとFile Interfaceを受け取って構築する。
	/// </summary>
	/// <param name="inner">実際にTextureを生成するLoader</param>
	/// <param name="fileInterface">Pathからデータを読むFile Interface</param>
	NoMipTextureLoader(Effekseer::TextureLoaderRef inner, Effekseer::FileInterfaceRef fileInterface)
	    : m_inner(std::move(inner)), m_fileInterface(std::move(fileInterface)) {

	}
	/// <summary>
	/// Pathからファイルを全読みし、Mipmapなしで読み込む。
	/// </summary>
	/// <param name="path">UTF-16のPath</param>
	/// <param name="textureType">Textureの種類</param>
	/// <returns>読み込んだTexture。失敗時はnullptr</returns>
	Effekseer::TextureRef Load(const char16_t *path, Effekseer::TextureType textureType) override {

		if (m_inner == nullptr || m_fileInterface == nullptr) {

			return nullptr;

		}

		// ファイル全体をMemoryへ読み、Mipmap無効の経路へ渡す。
		Effekseer::FileReaderRef reader = m_fileInterface->TryOpenRead(path);
		if (reader == nullptr) {

			return nullptr;

		}
		const size_t length = reader->GetLength();
		std::vector<uint8_t> data(length);
		if (length > 0 && reader->Read(data.data(), length) != length) {

			return nullptr;

		}
		return m_inner->Load(data.data(), static_cast<int32_t>(length), textureType, false);

	}
	/// <summary>
	/// Memory上のDataをMipmapなしで読み込む。
	/// </summary>
	/// <param name="data">画像Data</param>
	/// <param name="size">DataのByte数</param>
	/// <param name="textureType">Textureの種類</param>
	/// <param name="isMipMapEnabled">無視され、常にfalseとして扱う</param>
	/// <returns>読み込んだTexture</returns>
	Effekseer::TextureRef Load(const void *data, int32_t size, Effekseer::TextureType textureType,
	                           bool isMipMapEnabled) override {

		(void)isMipMapEnabled;
		return m_inner != nullptr ? m_inner->Load(data, size, textureType, false) : nullptr;

	}
	/// <summary>
	/// Textureの破棄を内側のLoaderへ委譲する。
	/// </summary>
	/// <param name="data">破棄するTexture</param>
	void Unload(Effekseer::TextureRef data) override {

		if (m_inner != nullptr) {

			m_inner->Unload(std::move(data));

		}

	}

private:
	// 実際にTextureを生成する内側のLoaderを保持する。
	Effekseer::TextureLoaderRef m_inner;
	// Pathからデータを読むFile Interfaceを保持する。
	Effekseer::FileInterfaceRef m_fileInterface;

};

/// <summary>
/// Effect File本体をAssetStoreから読むLoaderを表す。
/// </summary>
class PackEffectLoader final : public Effekseer::EffectLoader {
public:
	/// <summary>
	/// Effect File本体のByte列を取得する。Memoryはpackが所有する。
	/// </summary>
	/// <param name="path">UTF-16のLogical Path</param>
	/// <param name="data">Byte列の先頭を書き込む出力先</param>
	/// <param name="size">Byte数を書き込む出力先</param>
	/// <returns>読めた場合はtrue</returns>
	bool Load(const char16_t *path, void *&data, int32_t &size) override {

		try {

			const std::filesystem::path logicalPath = ToLogicalPath(path);
			if (!AssetStore::Contains(logicalPath)) {

				return false;

			}
			const AssetView view = AssetStore::Read(logicalPath);
			data = const_cast<std::uint8_t *>(view.data);
			size = static_cast<int32_t>(view.size);
			return true;

		} catch (...) {

			return false;

		}

	}
	/// <summary>
	/// Pack内Memoryを借りているだけなので解放しない。
	/// </summary>
	/// <param name="data">Loadで返したByte列</param>
	/// <param name="size">Byte数</param>
	void Unload(void *data, int32_t size) override {

		(void)data;
		(void)size;

	}

};

/// <summary>
/// エンジンのEuler角（度）を、EffekseerのSetRotationへ渡すラジアンへ変換する。LHのManagerでは+Zに作ったEffectが-Zを向くため、Yawへ180度を足す。
/// その回転でEffect自身のX軸とZ軸も逆を向くので、XとZの角度は符号を反転して渡す。
/// </summary>
/// <param name="degrees">エンジンのX・Y・Z軸の角度（度）。Yは+Zを0度として+X側へ回るYaw、Xは正で下を向く</param>
/// <returns>X・Y・Z軸の角度（ラジアン）</returns>
Effekseer::Vector3D ToEffekseerRotation(const DirectX::XMFLOAT3 &degrees) {

	return Effekseer::Vector3D(DirectX::XMConvertToRadians(-degrees.x), DirectX::XMConvertToRadians(degrees.y + 180.0f),
	                           DirectX::XMConvertToRadians(-degrees.z));

}

} // namespace

/// <summary>
/// Load済みEffect Assetの共有Cache項目を表す。
/// </summary>
struct EffekseerEffectEntry {

	// 読み込んだEffect Assetを保持する。
	Effekseer::EffectRef effect;
	// Cache Keyに使ったPathを保持する。
	std::string path;
	// 読込時の拡大率を保持する。
	float magnification = 1.0f;
	// 参照数を保持する。
	int referenceCount = 0;

};

/// <summary>
/// 同じFenceで再利用するEffekseerの描画Resource一式を保持する。
/// </summary>
struct EffekseerFrameResources {

	// 動的な頂点BufferとShader状態を所有する、このFrame専用のRendererを保持する。
	EffekseerRenderer::RendererRef renderer;
	// このFrameで使うConstant Bufferの割り当て元を保持する。
	Effekseer::RefPtr<EffekseerRenderer::SingleFrameMemoryPool> memoryPool;
	// このFrameのDescriptor Heapと描画記録の接続先を保持する。
	Effekseer::RefPtr<EffekseerRenderer::CommandList> commandList;
	// このFrameのRendererへSpriteの描画を渡す部品を保持する。
	Effekseer::SpriteRendererRef sprite;
	// このFrameのRendererへRibbonの描画を渡す部品を保持する。
	Effekseer::RibbonRendererRef ribbon;
	// このFrameのRendererへRingの描画を渡す部品を保持する。
	Effekseer::RingRendererRef ring;
	// このFrameのRendererへTrackの描画を渡す部品を保持する。
	Effekseer::TrackRendererRef track;
	// このFrameのRendererへModelの描画を渡す部品を保持する。
	Effekseer::ModelRendererRef model;
	/// <summary>
	/// Simulationを複製せず、今回の描画先だけを切り替える。
	/// </summary>
	/// <param name="manager">Effectと再生Instanceを共有するManager</param>
	void Bind(const Effekseer::ManagerRef &manager) const {

		manager->SetSpriteRenderer(sprite);
		manager->SetRibbonRenderer(ribbon);
		manager->SetRingRenderer(ring);
		manager->SetTrackRenderer(track);
		manager->SetModelRenderer(model);

	}

};

/// <summary>
/// EffekseerのManager・Frameごとの描画Resource・読み込んだEffectを持つ、内部の状態。
/// </summary>
struct EffekseerSystem::Implementation {

	// SimulationとEffect Assetを共有するManagerを保持する。
	Effekseer::ManagerRef manager;
	// Back BufferのFenceと同じ単位で再利用する描画Resourceを保持する。
	std::vector<EffekseerFrameResources> frames;
	// Effect IDからCache項目へのMapを保持する。
	std::unordered_map<std::uint32_t, EffekseerEffectEntry> effects;
	// PathからEffect IDへのMapを保持する。
	std::unordered_map<std::string, std::uint32_t> effectIdsByPath;
	// 次に割り当てるEffect IDを保持する。
	std::uint32_t nextEffectId = 1;
	// 経過秒数を保持する。Materialの時間入力に使う。
	float elapsedSeconds = 0.0f;
	// 直近に描画したCameraのWorld位置を保持する。
	Effekseer::Vector3D viewerPosition = Effekseer::Vector3D(0.0f, 0.0f, 0.0f);

};

/// <summary>
/// 未初期化の状態で作る。描画の準備はInitializeで行う。
/// </summary>
EffekseerSystem::EffekseerSystem() : m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Effekseer Systemを破棄する。
/// </summary>
EffekseerSystem::~EffekseerSystem() {

	Shutdown();

}

/// <summary>
/// RendererのDeviceとCommand Queueを使ってManagerとRendererを構築する。
/// </summary>
/// <param name="device">Rendererと共有するD3D12 Device</param>
/// <param name="commandQueue">Rendererと共有するDirect Command Queue</param>
/// <param name="frameBufferCount">同時に飛ぶFrame数（Swap Chainのバッファ数）</param>
/// <param name="colorFormat">描画先HDR Scene Colorの形式</param>
/// <param name="depthFormat">Depth Testに使うDepth Bufferの形式</param>
void EffekseerSystem::Initialize(ID3D12Device *device, ID3D12CommandQueue *commandQueue, std::uint32_t frameBufferCount,
                                 DXGI_FORMAT colorFormat, DXGI_FORMAT depthFormat, EffekseerTextureFactory createTexture,
                                 std::uint32_t maximumInstanceCount) {

	if (m_implementation->manager != nullptr) {

		throw std::runtime_error("EffekseerSystemはすでに初期化されています。");

	}
	if (device == nullptr || commandQueue == nullptr || frameBufferCount == 0 || !createTexture) {

		throw std::invalid_argument("EffekseerSystemにはデバイス、コマンドキュー、フレーム数、Textureを作る処理が必要です。");

	}

	// RendererはLLGI経由でDeviceとQueueを共有する。Textureの生成と転送もこのQueueで行われる。
	Effekseer::Backend::GraphicsDeviceRef graphicsDevice =
	    EffekseerRendererDX12::CreateGraphicsDevice(device, commandQueue, static_cast<int32_t>(frameBufferCount));
	// Command Listだけを分けても、Renderer内部のUpload頂点Bufferは毎回先頭へ書き戻される。
	// 頂点・定数・Descriptorを同じFenceの単位へまとめ、GPUが使用中の別Frameへ書かない。
	std::vector<EffekseerFrameResources> frames(frameBufferCount);
	for (EffekseerFrameResources &frame : frames) {

		DXGI_FORMAT renderTargetFormat = colorFormat;
		frame.renderer = EffekseerRendererDX12::Create(graphicsDevice, &renderTargetFormat, 1, depthFormat, false,
		                                               MaximumSpriteCount);
		if (frame.renderer == nullptr) {

			throw std::runtime_error("Effekseerのフレーム用レンダラーの作成に失敗しました。");

		}
		frame.memoryPool = EffekseerRenderer::CreateSingleFrameMemoryPool(graphicsDevice);
		if (frame.memoryPool == nullptr) {

			throw std::runtime_error("Effekseerのフレーム用メモリプールの作成に失敗しました。");

		}
		frame.commandList = EffekseerRenderer::CreateCommandList(graphicsDevice, frame.memoryPool);
		if (frame.commandList == nullptr) {

			throw std::runtime_error("Effekseerのフレームリソースの作成に失敗しました。");

		}
		frame.sprite = frame.renderer->CreateSpriteRenderer();
		frame.ribbon = frame.renderer->CreateRibbonRenderer();
		frame.ring = frame.renderer->CreateRingRenderer();
		frame.track = frame.renderer->CreateTrackRenderer();
		frame.model = frame.renderer->CreateModelRenderer();

	}

	// エンジンは左手系なので、Effectを読み込む前に座標系を合わせる。
	Effekseer::ManagerRef manager = Effekseer::Manager::Create(static_cast<int>(maximumInstanceCount));
	manager->SetCoordinateSystem(Effekseer::CoordinateSystem::LH);
	frames.front().Bind(manager);
	const EffekseerRenderer::RendererRef &renderer = frames.front().renderer;

	// 参照するFileはすべてGameAssets.pack内にある。Loaderには同じFile Interfaceを渡す。
	auto fileInterface = Effekseer::MakeRefPtr<PackFileInterface>();
	manager->GetSetting()->SetEffectLoader(Effekseer::MakeRefPtr<PackEffectLoader>());
	Effekseer::TextureLoaderRef standardLoader =
	    Effekseer::MakeRefPtr<NoMipTextureLoader>(renderer->CreateTextureLoader(fileInterface), fileInterface);
	manager->SetTextureLoader(Effekseer::MakeRefPtr<UploadedTextureLoader>(standardLoader, graphicsDevice, std::move(createTexture)));
	manager->SetModelLoader(renderer->CreateModelLoader(fileInterface));
	manager->SetMaterialLoader(renderer->CreateMaterialLoader(fileInterface));
	manager->SetCurveLoader(Effekseer::MakeRefPtr<Effekseer::CurveLoader>(fileInterface));

	// 読込とSimulationは共有し、描画ResourceだけをFrameごとに所有する。
	m_implementation->frames = std::move(frames);
	m_implementation->manager = manager;

}

/// <summary>
/// 再生中のEffectとLoad済みAssetをすべて解放する。GPUが使い終わった後に呼ぶ。
/// </summary>
void EffekseerSystem::Shutdown() {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->StopAllEffects();

	}
	m_implementation->effects.clear();
	m_implementation->effectIdsByPath.clear();
	m_implementation->manager.Reset();
	m_implementation->frames.clear();

}

/// <summary>
/// 初期化済みかどうかを確認する。
/// </summary>
/// <returns>初期化済みならtrue</returns>
bool EffekseerSystem::IsInitialized() const {

	return m_implementation->manager != nullptr;

}

/// <summary>
/// Effect Assetを読み込む。同じPathはCacheを共有し、参照数だけ増やす。
/// </summary>
/// <param name="assetPath">Pack内のEffect File Path（.efkefcまたは.efk）</param>
/// <param name="magnification">Effect全体へ掛ける読込時の拡大率</param>
/// <returns>エフェクト素材の識別子</returns>
std::uint32_t EffekseerSystem::LoadEffect(const std::filesystem::path &assetPath, float magnification) {

	Implementation &state = *m_implementation;
	if (state.manager == nullptr) {

		throw std::runtime_error("EffekseerSystemは初期化されていません。");

	}

	// Pathの揺れ（区切り文字・大文字小文字の正規化はPack側）を吸収したKeyで、同じEffectを共有する。
	const std::string key =
	    AssetPack::NormalizeLogicalPath(assetPath.generic_string()) + "|" + std::to_string(magnification);
	const auto cached = state.effectIdsByPath.find(key);
	if (cached != state.effectIdsByPath.end()) {

		++state.effects.at(cached->second).referenceCount;
		return cached->second;

	}

	const std::string logicalPath = AssetPack::NormalizeLogicalPath(assetPath.generic_string());
	if (!AssetStore::Contains(logicalPath)) {

		throw AssetNotFoundError("GameAssets.packにEffekseerエフェクトが見つかりません: " + logicalPath);

	}
	const std::u16string path16 = std::filesystem::path(logicalPath).generic_u16string();
	Effekseer::EffectRef effect = Effekseer::Effect::Create(state.manager, path16.c_str(), magnification);
	if (effect == nullptr) {

		throw std::runtime_error("Effekseerエフェクトの読み込みに失敗しました: " + logicalPath);

	}

	const std::uint32_t effectId = state.nextEffectId++;
	EffekseerEffectEntry entry;
	entry.effect = effect;
	entry.path = key;
	entry.magnification = magnification;
	entry.referenceCount = 1;
	state.effects.emplace(effectId, std::move(entry));
	state.effectIdsByPath.emplace(key, effectId);
	return effectId;

}

/// <summary>
/// Effect Assetの参照を1つ手放す。参照が無くなればCacheから外す。再生中のInstanceは終わるまで残る。
/// </summary>
/// <param name="effectId">LoadEffectで得たエフェクト素材の識別子</param>
void EffekseerSystem::ReleaseEffect(std::uint32_t effectId) {

	Implementation &state = *m_implementation;
	const auto iterator = state.effects.find(effectId);
	if (iterator == state.effects.end()) {

		return;

	}
	if (--iterator->second.referenceCount <= 0) {

		state.effectIdsByPath.erase(iterator->second.path);
		state.effects.erase(iterator);

	}

}

/// <summary>
/// Effectを再生する。
/// </summary>
/// <param name="effectId">LoadEffectで得たエフェクト素材の識別子</param>
/// <param name="position">World空間の再生位置</param>
/// <param name="rotationDegrees">X・Y・Z軸のEuler角（度）</param>
/// <param name="scale">X・Y・Zの拡大率</param>
/// <param name="speed">再生速度（1で通常）</param>
/// <returns>再生Instance ID</returns>
std::int32_t EffekseerSystem::Play(std::uint32_t effectId, const DirectX::XMFLOAT3 &position,
                                   const DirectX::XMFLOAT3 &rotationDegrees, const DirectX::XMFLOAT3 &scale,
                                   float speed) {

	Implementation &state = *m_implementation;
	const auto iterator = state.effects.find(effectId);
	if (state.manager == nullptr || iterator == state.effects.end()) {

		throw std::runtime_error("Effekseerエフェクトのハンドルが不正です。");

	}

	const Effekseer::Handle handle =
	    state.manager->Play(iterator->second.effect, Effekseer::Vector3D(position.x, position.y, position.z));
	if (handle < 0) {

		throw std::runtime_error("Effekseerエフェクトを再生できませんでした。同時再生数の上限を確認してください。");

	}
	const Effekseer::Vector3D rotation = ToEffekseerRotation(rotationDegrees);
	state.manager->SetRotation(handle, rotation.X, rotation.Y, rotation.Z);
	state.manager->SetScale(handle, scale.x, scale.y, scale.z);
	state.manager->SetSpeed(handle, speed);
	return handle;

}

/// <summary>
/// 再生Instanceの位置を設定する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
/// <param name="position">World空間の位置</param>
void EffekseerSystem::SetLocation(std::int32_t instanceId, const DirectX::XMFLOAT3 &position) {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->SetLocation(instanceId, position.x, position.y, position.z);

	}

}

/// <summary>
/// 再生InstanceのEuler角を設定する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
/// <param name="rotationDegrees">X・Y・Z軸のEuler角（度）</param>
void EffekseerSystem::SetRotation(std::int32_t instanceId, const DirectX::XMFLOAT3 &rotationDegrees) {

	if (m_implementation->manager != nullptr) {

		const Effekseer::Vector3D rotation = ToEffekseerRotation(rotationDegrees);
		m_implementation->manager->SetRotation(instanceId, rotation.X, rotation.Y, rotation.Z);

	}

}

/// <summary>
/// 再生Instanceの拡大率を設定する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
/// <param name="scale">X・Y・Zの拡大率</param>
void EffekseerSystem::SetScale(std::int32_t instanceId, const DirectX::XMFLOAT3 &scale) {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->SetScale(instanceId, scale.x, scale.y, scale.z);

	}

}

/// <summary>
/// 再生Instanceの再生速度を設定する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
/// <param name="speed">再生速度（0で停止、1で通常）</param>
void EffekseerSystem::SetSpeed(std::int32_t instanceId, float speed) {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->SetSpeed(instanceId, speed);

	}

}

/// <summary>
/// 再生Instanceがまだ存在するかを確認する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
/// <returns>再生中ならtrue</returns>
bool EffekseerSystem::IsPlaying(std::int32_t instanceId) const {

	return m_implementation->manager != nullptr && m_implementation->manager->Exists(instanceId);

}

/// <summary>
/// 再生Instanceを即座に停止する。
/// </summary>
/// <param name="instanceId">Play で得た再生Instance ID</param>
void EffekseerSystem::Stop(std::int32_t instanceId) {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->StopEffect(instanceId);

	}

}

/// <summary>
/// すべての再生Instanceを停止する。
/// </summary>
void EffekseerSystem::StopAll() {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->StopAllEffects();

	}

}

/// <summary>
/// すべての再生Instanceの更新を一時停止または再開する（ヒットストップ用）。
/// </summary>
/// <param name="paused">一時停止する場合はtrue</param>
void EffekseerSystem::SetAllPaused(bool paused) {

	if (m_implementation->manager != nullptr) {

		m_implementation->manager->SetPausedToAllEffects(paused);

	}

}

/// <summary>
/// Effectの時間を進める。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void EffekseerSystem::Update(float deltaSeconds) {

	Implementation &state = *m_implementation;
	if (state.manager == nullptr || !std::isfinite(deltaSeconds) || deltaSeconds <= 0.0f) {

		return;

	}

	// Effekseerは60fps基準のFrame数で進めるため、秒をFrame数へ換算してから更新する。
	const float clampedSeconds = std::min(deltaSeconds, MaximumUpdateSeconds);
	state.elapsedSeconds += clampedSeconds;
	Effekseer::Manager::LayerParameter layerParameter;
	layerParameter.ViewerPosition = state.viewerPosition;
	state.manager->SetLayerParameter(0, layerParameter);
	Effekseer::Manager::UpdateParameter updateParameter;
	updateParameter.DeltaFrame = clampedSeconds * EffekseerFramesPerSecond;
	state.manager->Update(updateParameter);

}

/// <summary>
/// Scene Color Passの中でEffectをCommand Listへ描画する。
/// </summary>
/// <param name="commandList">Scene ColorとDepthが設定済みのCommand List</param>
/// <param name="camera">描画に使うCamera</param>
/// <param name="viewportWidth">Viewportの横幅</param>
/// <param name="viewportHeight">Viewportの縦幅</param>
/// <param name="frameIndex">Rendererの現在のFrame番号。Frameごとに別のCommand Listを選ぶ</param>
/// <returns>Effectを描画しCommand List状態を書き換えた場合はtrue</returns>
bool EffekseerSystem::Draw(ID3D12GraphicsCommandList *commandList, const CoreCameraData &camera,
                           std::uint32_t viewportWidth, std::uint32_t viewportHeight, std::uint32_t frameIndex) {

	Implementation &state = *m_implementation;
	if (state.manager == nullptr || state.frames.empty() || commandList == nullptr || viewportWidth == 0 ||
	    viewportHeight == 0 || state.manager->GetTotalInstanceCount() <= 0) {

		return false;

	}

	// エンジンのCameraと同じ左手系のView・Projectionを作り、Effekseerへ渡す。
	const Effekseer::Vector3D eye(camera.position[0], camera.position[1], camera.position[2]);
	const Effekseer::Vector3D target(camera.position[0] + camera.forward[0], camera.position[1] + camera.forward[1],
	                                 camera.position[2] + camera.forward[2]);
	const Effekseer::Vector3D up(camera.up[0], camera.up[1], camera.up[2]);
	Effekseer::Matrix44 projectionMatrix;
	projectionMatrix.PerspectiveFovLH(DirectX::XMConvertToRadians(camera.fovYDegrees),
	                                  static_cast<float>(viewportWidth) / static_cast<float>(viewportHeight),
	                                  camera.nearZ, camera.farZ);
	Effekseer::Matrix44 cameraMatrix;
	cameraMatrix.LookAtLH(eye, target, up);
	state.viewerPosition = eye;

	// 呼出元は現在Back BufferのFenceを待ち済み。この番号の頂点・定数・Descriptorだけを再利用する。
	// 描画しないFrameが挟まっても、別FrameのResourceへ巡回して書き込まない。
	EffekseerFrameResources &frame = state.frames.at(frameIndex);
	frame.Bind(state.manager);
	frame.memoryPool->NewFrame();
	EffekseerRendererDX12::BeginCommandList(frame.commandList, commandList);
	frame.renderer->SetCommandList(frame.commandList);
	frame.renderer->SetTime(state.elapsedSeconds);
	frame.renderer->SetProjectionMatrix(projectionMatrix);
	frame.renderer->SetCameraMatrix(cameraMatrix);
	frame.renderer->BeginRendering();
	Effekseer::Manager::DrawParameter drawParameter;
	drawParameter.ZNear = 0.0f;
	drawParameter.ZFar = 1.0f;
	drawParameter.ViewProjectionMatrix = frame.renderer->GetCameraProjectionMatrix();
	state.manager->Draw(drawParameter);
	frame.renderer->EndRendering();
	frame.renderer->SetCommandList(nullptr);
	EffekseerRendererDX12::EndCommandList(frame.commandList);
	return true;

}
