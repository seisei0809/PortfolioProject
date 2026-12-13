#ifndef SCENE_VIEW_INCLUDED
#define SCENE_VIEW_INCLUDED

#include "PhongLighting.hlsli"

// CoreSceneViewと同じ番号
static const uint ViewBaseColor = 1;
static const uint ViewNormal = 2;
static const uint ViewDepth = 3;
static const uint ViewShadow = 4;
static const uint ViewShadowCascade = 5;

// 影の段を赤・緑・青で塗る。形が分かるよう、明るさだけ元の色から取る。
float3 CascadeViewColor(float3 color, float depth) {

	uint cascade = depth > cascadeSplits.y ? 2 : (depth > cascadeSplits.x ? 1 : 0);
	float3 tint = cascade == 0 ? float3(1.0f, 0.25f, 0.2f) : (cascade == 1 ? float3(0.2f, 0.9f, 0.3f) : float3(0.25f, 0.45f, 1.0f));
	float brightness = dot(color, float3(0.3f, 0.6f, 0.1f));
	return depth > cascadeSplits.z ? color : tint * (0.12f + brightness * 0.9f);

}

// 選ばれた表示に合わせて、照明の計算に使った値をそのまま色にする。Debugビルドの確認用で、Releaseには入らない。
float3 ApplySceneView(PhongSurface surface, float3 color) {

	uint view = (uint)(cascadeBiases.w + 0.5f);
	float depth = dot(float4(surface.worldPosition, 1), cascadeCameraDepth);
	float3 result = color;
	[branch]
	if (view == ViewBaseColor) {

		result = saturate(surface.baseColor * diffuseColor.rgb);

	}
	else if (view == ViewNormal) {

		result = surface.normal * 0.5f + 0.5f;

	}
	else if (view == ViewDepth) {

		// 影を描く距離（120m）を黒、カメラの位置を白にする。
		result = saturate(1.0f - depth / cascadeSplits.z).xxx;

	}
	else if (view == ViewShadow) {

		result = CalculateShadowFactor(surface.worldPosition).xxx;

	}
	else if (view == ViewShadowCascade) {

		result = CascadeViewColor(color, depth);

	}
	return result;

}

#endif
