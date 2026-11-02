#include "pch.h"
#include "DecalRenderer.h"
#include "FileLoader.h"
#include "PipelineStateManager.h"

/// <summary>
/// Build済みShaderから初回だけPSOを作り、描画中の生成を避ける。
/// </summary>
/// <param name="pipelines">共有生成担当</param>
void DecalRenderer::Prepare(PipelineStateManager &pipelines) {

	static_assert(sizeof(DecalConstants) == 160);
	if (!m_alphaPipeline || !m_additivePipeline || !m_alphaLdrPipeline || !m_additiveLdrPipeline) {

		const auto shader = FileLoader::LoadBinaryFile(L"Shaders/DecalPixelShader.cso");
		m_alphaPipeline =
		    pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), true, BlendMode::Transparent);
		m_additivePipeline =
		    pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), true, BlendMode::Additive);
		m_alphaLdrPipeline =
		    pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), false, BlendMode::Transparent);
		m_additiveLdrPipeline =
		    pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), false, BlendMode::Additive);

	}

}

/// <summary>
/// 非有限値・反転した箱・不正なAlphaと面の制限を拒否する。
/// </summary>
/// <param name="decal">検証する描画情報</param>
void DecalRenderer::Validate(const DecalDrawData &decal) {

	const auto &t = decal.transform;
	const float values[] = {t.position.x,
	                        t.position.y,
	                        t.position.z,
	                        t.rotation.x,
	                        t.rotation.y,
	                        t.rotation.z,
	                        t.scale.x,
	                        t.scale.y,
	                        t.scale.z,
	                        decal.opacity,
	                        decal.normalThreshold,
	                        decal.sectorAngleDegrees,
	                        decal.sectorDirectionDegrees};
	if (std::any_of(std::begin(values), std::end(values),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    t.scale.x < 0.001f || t.scale.y < 0.001f || t.scale.z < 0.001f || decal.opacity < 0 || decal.opacity > 1 ||
	    decal.normalThreshold < 0 || decal.normalThreshold >= 1 ||
	    (decal.shape != CoreDecalShape_Texture && decal.shape != CoreDecalShape_Sector) ||
	    (decal.renderLayer != CoreRenderLayer_Scene && decal.renderLayer != CoreRenderLayer_AfterPostProcess) ||
	    decal.sectorAngleDegrees < 0 || decal.sectorAngleDegrees > 360) {

		throw std::invalid_argument(
		    "デカールには有限値を指定してください。形状は定義済みの値、大きさは0.001m以上、不透明度は0から1、法線のしきい値は0以上1未満、角度は0度から360度が必要です。");

	}

}

/// <summary>
/// 一覧全体の検証後にだけ表示を置き換える。
/// </summary>
/// <param name="decals">新しい描画一覧</param>
void DecalRenderer::Set(const std::vector<DecalDrawData> &decals) {

	if (decals.size() > 128) {

		throw std::invalid_argument("投影デカールは128個まで使用できます。");

	}
	for (const auto &decal : decals) {

		Validate(decal);

	}
	m_items = decals;

}

/// <summary>
/// Materialの解放後に古いIDを参照しないよう除去する。
/// </summary>
/// <param name="materialId">破棄するMaterial</param>
void DecalRenderer::RemoveMaterial(std::uint64_t materialId) {

	std::erase_if(m_items, [materialId](const DecalDrawData &decal) {

		return decal.materialId == materialId;

	});

}

/// <summary>
/// 所有する描画順の一覧を返す。
/// </summary>
/// <returns>現在の一覧</returns>
const std::vector<DecalDrawData> &DecalRenderer::Items() const {

	return m_items;

}

/// <summary>
/// 投影箱の単位と回転をWorld行列へまとめる。
/// </summary>
/// <param name="transform">箱の姿勢。C ABI境界でラジアンへ変換済み</param>
/// <returns>単位箱からWorldへの行列</returns>
DirectX::XMMATRIX DecalRenderer::World(const Transform &transform) {

	using namespace DirectX;
	return XMMatrixScaling(transform.scale.x, transform.scale.y, transform.scale.z) *
	       XMMatrixRotationRollPitchYaw(transform.rotation.x, transform.rotation.y, transform.rotation.z) *
	       XMMatrixTranslation(transform.position.x, transform.position.y, transform.position.z);

}

/// <summary>
/// 深度復元と投影箱の逆変換をGPU向けに保存する。
/// </summary>
/// <param name="decal">箱と不透明度</param>
/// <param name="viewProjection">Camera行列</param>
/// <param name="material">Textureへ掛ける色</param>
/// <returns>GPUへ複写する定数</returns>
DecalConstants DecalRenderer::Constants(const DecalDrawData &decal, const DirectX::XMMATRIX &viewProjection,
                                        const Material &material) const {

	using namespace DirectX;
	DecalConstants result{};
	XMStoreFloat4x4(&result.inverseViewProjection, XMMatrixInverse(nullptr, viewProjection));
	const auto inverseWorld = XMMatrixTranspose(XMMatrixInverse(nullptr, World(decal.transform)));
	for (size_t index = 0; index < 3; ++index) {

		XMStoreFloat4(&result.projector[index], inverseWorld.r[index]);

	}
	result.color = XMFLOAT4(material.constants.diffuseColor);
	result.color.w *= decal.opacity;
	result.opacity = decal.opacity;
	result.normalThreshold = decal.normalThreshold;
	result.shape = static_cast<UINT>(decal.shape);
	result.useReceiverDepth = decal.renderLayer == CoreRenderLayer_AfterPostProcess ? 1 : 0;
	const float direction = XMConvertToRadians(std::remainder(decal.sectorDirectionDegrees, 360.0f));
	result.sector =
	    XMFLOAT4(XMConvertToRadians(decal.sectorAngleDegrees) * 0.5f, std::cos(direction), std::sin(direction), 0.0f);
	return result;

}

/// <summary>
/// 画面外を除外し、Near面をまたぐ箱は安全に全画面へ広げる。
/// </summary>
/// <param name="decal">投影箱</param>
/// <param name="viewProjection">Camera行列</param>
/// <param name="viewport">描画先</param>
/// <returns>描画する矩形</returns>
D3D12_RECT DecalRenderer::Scissor(const DecalDrawData &decal, const DirectX::XMMATRIX &viewProjection,
                                  const D3D12_VIEWPORT &viewport) const {

	using namespace DirectX;
	const D3D12_RECT screen{0, 0, static_cast<LONG>(viewport.Width), static_cast<LONG>(viewport.Height)};
	const auto matrix = World(decal.transform) * viewProjection;
	float left = viewport.Width, right = 0, top = viewport.Height, bottom = 0;
	for (int corner = 0; corner < 8; ++corner) {

		const auto point = XMVector4Transform(
		    XMVectorSet((corner & 1) ? 0.5f : -0.5f, (corner & 2) ? 0.5f : -0.5f, (corner & 4) ? 0.5f : -0.5f, 1),
		    matrix);
		const float w = XMVectorGetW(point);
		if (w <= 0.0001f) {

			return screen;

		}
		const float x = (XMVectorGetX(point) / w * 0.5f + 0.5f) * viewport.Width;
		const float y = (0.5f - XMVectorGetY(point) / w * 0.5f) * viewport.Height;
		left = std::min(left, x);
		right = std::max(right, x);
		top = std::min(top, y);
		bottom = std::max(bottom, y);

	}
	return {static_cast<LONG>(std::clamp(std::floor(left), 0.0f, viewport.Width)),
	        static_cast<LONG>(std::clamp(std::floor(top), 0.0f, viewport.Height)),
	        static_cast<LONG>(std::clamp(std::ceil(right), 0.0f, viewport.Width)),
	        static_cast<LONG>(std::clamp(std::ceil(bottom), 0.0f, viewport.Height))};

}

/// <summary>
/// Alphaまたは加算のPSOを選ぶ。
/// </summary>
/// <param name="blendMode">Materialの合成方法</param>
/// <param name="hdrTarget">SceneのHDR出力か、画面効果後のLDR出力か</param>
/// <returns>対応するPSO</returns>
ID3D12PipelineState *DecalRenderer::Pipeline(BlendMode blendMode, bool hdrTarget) const {

	if (blendMode != BlendMode::Transparent && blendMode != BlendMode::Additive) {

		throw std::invalid_argument("デカールマテリアルの合成方法にはTransparentまたはAdditiveを指定してください。");

	}
	if (hdrTarget) {

		return blendMode == BlendMode::Transparent ? m_alphaPipeline.Get() : m_additivePipeline.Get();

	}
	return blendMode == BlendMode::Transparent ? m_alphaLdrPipeline.Get() : m_additiveLdrPipeline.Get();

}
