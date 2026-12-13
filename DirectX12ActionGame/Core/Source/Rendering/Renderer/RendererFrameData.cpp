#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

namespace {

/// <summary>
/// 先頭からcount個のBufferのうち、書き込みのために開いている物だけを閉じ、開いた先の記録を消す。
/// </summary>
/// <param name="buffers">BufferのResourceの並び</param>
/// <param name="mappedData">Bufferごとの開いた先。閉じた物はnullptrにする</param>
/// <param name="count">対象の数</param>
template <class Buffers, class MappedData> void UnmapOpenBuffers(Buffers &buffers, MappedData &mappedData, size_t count) {

	for (size_t index = 0; index < count; ++index) {

		if (buffers[index] != nullptr && mappedData[index] != nullptr) {

			buffers[index]->Unmap(0, nullptr);
			mappedData[index] = nullptr;

		}

	}

}

} // namespace

/// <summary>
/// 描画するModelとInstancingの群ごとに、Back Bufferの数だけ定数Bufferを作って開いたままにする。
/// SkinningするModelはBoneの行列の定数Bufferも作る。GPU Instancingを使わない描画のために、群の個体ごとの定数Bufferも作る。
/// </summary>
void D3D12Renderer::CreateConstantBuffer() {

	// 定数Bufferの大きさは256バイト境界に合わせる必要がある。
	const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;
	const UINT skinningConstantBufferSize = (sizeof(SkinningConstantBuffer) + 255) & ~255;
	for (ModelInstance &model : m_modelInstances) {

		// パスの場面の定数を、パスの番号の順に256バイトずつ並べる（アップロード用Bufferは64KB単位で確保されるので増えない）。
		CreateMappedUploadBuffers(SceneConstantBufferStride * MaxModelPasses, model.constantBuffers,
		                          model.constantBufferMappedData, "ConstantBuffer");
		if (model.useSkinning) {

			CreateMappedUploadBuffers(skinningConstantBufferSize, model.skinningConstantBuffers,
			                          model.skinningConstantBufferMappedData, "Skinning ConstantBuffer");

		}

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		CreateMappedUploadBuffers(constantBufferSize, group.constantBuffers, group.constantBufferMappedData,
		                          "Instanced ConstantBuffer");
		if (group.useSkinning) {

			CreateMappedUploadBuffers(skinningConstantBufferSize, group.skinningConstantBuffers,
			                          group.skinningConstantBufferMappedData, "Instanced Skinning ConstantBuffer");

		}
		group.nonInstancedConstantBuffers.resize(group.instances.size());
		group.nonInstancedConstantBufferMappedData.resize(group.instances.size());
		for (size_t constantBufferIndex = 0; constantBufferIndex < group.nonInstancedConstantBuffers.size();
		     ++constantBufferIndex) {

			CreateMappedUploadBuffers(constantBufferSize, group.nonInstancedConstantBuffers[constantBufferIndex],
			                          group.nonInstancedConstantBufferMappedData[constantBufferIndex],
			                          "NonInstanced ConstantBuffer");

		}

	}

}

/// <summary>
/// CPUから毎Frame書き込むBufferを、Back Bufferの数だけUpload Heapへ作り、開いた先を記録する。
/// </summary>
/// <param name="size">1つのBufferのバイト数</param>
/// <param name="buffers">作ったBufferの書き込み先</param>
/// <param name="mappedData">開いた先の書き込み先</param>
/// <param name="label">失敗時のMessageに使う名前</param>
void D3D12Renderer::CreateMappedUploadBuffers(UINT size, std::vector<ComPtr<ID3D12Resource>> &buffers,
                                              std::vector<uint8_t *> &mappedData, const std::string &label) {

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;
	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Width = size;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
	buffers.resize(m_frameBufferCount);
	mappedData.resize(m_frameBufferCount, nullptr);
	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
		                                                              D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                                              IID_PPV_ARGS(&buffers[frameIndex])),
		                            "CreateCommittedResource " + label);
		void *mapped = nullptr;
		CoreUtilities::CheckHResult(buffers[frameIndex]->Map(0, nullptr, &mapped), label + " Map");
		mappedData[frameIndex] = static_cast<uint8_t *>(mapped);

	}

}

/// <summary>
/// 1Frameに書ける粒の頂点の数を返す。
/// </summary>
/// <returns>粒の頂点の数</returns>
UINT D3D12Renderer::ParticleVertexCapacity() const {

	return m_particleDrawCapacity * ParticleVerticesPerParticle;

}

/// <summary>
/// 粒と物理のDebug線を合わせて、頂点Bufferへ書ける頂点の数を返す。
/// </summary>
/// <returns>頂点Bufferの頂点の数</returns>
UINT D3D12Renderer::ParticleVertexBufferCapacity() const {

	return ParticleVertexCapacity() + PhysicsDebugMaxVertexCount;

}

/// <summary>
/// Back Bufferごとの、粒の頂点と定数のBufferを作る。
/// </summary>
void D3D12Renderer::CreateParticleBuffers() {

	const UINT particleVertexBufferSize = sizeof(ParticleVertex) * ParticleVertexBufferCapacity();

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC vertexBufferDesc{};
	vertexBufferDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	vertexBufferDesc.Alignment = 0;
	vertexBufferDesc.Width = particleVertexBufferSize;
	vertexBufferDesc.Height = 1;
	vertexBufferDesc.DepthOrArraySize = 1;
	vertexBufferDesc.MipLevels = 1;
	vertexBufferDesc.Format = DXGI_FORMAT_UNKNOWN;
	vertexBufferDesc.SampleDesc.Count = 1;
	vertexBufferDesc.SampleDesc.Quality = 0;
	vertexBufferDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	vertexBufferDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &vertexBufferDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&m_particleVertexBuffers[frameIndex])),
		    "CreateCommittedResource ParticleVertexBuffer");

		void *mappedVertexData = nullptr;
		CoreUtilities::CheckHResult(m_particleVertexBuffers[frameIndex]->Map(0, nullptr, &mappedVertexData),
		                            "ParticleVertexBuffer Map");
		m_particleVertexMappedData[frameIndex] = static_cast<ParticleVertex *>(mappedVertexData);

		m_particleVertexBufferViews[frameIndex].BufferLocation =
		    m_particleVertexBuffers[frameIndex]->GetGPUVirtualAddress();
		m_particleVertexBufferViews[frameIndex].SizeInBytes = particleVertexBufferSize;
		m_particleVertexBufferViews[frameIndex].StrideInBytes = sizeof(ParticleVertex);

	}

	const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;

	D3D12_RESOURCE_DESC constantBufferDesc = vertexBufferDesc;
	constantBufferDesc.Width = constantBufferSize;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &constantBufferDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&m_particleConstantBuffers[frameIndex])),
		    "CreateCommittedResource Particle ConstantBuffer");

		void *mappedConstantData = nullptr;
		CoreUtilities::CheckHResult(m_particleConstantBuffers[frameIndex]->Map(0, nullptr, &mappedConstantData),
		                            "Particle ConstantBuffer Map");
		m_particleConstantBufferMappedData[frameIndex] = static_cast<uint8_t *>(mappedConstantData);

	}

}

/// <summary>
/// SpriteとTextを、画面の上に描く頂点へ組み立てる。
/// </summary>
void D3D12Renderer::BuildScreenUi() {

	m_spriteRenderer.BeginFrame(static_cast<float>(m_clientWidth), static_cast<float>(m_clientHeight));

	for (const RuntimeSprite &runtimeSprite : m_runtimeSprites) {

		if (runtimeSprite.data.visible == 0) {

			continue;

		}
		SpriteDrawData sprite;
		sprite.textureIndex = runtimeSprite.textureIndex;
		sprite.position = {runtimeSprite.data.position[0], runtimeSprite.data.position[1]};
		sprite.size = {runtimeSprite.data.size[0], runtimeSprite.data.size[1]};
		sprite.color = {runtimeSprite.data.color[0], runtimeSprite.data.color[1], runtimeSprite.data.color[2],
		                runtimeSprite.data.color[3]};
		sprite.layer = runtimeSprite.data.layer;
		sprite.usesRadialFill = runtimeSprite.data.radialFillEnabled != 0;
		sprite.radialFill = runtimeSprite.data.radialFill;
		sprite.sliced = runtimeSprite.data.sliced != 0;
		sprite.textureSize = runtimeSprite.textureSize;
		sprite.sliceBorders = {runtimeSprite.data.sliceBorders[0], runtimeSprite.data.sliceBorders[1],
		                       runtimeSprite.data.sliceBorders[2], runtimeSprite.data.sliceBorders[3]};
		sprite.sliceScale = {runtimeSprite.data.sliceScale[0], runtimeSprite.data.sliceScale[1]};
		sprite.customPipeline = runtimeSprite.customPipeline;
		sprite.shaderParameters = runtimeSprite.customPipeline != nullptr ? &runtimeSprite.shaderParameters : nullptr;
		m_spriteRenderer.DrawSprite(sprite);

	}

	m_textResources.AppendDraws(m_spriteRenderer);

}

/// <summary>
/// 粒の頂点を、今のBack BufferのBufferへ書く。
/// </summary>
void D3D12Renderer::BuildParticleVertices() {

	if (m_particleVertexMappedData[m_frameIndex] == nullptr) {

		return;

	}

	m_particleVertexCount = 0;
	m_particleVertices.Clear();

	const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
	const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
	const DirectX::XMVECTOR cameraUp = DirectX::XMLoadFloat3(&m_camera.up);
	const DirectX::XMVECTOR forward = DirectX::XMVector3Normalize(DirectX::XMVectorSubtract(target, eye));
	const DirectX::XMVECTOR right = DirectX::XMVector3Normalize(DirectX::XMVector3Cross(cameraUp, forward));
	const DirectX::XMVECTOR up = DirectX::XMVector3Normalize(DirectX::XMVector3Cross(forward, right));

	if (m_particleEffectManager == nullptr) {

		return;

	}
	m_particleVertexCount = m_particleVertices.Build(m_particleEffectManager->GetDrawParticles(), forward, right, up,
	                                                 m_particleTrailEnabled, m_particleVertexMappedData[m_frameIndex],
	                                                 [this](const std::string &texture) { return ResolveParticleTextureIndex(texture); },
	                                                 ParticleVertexCapacity());
	BuildPhysicsDebugVertices();

}

/// <summary>
/// 物理のDebug表示の線を、粒子の頂点Bufferの続きへ書き込む。
/// </summary>
void D3D12Renderer::BuildPhysicsDebugVertices() {

	m_physicsDebugStartVertex = m_particleVertexCount;
	m_physicsDebugVertexCount = 0;
	if (m_physicsSystem == nullptr) {

		return;

	}
	const PhysicsDebugVertices built = m_physicsDebugLines.Build(*m_physicsSystem, m_physicsDebugDrawEnabled,
	                                                             m_particleVertexMappedData[m_frameIndex], m_particleVertexCount,
	                                                             ParticleVertexBufferCapacity());
	m_particleVertexCount = built.vertexCount;
	m_physicsDebugStartVertex = built.debugStartVertex;
	m_physicsDebugVertexCount = built.debugVertexCount;

}

/// <summary>
/// 粒のTextureのPathから、TextureのDescriptorの番号を引く。初めてのPathなら読み込む。
/// </summary>
/// <param name="textureName">粒のTextureのPath</param>
/// <returns>解決したParticle Texture Indexを返す。</returns>
UINT D3D12Renderer::ResolveParticleTextureIndex(const std::string &textureName) {

	if (textureName.empty()) {

		return m_whiteTextureIndex;

	}

	std::filesystem::path texturePath = std::filesystem::path(textureName);
	const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
	const auto iterator = m_particleTextureIndices.find(cacheKey);
	if (iterator != m_particleTextureIndices.end()) {

		return iterator->second;

	}

	const UINT textureIndex = CreateTextureFromFile(texturePath);
	m_particleTextureIndices.emplace(cacheKey, textureIndex);

	return textureIndex;

}

/// <summary>
/// このFrameのCameraと影の投影を決め、描画する全Model・Instancingの群・Particleの定数Bufferへ書き込む。
/// </summary>
void D3D12Renderer::UpdateConstantBuffer() {

	const DirectX::XMMATRIX view = CreateViewMatrix();
	const DirectX::XMMATRIX projection = CreateProjectionMatrix();
	const DirectionalShadowSettings shadowSettings{

	    m_shadowViewDistance, m_shadowCameraSize, m_shadowCameraDistance, m_shadowCameraNearZ,  m_shadowCameraFarZ,
	    m_shadowMapSize,      m_shadowNearSplit,  m_shadowMiddleSplit,    m_shadowBlendFraction};
	const float aspect = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);
	m_shadowFrame = DirectionalShadowProjection::Create(
	    m_camera, m_sceneLightManager.GetDirectionalLightDirection(), aspect, shadowSettings);
	m_shadowFrame.constants.biases.w = static_cast<float>(m_sceneView);
	for (ModelInstance &model : m_modelInstances) {

		if (model.enabled) {

			UpdateModelConstants(model, view, projection);

		}

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		UpdateInstancedGroupConstants(group, view, projection);

	}
	UpdateParticleConstants(view, projection);

}

/// <summary>
/// 1つの物を描くための場面の定数（変換・光源・影・法線Mapの有無）を作る。HLSLの行列の並びに合わせて転置する。
/// 既存Custom ShaderのScene定数の配置は変えず、影の投影の欄には遠景の行列を渡す。
/// </summary>
/// <param name="world">物のWorld行列</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
/// <param name="eye">Cameraの位置。nullなら場面のCamera</param>
/// <returns>定数Bufferへ書く値</returns>
SceneConstantBuffer D3D12Renderer::CreateSceneConstants(const DirectX::XMMATRIX &world, const DirectX::XMMATRIX &view,
                                                        const DirectX::XMMATRIX &projection,
                                                        const DirectX::XMFLOAT3 *eye) const {

	const DirectX::XMMATRIX lightViewProjection = m_shadowFrame.projections.back();
	SceneConstantBuffer constantBuffer{};
	DirectX::XMStoreFloat4x4(&constantBuffer.worldViewProjection, DirectX::XMMatrixTranspose(world * view * projection));
	DirectX::XMStoreFloat4x4(&constantBuffer.lightWorldViewProjection,
	                         DirectX::XMMatrixTranspose(world * lightViewProjection));
	DirectX::XMStoreFloat4x4(&constantBuffer.viewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&constantBuffer.lightViewProjection, DirectX::XMMatrixTranspose(lightViewProjection));
	DirectX::XMStoreFloat4x4(&constantBuffer.world, DirectX::XMMatrixTranspose(world));
	m_sceneLightManager.FillSceneConstants(constantBuffer, eye != nullptr ? *eye : m_camera.eye);
	constantBuffer.lightDirection.w = m_shadowFrame.constants.biases.z;
	constantBuffer.lightParams.x = 0.0f;
	constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
	// 影のパスを並べない手順では影のMapを描かないため、前のFrameの影が残らないよう濃さを0にする。
	constantBuffer.lightParams.w = m_renderPasses.Contains(CoreRenderPass_Shadows) ? m_directionalShadowStrength : 0.0f;
	return constantBuffer;

}

/// <summary>
/// 1つのModelの場面の定数と、Skinningする場合はBoneの行列を書き込む。姿勢を固定したModelは保存した行列を使う。
/// </summary>
/// <param name="model">書き込むModel</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateModelConstants(ModelInstance &model, const DirectX::XMMATRIX &view,
                                         const DirectX::XMMATRIX &projection) {

	for (UINT passIndex = 0; passIndex < model.visual.passes.size(); ++passIndex) {

		if (passIndex != 0 && !model.visual.passes[passIndex].enabled) {

			continue;

		}
		SceneConstantBuffer constantBuffer = CreateSceneConstants(PassWorldMatrix(model, passIndex), view, projection);
		const ModelPassState &pass = model.visual.passes[passIndex];
		constantBuffer.lightParams.x = pass.screenMarginPixels;
		std::memcpy(model.constantBufferMappedData[m_frameIndex] + passIndex * SceneConstantBufferStride, &constantBuffer,
		            sizeof(constantBuffer));

	}
	if (!model.useSkinning || model.skinningConstantBufferMappedData[m_frameIndex] == nullptr) {

		return;

	}
	SkinningConstantBuffer skinningConstantBuffer{};
	if (model.visual.poseFrozen) {

		skinningConstantBuffer = model.visual.frozenPose;

	} else {

		BuildSkinningConstantBuffer(model, skinningConstantBuffer);

	}
	std::memcpy(model.skinningConstantBufferMappedData[m_frameIndex], &skinningConstantBuffer,
	            sizeof(skinningConstantBuffer));
	if (std::any_of(model.visual.passes.begin(), model.visual.passes.end(),
	                [](const ModelPassState &pass) { return pass.enabled && pass.screenMarginPixels > 0.0f; })) {

		model.screenPassArea = ScreenPassArea(model, skinningConstantBuffer, CreateWorldMatrix(model.transform) * view * projection);

	}

}

/// <summary>
/// 体の骨の位置を画面へ映し、画面処理を掛ける範囲を求める。
/// </summary>
/// <param name="model">画面処理を掛けるModel</param>
/// <param name="skinning">このFrameのBone行列</param>
/// <param name="transform">ModelからClip空間までの変換</param>
/// <returns>画面のPixelの範囲。求められなければ画面全体</returns>
D3D12_RECT D3D12Renderer::ScreenPassArea(const ModelInstance &model, const SkinningConstantBuffer &skinning,
                                      const DirectX::XMMATRIX &transform) const {

	using namespace DirectX;
	const size_t count = std::min(model.bones.size(), std::size(skinning.boneMatrices));
	if (count == 0) {

		return m_scissorRect;

	}
	// 骨から服や髪の外側までの余白（Model空間の距離）。
	constexpr float Margin = 0.4f;
	float left = m_viewport.Width, right = 0.0f, top = m_viewport.Height, bottom = 0.0f;
	for (size_t index = 0; index < count; ++index) {

		// 逆Bind行列の逆で骨の付け根をBind姿勢へ戻し、このFrameの姿勢へ動かす。
		const XMMATRIX bind = XMMatrixInverse(nullptr, XMLoadFloat4x4(&model.bones[index].offsetMatrix));
		const XMMATRIX pose = XMMatrixTranspose(XMLoadFloat4x4(&skinning.boneMatrices[index]));
		const XMVECTOR joint = XMVector3TransformCoord(XMVector3TransformCoord(XMVectorZero(), bind), pose);
		for (int corner = 0; corner < 8; ++corner) {

			const XMVECTOR offset = XMVectorSet((corner & 1) ? Margin : -Margin, (corner & 2) ? Margin : -Margin,
			                                    (corner & 4) ? Margin : -Margin, 0.0f);
			const XMVECTOR point = XMVector3Transform(XMVectorAdd(joint, offset), transform);
			const float w = XMVectorGetW(point);
			if (!(w > 0.01f)) {

				return m_scissorRect;

			}
			const float x = (XMVectorGetX(point) / w * 0.5f + 0.5f) * m_viewport.Width;
			const float y = (0.5f - XMVectorGetY(point) / w * 0.5f) * m_viewport.Height;
			left = std::min(left, x);
			right = std::max(right, x);
			top = std::min(top, y);
			bottom = std::max(bottom, y);

		}

	}
	// 体が画面の外でも空の範囲を渡さないよう、最低1 Pixelにする。
	const LONG x0 = static_cast<LONG>(std::clamp(left, 0.0f, m_viewport.Width - 1.0f));
	const LONG y0 = static_cast<LONG>(std::clamp(top, 0.0f, m_viewport.Height - 1.0f));
	return {x0, y0, std::max(x0 + 1, static_cast<LONG>(std::clamp(right + 1.0f, 0.0f, m_viewport.Width))),
	        std::max(y0 + 1, static_cast<LONG>(std::clamp(bottom + 1.0f, 0.0f, m_viewport.Height)))};

}

/// <summary>
/// Instancingの群の見える個体を選び直し、群の定数・Boneの行列・半透明を含む群の奥からの並びを書き込む。
/// GPU Instancingを使わない設定では、個体ごとの定数も書き込む。
/// </summary>
/// <param name="group">書き込む群</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateInstancedGroupConstants(InstancedModelGroup &group, const DirectX::XMMATRIX &view,
                                                  const DirectX::XMMATRIX &projection) {

	if (group.visibility.IsPrepared()) {

		group.visibility.Update(view * projection, m_shadowFrame.projections);

	}
	// 個体のWorld行列はInstanceのBufferから読むので、群の定数のWorldは単位行列にする。
	const SceneConstantBuffer constantBuffer = CreateSceneConstants(DirectX::XMMatrixIdentity(), view, projection);
	std::memcpy(group.constantBufferMappedData[m_frameIndex], &constantBuffer, sizeof(constantBuffer));
	if (group.useSkinning && group.skinningConstantBufferMappedData[m_frameIndex] != nullptr) {

		SkinningConstantBuffer skinningConstantBuffer{};
		BuildSkinningConstantBuffer(group, skinningConstantBuffer);
		std::memcpy(group.skinningConstantBufferMappedData[m_frameIndex], &skinningConstantBuffer,
		            sizeof(skinningConstantBuffer));

	}
	if (group.hasNonOpaqueSubMeshes && group.instanceBufferMappedData[m_frameIndex] != nullptr) {

		SortInstancesBackToFront(group);
		std::memcpy(group.instanceBufferMappedData[m_frameIndex], group.drawInstances.data(),
		            group.drawInstances.size() * sizeof(InstanceData));

	}
	if (m_gpuInstancingEnabled) {

		return;

	}
	const std::vector<InstanceData> &nonInstancedDrawInstances =
	    group.hasNonOpaqueSubMeshes ? group.drawInstances : group.instances;
	for (size_t instanceIndex = 0; instanceIndex < nonInstancedDrawInstances.size(); ++instanceIndex) {

		const SceneConstantBuffer nonInstancedConstantBuffer = CreateSceneConstants(
		    DirectX::XMLoadFloat4x4(&nonInstancedDrawInstances[instanceIndex].world), view, projection);
		std::memcpy(group.nonInstancedConstantBufferMappedData[instanceIndex][m_frameIndex], &nonInstancedConstantBuffer,
		            sizeof(nonInstancedConstantBuffer));

	}

}

/// <summary>
/// 半透明を重ねて描けるよう、群の個体をCameraから遠い順に並べ直してdrawInstancesへ入れる。
/// </summary>
/// <param name="group">並べ直す群</param>
void D3D12Renderer::SortInstancesBackToFront(InstancedModelGroup &group) const {

	const DirectX::XMFLOAT3 eye = m_camera.eye;
	const auto distanceSquared = [&eye](const InstanceData &instance) {

		const float x = instance.world._41 - eye.x;
		const float y = instance.world._42 - eye.y;
		const float z = instance.world._43 - eye.z;
		return x * x + y * y + z * z;

	};
	group.drawInstances = group.instances;
	std::sort(group.drawInstances.begin(), group.drawInstances.end(),
	          [&distanceSquared](const InstanceData &left, const InstanceData &right) {
		          return distanceSquared(left) > distanceSquared(right);
	          });

}

/// <summary>
/// Particleの定数（CameraのView投影）を書き込む。粒の頂点はWorld座標なのでWorldは単位行列にする。
/// </summary>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateParticleConstants(const DirectX::XMMATRIX &view, const DirectX::XMMATRIX &projection) {

	if (m_particleConstantBufferMappedData[m_frameIndex] == nullptr) {

		return;

	}
	SceneConstantBuffer particleConstantBuffer{};
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.worldViewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.viewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.world, DirectX::XMMatrixIdentity());
	std::memcpy(m_particleConstantBufferMappedData[m_frameIndex], &particleConstantBuffer, sizeof(particleConstantBuffer));

}

/// <summary>
/// Mapped Constant / Instance BufferをUnmapし、再生成可能な状態へ戻す。
/// </summary>
/// <param name="unmapParticleBuffers">Model再構築時にParticle用Mapped Bufferも解除する場合はtrue</param>
void D3D12Renderer::UnmapConstantBuffers(bool unmapParticleBuffers) {

	for (ModelInstance &model : m_modelInstances) {

		UnmapOpenBuffers(model.constantBuffers, model.constantBufferMappedData, model.constantBuffers.size());
		UnmapOpenBuffers(model.skinningConstantBuffers, model.skinningConstantBufferMappedData,
		                 model.skinningConstantBuffers.size());

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		UnmapOpenBuffers(group.instanceBuffers, group.instanceBufferMappedData, m_frameBufferCount);
		UnmapOpenBuffers(group.constantBuffers, group.constantBufferMappedData, group.constantBuffers.size());
		UnmapOpenBuffers(group.skinningConstantBuffers, group.skinningConstantBufferMappedData,
		                 group.skinningConstantBuffers.size());
		for (size_t constantBufferIndex = 0; constantBufferIndex < group.nonInstancedConstantBuffers.size();
		     ++constantBufferIndex) {

			UnmapOpenBuffers(group.nonInstancedConstantBuffers[constantBufferIndex],
			                 group.nonInstancedConstantBufferMappedData[constantBufferIndex],
			                 group.nonInstancedConstantBuffers[constantBufferIndex].size());

		}

	}
	if (unmapParticleBuffers) {

		UnmapOpenBuffers(m_particleVertexBuffers, m_particleVertexMappedData, m_frameBufferCount);
		UnmapOpenBuffers(m_particleConstantBuffers, m_particleConstantBufferMappedData, m_frameBufferCount);

	}

}

/// <summary>
/// パスのWorld行列（本体のWorldへ、基準点を中心にした拡大と位置のずれを足した物）を返す。同じ姿勢のまま少しずらして重ねるのに使う。
/// </summary>
/// <param name="model">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <returns>World行列</returns>
DirectX::XMMATRIX D3D12Renderer::PassWorldMatrix(const ModelInstance &model, UINT passIndex) const {

	const ModelPassState &pass = model.visual.passes[passIndex];
	const DirectX::XMVECTOR anchor = DirectX::XMLoadFloat3(&pass.anchor);
	const DirectX::XMMATRIX adjust =
	    DirectX::XMMatrixTranslationFromVector(DirectX::XMVectorNegate(anchor)) *
	    DirectX::XMMatrixScaling(pass.scale, pass.scale, pass.scale) *
	    DirectX::XMMatrixTranslationFromVector(DirectX::XMVectorAdd(anchor, DirectX::XMLoadFloat3(&pass.offset)));
	return CreateWorldMatrix(model.transform) * adjust;

}
