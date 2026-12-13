#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

namespace {

/// <summary>
/// 0からcount-1までの番号でtaskを別Threadで同時に実行し、全Threadの終了を待つ。
/// どれかが例外を投げた場合は、全Threadを待ってから、番号の小さい方の例外を投げ直す。
/// </summary>
/// <param name="count">実行する数</param>
/// <param name="task">番号を受け取る処理。異なる番号の処理は同じ物へ書き込まない</param>
void RunInParallel(size_t count, const std::function<void(size_t)> &task) {

	std::vector<std::exception_ptr> exceptions(count);
	std::vector<std::thread> threads;
	threads.reserve(count);
	const auto joinAll = [&threads]() {

		for (std::thread &thread : threads) {

			thread.join();

		}

	};
	try {

		for (size_t index = 0; index < count; ++index) {

			threads.emplace_back([&task, &exceptions, index]() {

				try {

					task(index);

				} catch (...) {

					exceptions[index] = std::current_exception();

				}

			});

		}

	} catch (...) {

		joinAll();
		throw;

	}
	joinAll();
	for (const std::exception_ptr &exception : exceptions) {

		if (exception) {

			std::rethrow_exception(exception);

		}

	}

}

} // namespace

/// <summary>
/// Shaderが読むTextureのViewのHeapを作る。
/// </summary>
void D3D12Renderer::CreateTextureDescriptorHeap() {

	D3D12_DESCRIPTOR_HEAP_DESC srvHeapDesc{};
	srvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
	srvHeapDesc.NumDescriptors = m_textureCapacity + ReservedSrvCount;
	srvHeapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&srvHeapDesc, IID_PPV_ARGS(&m_srvHeap)),
	                            "CreateDescriptorHeap SRV");

	m_srvDescriptorSize = m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

}

/// <summary>
/// 空いているTextureのDescriptorの番号を1つ確保する。
/// </summary>
/// <returns>確保したTexture Descriptor Indexを返す。</returns>
UINT D3D12Renderer::AllocateTextureDescriptorIndex() {

	if (const std::optional<UINT> textureIndex = m_textureSlots.TryAllocate(ReservedSrvIndex(IsolatedDepthSrvSlot))) {

		return *textureIndex;

	}

	// 通常のSprite/Font生成中ならGPU完了を待って未参照Path Textureを回収する。
	// Model Resource Upload Batch中はRebuild開始時に既に回収済みなので、ここでQueueを待たない。
	if (!m_uploader.IsBatchActive()) {

		WaitForGpu();
		CollectUnusedPathTexturesAfterGpuWait();
		if (const std::optional<UINT> textureIndex = m_textureSlots.TryAllocate(ReservedSrvIndex(IsolatedDepthSrvSlot))) {

			return *textureIndex;

		}

	}

	throw std::runtime_error("テクスチャのディスクリプターヒープがいっぱいです。");

}

/// <summary>
/// Textureの番号を空きへ戻す。既定の白・黒・平らな法線は戻さない。
/// </summary>
/// <param name="textureIndex">Textureの番号（SRV Heapの位置）</param>
void D3D12Renderer::ReleaseTextureDescriptorIndex(UINT textureIndex) {

	if (textureIndex == m_whiteTextureIndex || textureIndex == m_blackTextureIndex ||
	    textureIndex == m_flatNormalTextureIndex) {

		return;

	}

	// 呼出し側はFence完了後だけここへ到達するため、ResourceをResetして同じSRV Slotを再利用できる。
	m_textureSlots.Release(textureIndex);

}

/// <summary>
/// GPUを待った後に、どこからも使われていないPathのTextureを捨てる。
/// </summary>
void D3D12Renderer::CollectUnusedPathTexturesAfterGpuWait() {

	// Model再構築で確定したPathに加え、Model外で生存しているRuntime Resourceの参照を収集する。
	std::unordered_set<std::wstring> liveTextureKeys = m_modelTextureCacheKeys;
	if (!m_skyboxTextureCacheKey.empty()) {

		liveTextureKeys.insert(m_skyboxTextureCacheKey);

	}
	for (const RuntimeSprite &sprite : m_runtimeSprites) {

		if (!sprite.textureCacheKey.empty()) {

			liveTextureKeys.insert(sprite.textureCacheKey);

		}

	}
	for (const auto &particleTexture : m_particleTextureIndices) {

		liveTextureKeys.insert(particleTexture.first);

	}
	const auto includeMaterialPath = [&liveTextureKeys](const std::filesystem::path &path) {

		if (!path.empty()) {

			liveTextureKeys.insert(NormalizeTextureCacheKey(path));

		}

	};
	for (const RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		includeMaterialPath(runtimeMaterial.material.baseTexturePath);
		includeMaterialPath(runtimeMaterial.material.shadowTexturePath);
		includeMaterialPath(runtimeMaterial.material.specularTexturePath);
		includeMaterialPath(runtimeMaterial.material.emissionTexturePath);
		includeMaterialPath(runtimeMaterial.material.normalTexturePath);
		for (const MaterialCustomTexture &slot : runtimeMaterial.material.customTextures) {

			includeMaterialPath(slot.path);

		}

	}

	// Cache Entryを消す前にDescriptor Slotを解放し、次のTexture生成で同じIndexを使えるようにする。
	for (const UINT textureIndex : m_textureSlots.TakeUnreferencedPaths(liveTextureKeys)) {

		ReleaseTextureDescriptorIndex(textureIndex);

	}

}

/// <summary>
/// PathのTextureを作る。同じPathは作り直さず同じ番号を返す。
/// </summary>
/// <param name="path">画像のPath</param>
/// <returns>作ったTextureの番号</returns>
UINT D3D12Renderer::CreateTextureFromFile(const std::filesystem::path &path) {

	const std::wstring cacheKey = NormalizeTextureCacheKey(path);
	if (const std::optional<UINT> cachedTexture = m_textureSlots.FindPath(cacheKey)) {

		return *cachedTexture;

	}

	// WorkerでDecode済みならCPU Decodeを繰り返さず、GPU Resourceだけ初回生成する。
	if (const std::shared_ptr<const ImageData> preparedImage =
	        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(path)) {

		const UINT textureIndex = CreateTextureFromImage(*preparedImage);
		m_textureSlots.AddPath(cacheKey, textureIndex);
		// GPUへ送ったので、CPU側の画素は捨ててメモリを空ける。
		m_preparedAssets->ReleaseImage(path);
		return textureIndex;

	}

	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}

	const auto infoStartTime = std::chrono::steady_clock::now();
	const ImageFileInfo imageInfo = ImageLoader::ReadImageFileInfo(path);
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - infoStartTime).count();

	const auto prepareStartTime = std::chrono::steady_clock::now();
	PreparedTextureUpload preparedUpload = PrepareTextureUpload(imageInfo.width, imageInfo.height);
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - prepareStartTime).count();

	const auto decodeStartTime = std::chrono::steady_clock::now();
	try {

		ImageLoader::DecodeImageFile(path, imageInfo, preparedUpload.layout.Footprint.RowPitch,
		                             static_cast<size_t>(preparedUpload.uploadBufferSize),
		                             preparedUpload.mappedData);

	} catch (...) {

		UnmapPreparedTextureUpload(preparedUpload);
		throw;

	}
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();

	const auto finishStartTime = std::chrono::steady_clock::now();
	UnmapPreparedTextureUpload(preparedUpload);
	const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUpload));
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - finishStartTime).count();

	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}

	m_textureSlots.AddPath(cacheKey, textureIndex);
	return textureIndex;

}

/// <summary>
/// Textureの無いMaterialが使う1画素の白を作る。
/// </summary>
/// <returns>白い1画素のTextureの番号</returns>
UINT D3D12Renderer::CreateWhiteTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {255, 255, 255, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 発光の無いMaterialが使う1画素の黒を作る。
/// </summary>
/// <returns>黒い1画素のTextureの番号</returns>
UINT D3D12Renderer::CreateBlackTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {0, 0, 0, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 法線Mapの無いMaterialが使う平らな法線の1画素を作る。
/// </summary>
/// <returns>平らな法線の1画素のTextureの番号</returns>
UINT D3D12Renderer::CreateFlatNormalTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {128, 128, 255, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 復号済みの画像（RGBA8）からGPUのTextureを作る。File経由と同じ準備・記録の手順を使い、転送元の行の間隔だけ合わせて写す。
/// 一括の転送の外から呼ばれた場合は、この呼出しの中で転送を完了させる。
/// </summary>
/// <param name="image">GPU Upload対象のDecode済みImage</param>
/// <returns>登録したTextureのDescriptor Index</returns>
UINT D3D12Renderer::CreateTextureFromImage(const ImageData &image) {

	const auto textureResourceStartTime = std::chrono::steady_clock::now();
	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}
	PreparedTextureUpload preparedUpload = PrepareTextureUpload(image.width, image.height);
	const size_t sourceRowPitch = static_cast<size_t>(image.width) * 4;
	for (UINT y = 0; y < preparedUpload.rowCount; ++y) {

		std::memcpy(preparedUpload.mappedData + static_cast<size_t>(preparedUpload.layout.Footprint.RowPitch) * y,
		            image.pixels.data() + sourceRowPitch * y, sourceRowPitch);

	}
	UnmapPreparedTextureUpload(preparedUpload);
	const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUpload));
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - textureResourceStartTime).count();
	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}
	return textureIndex;

}

/// <summary>
/// 復号済みの画像（RGBA8）からGPUのTextureだけを作る。Descriptorへは登録せず、所有は呼出し側へ渡す。
/// 転送が終わるまで待ち、転送用のBufferはその場で捨てる。
/// </summary>
/// <param name="image">GPU Upload対象のDecode済みImage</param>
/// <returns>作ったTexture</returns>
ComPtr<ID3D12Resource> D3D12Renderer::CreateStandaloneTexture(const ImageData &image) {

	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}
	PreparedTextureUpload preparedUpload = PrepareTextureUpload(image.width, image.height);
	const size_t sourceRowPitch = static_cast<size_t>(image.width) * 4;
	for (UINT y = 0; y < preparedUpload.rowCount; ++y) {

		std::memcpy(preparedUpload.mappedData + static_cast<size_t>(preparedUpload.layout.Footprint.RowPitch) * y,
		            image.pixels.data() + sourceRowPitch * y, sourceRowPitch);

	}
	UnmapPreparedTextureUpload(preparedUpload);

	// 転送の命令と、読める状態への切り替えを記録する。
	ID3D12GraphicsCommandList *uploadCommandList = m_uploader.CommandList();
	D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
	sourceLocation.pResource = preparedUpload.uploadResource.Get();
	sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
	sourceLocation.PlacedFootprint = preparedUpload.layout;
	D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
	destinationLocation.pResource = preparedUpload.texture.resource.Get();
	destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
	destinationLocation.SubresourceIndex = 0;
	uploadCommandList->CopyTextureRegion(&destinationLocation, 0, 0, 0, &sourceLocation, nullptr);
	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = preparedUpload.texture.resource.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
	barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
	uploadCommandList->ResourceBarrier(1, &barrier);
	m_uploader.Keep(preparedUpload.uploadResource);
	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}
	return preparedUpload.texture.resource;

}

/// <summary>
/// Texture Uploadを事前準備する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
/// <returns>準備したTexture Uploadを返す。</returns>
PreparedTextureUpload D3D12Renderer::PrepareTextureUpload(UINT width, UINT height) {

	if (width == 0 || height == 0) {

		throw std::runtime_error("テクスチャの大きさが0です。");

	}

	PreparedTextureUpload preparedUpload;

	D3D12_HEAP_PROPERTIES defaultHeapProperties{};
	defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	defaultHeapProperties.CreationNodeMask = 1;
	defaultHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC textureDesc{};
	textureDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	textureDesc.Alignment = 0;
	textureDesc.Width = width;
	textureDesc.Height = height;
	textureDesc.DepthOrArraySize = 1;
	textureDesc.MipLevels = 1;
	textureDesc.Format = ColorBufferFormat;
	textureDesc.SampleDesc.Count = 1;
	textureDesc.SampleDesc.Quality = 0;
	textureDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	textureDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&defaultHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &textureDesc, D3D12_RESOURCE_STATE_COPY_DEST,
	                                                              nullptr,
	                                                              IID_PPV_ARGS(&preparedUpload.texture.resource)),
	                            "CreateCommittedResource Texture");

	UINT64 rowSizeInBytes = 0;
	m_graphics.Device()->GetCopyableFootprints(&textureDesc, 0, 1, 0, &preparedUpload.layout, &preparedUpload.rowCount,
	                                &rowSizeInBytes, &preparedUpload.uploadBufferSize);
	if (preparedUpload.uploadBufferSize > std::numeric_limits<UINT>::max()) {

		throw std::runtime_error("テクスチャのアップロード用バッファがWICの容量を超えています。");

	}

	D3D12_HEAP_PROPERTIES uploadHeapProperties{};
	uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	uploadHeapProperties.CreationNodeMask = 1;
	uploadHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC uploadDesc{};
	uploadDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	uploadDesc.Alignment = 0;
	uploadDesc.Width = preparedUpload.uploadBufferSize;
	uploadDesc.Height = 1;
	uploadDesc.DepthOrArraySize = 1;
	uploadDesc.MipLevels = 1;
	uploadDesc.Format = DXGI_FORMAT_UNKNOWN;
	uploadDesc.SampleDesc.Count = 1;
	uploadDesc.SampleDesc.Quality = 0;
	uploadDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	uploadDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&uploadHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &uploadDesc, D3D12_RESOURCE_STATE_GENERIC_READ,
	                                                              nullptr,
	                                                              IID_PPV_ARGS(&preparedUpload.uploadResource)),
	                            "CreateCommittedResource TextureUpload");

	void *mappedData = nullptr;
	const D3D12_RANGE readRange{0, 0};
	CoreUtilities::CheckHResult(preparedUpload.uploadResource->Map(0, &readRange, &mappedData),
	                            "TextureUpload Map");
	preparedUpload.mappedData = static_cast<std::uint8_t *>(mappedData) + preparedUpload.layout.Offset;
	return preparedUpload;

}

/// <summary>
/// Prepared Texture UploadのMapped BufferをUnmapしてCPU Pointerを無効化する。
/// </summary>
/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
void D3D12Renderer::UnmapPreparedTextureUpload(PreparedTextureUpload &preparedUpload) {

	if (preparedUpload.uploadResource == nullptr || preparedUpload.mappedData == nullptr) {

		return;

	}

	const SIZE_T writtenStart = static_cast<SIZE_T>(preparedUpload.layout.Offset);
	const SIZE_T writtenEnd = static_cast<SIZE_T>(preparedUpload.uploadBufferSize);
	const D3D12_RANGE writtenRange{writtenStart, writtenEnd};
	preparedUpload.uploadResource->Unmap(0, &writtenRange);
	preparedUpload.mappedData = nullptr;

}

/// <summary>
/// Prepared Image DataからTexture ResourceとCopy CommandをUpload Contextへ記録する。
/// </summary>
/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
/// <returns>登録したTextureのDescriptor Indexを返す。</returns>
UINT D3D12Renderer::RecordPreparedTextureUpload(PreparedTextureUpload &&preparedUpload) {

	// 並列Decode済みUploadでも通常Textureと同じFree Slotを使用する。
	const UINT textureIndex = AllocateTextureDescriptorIndex();

	ID3D12GraphicsCommandList *uploadCommandList = m_uploader.CommandList();

	D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
	sourceLocation.pResource = preparedUpload.uploadResource.Get();
	sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
	sourceLocation.PlacedFootprint = preparedUpload.layout;

	D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
	destinationLocation.pResource = preparedUpload.texture.resource.Get();
	destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
	destinationLocation.SubresourceIndex = 0;

	uploadCommandList->CopyTextureRegion(&destinationLocation, 0, 0, 0, &sourceLocation, nullptr);

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = preparedUpload.texture.resource.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
	barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
	uploadCommandList->ResourceBarrier(1, &barrier);
	m_uploader.Keep(preparedUpload.uploadResource);

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Format = ColorBufferFormat;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	srvDesc.Texture2D.MipLevels = 1;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(textureIndex) * m_srvDescriptorSize;

	preparedUpload.texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	preparedUpload.texture.srvGpuHandle.ptr += static_cast<UINT64>(textureIndex) * m_srvDescriptorSize;

	m_graphics.Device()->CreateShaderResourceView(preparedUpload.texture.resource.Get(), &srvDesc, srvCpuHandle);
	m_textureSlots.Store(textureIndex, std::move(preparedUpload.texture));
	return textureIndex;

}

/// <summary>
/// TextureのPathごとにGPUのTextureを用意し、cacheへ番号を書き込む。生成済みや準備済みのTextureは共有し、
/// 残りだけを決まった数ずつまとめて、別Threadで読み込んでから転送する。
/// </summary>
/// <param name="texturePaths">ModelのMaterialが使うTextureのPath一覧</param>
/// <param name="textureCache">共有GPU Texture Cache</param>
void D3D12Renderer::CreateModelTextureCache(const std::vector<std::filesystem::path> &texturePaths,
                                            std::unordered_map<std::wstring, UINT> &textureCache) {

	const std::vector<std::filesystem::path> pendingTexturePaths = ShareExistingTextures(texturePaths, textureCache);
	textureCache.reserve(textureCache.size() + pendingTexturePaths.size());
	for (size_t batchStart = 0; batchStart < pendingTexturePaths.size(); batchStart += ModelTextureDecodeBatchSize) {

		const size_t batchEnd = std::min(batchStart + ModelTextureDecodeBatchSize, pendingTexturePaths.size());
		UploadTextureBatch(std::span(pendingTexturePaths).subspan(batchStart, batchEnd - batchStart), textureCache);

	}

}

/// <summary>
/// 既にSpriteや過去のModelの再構築で作ったTexture、または準備済みの画像があるPathを、cacheへ登録する。
/// </summary>
/// <param name="texturePaths">TextureのPath</param>
/// <param name="textureCache">番号を書き込む先</param>
/// <returns>まだ読み込みと転送が必要なPath</returns>
std::vector<std::filesystem::path>
D3D12Renderer::ShareExistingTextures(const std::vector<std::filesystem::path> &texturePaths,
                                     std::unordered_map<std::wstring, UINT> &textureCache) {

	std::vector<std::filesystem::path> pendingTexturePaths;
	pendingTexturePaths.reserve(texturePaths.size());
	for (const std::filesystem::path &texturePath : texturePaths) {

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
		if (textureCache.contains(cacheKey)) {

			continue;

		}
		if (const std::optional<UINT> sharedTexture = m_textureSlots.FindPath(cacheKey)) {

			textureCache.emplace(cacheKey, *sharedTexture);
			continue;

		}
		if (const std::shared_ptr<const ImageData> preparedImage =
		        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(texturePath)) {

			const UINT textureIndex = CreateTextureFromImage(*preparedImage);
			m_textureSlots.AddPath(cacheKey, textureIndex);
			textureCache.emplace(cacheKey, textureIndex);
			// GPUへ送ったので、CPU側の画素は捨ててメモリを空ける。
			m_preparedAssets->ReleaseImage(texturePath);

		} else {

			pendingTexturePaths.push_back(texturePath);

		}

	}
	return pendingTexturePaths;

}

/// <summary>
/// 1回分のTextureを読み込んでGPUへ転送する。大きさの読み取り→転送元の領域の確保→復号→転送の記録の順に進める。
/// 読み取りと復号は別Threadで同時に行う。失敗した場合は、確保した転送元の領域を閉じてから例外を投げる。
/// </summary>
/// <param name="texturePaths">今回読み込むTextureのPath</param>
/// <param name="textureCache">番号を書き込む先</param>
void D3D12Renderer::UploadTextureBatch(std::span<const std::filesystem::path> texturePaths,
                                       std::unordered_map<std::wstring, UINT> &textureCache) {

	const size_t count = texturePaths.size();
	const auto infoStartTime = std::chrono::steady_clock::now();
	std::vector<ImageFileInfo> imageInfos(count);
	RunInParallel(count, [&](size_t index) { imageInfos[index] = ImageLoader::ReadImageFileInfo(texturePaths[index]); });
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - infoStartTime).count();

	const auto prepareStartTime = std::chrono::steady_clock::now();
	std::vector<PreparedTextureUpload> preparedUploads;
	preparedUploads.reserve(count);
	const auto unmapAll = [this, &preparedUploads]() {

		for (PreparedTextureUpload &preparedUpload : preparedUploads) {

			UnmapPreparedTextureUpload(preparedUpload);

		}

	};
	try {

		for (const ImageFileInfo &imageInfo : imageInfos) {

			preparedUploads.push_back(PrepareTextureUpload(imageInfo.width, imageInfo.height));

		}

	} catch (...) {

		unmapAll();
		throw;

	}
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - prepareStartTime).count();

	const auto decodeStartTime = std::chrono::steady_clock::now();
	try {

		RunInParallel(count, [&](size_t index) {

			PreparedTextureUpload &preparedUpload = preparedUploads[index];
			ImageLoader::DecodeImageFile(texturePaths[index], imageInfos[index], preparedUpload.layout.Footprint.RowPitch,
			                             static_cast<size_t>(preparedUpload.uploadBufferSize), preparedUpload.mappedData);

		});

	} catch (...) {

		m_textureDecodeTimeMilliseconds +=
		    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();
		unmapAll();
		throw;

	}
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();

	const auto recordStartTime = std::chrono::steady_clock::now();
	for (size_t index = 0; index < preparedUploads.size(); ++index) {

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePaths[index]);
		UnmapPreparedTextureUpload(preparedUploads[index]);
		const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUploads[index]));
		m_textureSlots.AddPath(cacheKey, textureIndex);
		textureCache.emplace(cacheKey, textureIndex);

	}
	m_uploader.Submit();
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - recordStartTime).count();

}

/// <summary>
/// Model設定のMaterialの上書きで使うTextureのPathを、重複なく集める。
/// </summary>
/// <param name="modelSettings">Materialの上書きを持つModelの設定</param>
/// <returns>収集したOverride Texture Pathsを返す。</returns>
std::vector<std::filesystem::path> D3D12Renderer::CollectOverrideTexturePaths(
    const std::vector<ModelLoadSettings> &modelSettings) {

	std::vector<std::filesystem::path> texturePaths;
	std::unordered_map<std::wstring, bool> collectedTexturePaths;
	const auto appendTexturePath = [&texturePaths,
	                                &collectedTexturePaths](const std::filesystem::path &texturePath) {

		if (texturePath.empty()) {

			return;

		}

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
		if (collectedTexturePaths.emplace(cacheKey, true).second) {

			texturePaths.push_back(texturePath);

		}

	};

	for (const ModelLoadSettings &setting : modelSettings) {

		for (const auto &materialOverrideEntry : setting.materialOverrides) {

			const MaterialOverride &materialOverride = materialOverrideEntry.second;
			appendTexturePath(materialOverride.baseTexturePath);
			appendTexturePath(materialOverride.shadowTexturePath);
			appendTexturePath(materialOverride.specularTexturePath);
			appendTexturePath(materialOverride.emissionTexturePath);
			appendTexturePath(materialOverride.normalTexturePath);

		}

	}

	return texturePaths;

}

/// <summary>
/// Textureの無いMaterialに使う白・黒・平らな法線のTextureを、まだ無ければ作る。Rendererが存在する間共有する。
/// </summary>
void D3D12Renderer::EnsureFallbackTextures() {

	if (m_whiteTextureIndex == InvalidTextureIndex) {

		m_whiteTextureIndex = CreateWhiteTexture();

	}
	if (m_blackTextureIndex == InvalidTextureIndex) {

		m_blackTextureIndex = CreateBlackTexture();

	}
	if (m_flatNormalTextureIndex == InvalidTextureIndex) {

		m_flatNormalTextureIndex = CreateFlatNormalTexture();

	}

}
