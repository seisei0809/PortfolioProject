#include "pch.h"
#include "DirectionalShadowProjection.h"

/// <summary>
/// 回転で大きさが変わらない受信領域を作り、中心をTexelへ合わせる。
/// </summary>
/// <param name="camera">実際のCamera</param>
/// <param name="lightDirection">光が進むWorld方向</param>
/// <param name="aspect">実際の画面の横縦比</param>
/// <param name="settings">描画距離と投影設定</param>
/// <returns>カリング用行列とGPU定数</returns>
DirectionalShadowFrame DirectionalShadowProjection::Create(const Camera &camera,
                                                           const DirectX::XMFLOAT3 &lightDirection, float aspect,
                                                           const DirectionalShadowSettings &settings) {

	using namespace DirectX;
	static_assert(sizeof(DirectionalShadowConstants) == 256);
	DirectionalShadowFrame frame{};
	const auto eye = XMLoadFloat3(&camera.eye);
	const auto forward = XMVector3Normalize(XMLoadFloat3(&camera.target) - eye);
	const auto direction = XMVector3Normalize(XMLoadFloat3(&lightDirection));
	auto lightUp = XMVectorSet(0, 1, 0, 0);
	if (XMVectorGetX(XMVector3LengthSq(XMVector3Cross(lightUp, direction))) < 1.0e-6f) {

		lightUp = XMVectorSet(0, 0, 1, 0);

	}
	const auto orientation = XMMatrixLookToLH(XMVectorZero(), direction, lightUp);
	// Camera Farが設定より短くても分割順を保つよう、同じ割合で縮める。
	const float farDistance = std::min(camera.farZ, settings.viewDistance);
	const float nearDistance = std::min(camera.nearZ, farDistance);
	const float span = farDistance - nearDistance;
	const float scale = farDistance / settings.viewDistance;
	const bool croppedNear = nearDistance >= settings.nearSplit * scale;
	const std::array<float, 4> splits{nearDistance,
	                                  croppedNear ? nearDistance + span * (settings.nearSplit / settings.viewDistance)
	                                              : settings.nearSplit * scale,
	                                  croppedNear ? nearDistance + span * (settings.middleSplit / settings.viewDistance)
	                                              : settings.middleSplit * scale,
	                                  farDistance};
	frame.constants.splits = {splits[1], splits[2], splits[3], splits[0]};
	XMStoreFloat4(&frame.constants.cameraDepth, XMVectorSetW(forward, -XMVectorGetX(XMVector3Dot(eye, forward))));
	frame.constants.options = {

	    settings.blendFraction, 1.0f / settings.mapSize,
	    static_cast<float>(static_cast<UINT>(settings.mapSize * DirectionalShadowResolutionScales[1])) /
	        settings.mapSize,
	    static_cast<float>(static_cast<UINT>(settings.mapSize * DirectionalShadowResolutionScales[2])) /
	        settings.mapSize};
	const float tangent = std::tan(XMConvertToRadians(camera.fovY) * 0.5f);
	std::array<float, DirectionalShadowCascadeCount> biases{};
	for (UINT cascade = 0; cascade < DirectionalShadowCascadeCount; ++cascade) {

		// 前段末尾のBlend区間も受信範囲へ含める。
		const float start = cascade == 0
		                        ? splits[0]
		                        : splits[cascade] - (splits[cascade] - splits[cascade - 1]) * settings.blendFraction;
		const float end = splits[cascade + 1];
		const float halfDepth = (end - start) * 0.5f;
		const float halfHeight = tangent * end;
		const float radius = std::sqrt(halfDepth * halfDepth + halfHeight * halfHeight * (1 + aspect * aspect));
		const float size = std::ceil(std::max(settings.minimumSize, radius * 2));
		const UINT resolution = static_cast<UINT>(settings.mapSize * DirectionalShadowResolutionScales[cascade]);
		const float texel = size / resolution;
		XMFLOAT3 center{};
		XMStoreFloat3(&center, XMVector3TransformCoord(eye + forward * ((start + end) * 0.5f), orientation));
		const float centerX = std::floor(center.x / texel) * texel;
		const float centerY = std::floor(center.y / texel) * texel;
		// 深度方向も同じWorld Texelへ合わせ、微小なCamera振動で投影全体を作り直さない。
		const float lightEyeZ = std::floor((center.z - radius - settings.lightDistance) / texel) * texel;
		const auto view = orientation * XMMatrixTranslation(-centerX, -centerY, -lightEyeZ);
		// 奥へ丸めた分だけ受信範囲のFarを広げ、丸める前の受信範囲を切り落とさない。
		const float farZ = std::max(settings.farZ, radius * 2 + settings.lightDistance + settings.nearZ) + texel;
		frame.projections[cascade] =
		    view * XMMatrixOrthographicLH(size + 2 * texel, size + 2 * texel, settings.nearZ, farZ);
		XMStoreFloat4x4(&frame.constants.projections[cascade], XMMatrixTranspose(frame.projections[cascade]));
		// 各段の実際のTexel幅を深度へ換算し、遠景の自己遮蔽の縞を防ぐ。
		biases[cascade] = texel / (farZ - settings.nearZ);

	}
	frame.constants.biases = {biases[0], biases[1], biases[2], 0};
	return frame;

}
