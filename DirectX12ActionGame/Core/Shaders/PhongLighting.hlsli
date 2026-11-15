#ifndef PHONG_LIGHTING_INCLUDED
#define PHONG_LIGHTING_INCLUDED

#include "ModelShaderCommon.hlsli"
#include "CascadedShadow.hlsli"

// 通常のModel描画と同じ照明をCustom Shaderからも使うための共通処理。
// 表面の情報を集める→光ごとの明暗を足す、の2段に分け、明暗の段階（ToonFactor）だけを差し替えやすくしている。

Texture2D baseTexture : register(t0);
Texture2D shadowTexture : register(t1);
Texture2D specularTexture : register(t2);
Texture2D emissionTexture : register(t3);
Texture2D normalTexture : register(t4);
Texture2DArray shadowMapTexture : register(t5);
SamplerState baseSampler : register(s0);
SamplerState shadowSampler : register(s1);
SamplerComparisonState cascadeSampler : register(s3);

// 局所光源の明るさへ掛ける共通倍率
static const float LocalLightIntensity = 1.4f;

// 1つの光が表面へ届く向き・減衰・色
struct LightContribution {

	float3 lightVector;
	float attenuation;
	float3 lightColor;

};

// 照明計算に使う、画素ごとの表面の情報
struct PhongSurface {

	float3 worldPosition;
	float3 normal;
	float3 viewVector;
	float3 baseColor;
	float3 shadowColor;
	float3 specularTextureColor;
	float3 emissionTextureColor;

};

// 距離が範囲へ近づくほど滑らかに0へ落とす。
float CalculateAttenuation(float distance, float range) {

	float normalizedDistance = saturate(distance / range);
	float attenuation = 1.0f - normalizedDistance * normalizedDistance;
	return attenuation * attenuation;

}

// 平行光源は全画素で同じ向きと色を返す。
LightContribution EvaluateDirectionalLight() {

	LightContribution contribution;
	contribution.lightVector = normalize(-lightDirection.xyz);
	contribution.attenuation = 1.0f;
	contribution.lightColor = lightColor.rgb;
	return contribution;

}

// 点光源の距離減衰へ、Spot Lightなら角度による絞りを掛ける。
LightContribution EvaluateLocalLight(GpuSceneLight sceneLight, float3 worldPosition) {

	LightContribution contribution;
	float3 toLight = sceneLight.positionRange.xyz - worldPosition;
	float distance = length(toLight);
	float pointAttenuation = CalculateAttenuation(distance, sceneLight.positionRange.w);
	contribution.lightVector = normalize(toLight);

	float3 spotDirection = normalize(sceneLight.directionInner.xyz);
	float cosAngle = dot(spotDirection, normalize(worldPosition - sceneLight.positionRange.xyz));
	float spotFactor = smoothstep(sceneLight.colorOuter.w, sceneLight.directionInner.w, cosAngle);
	float spotMask = step(0.001f, sceneLight.directionInner.w);
	contribution.attenuation = pointAttenuation * lerp(1.0f, spotFactor, spotMask);
	contribution.lightColor = sceneLight.colorOuter.rgb;
	return contribution;

}

// 1段のCascadeから、周囲3×3の範囲で影の当たり具合を求める。
float SampleCascade(uint cascade, float3 worldPosition) {

	float4 lightClipPosition = mul(float4(worldPosition, 1), cascadeProjections[cascade]);
	float3 projectedPosition = lightClipPosition.xyz / lightClipPosition.w;
	float2 shadowTexcoord = projectedPosition.xy * float2(0.5f, -0.5f) + 0.5f;
	float currentDepth = projectedPosition.z;

	float insideShadowMap =
		step(0.0f, shadowTexcoord.x) *
		step(shadowTexcoord.x, 1.0f) *
		step(0.0f, shadowTexcoord.y) *
		step(shadowTexcoord.y, 1.0f) *
		step(0.0f, currentDepth) *
		step(currentDepth, 1.0f);

	// 3×3の線形比較の重みを隣接2点ずつまとめ、同じ範囲を4回の比較で求める。
	float resolutionScale = cascade == 0 ? 1.0f : cascadeOptions[cascade + 1];
	float texelWidth = cascadeOptions.y / resolutionScale;
	float2 texelPosition = shadowTexcoord / texelWidth - 0.5f;
	float2 fraction = frac(texelPosition);
	float2 baseUv = (floor(texelPosition) + 0.5f) * texelWidth;
	float2 firstWeight = 2.0f - fraction;
	float2 secondWeight = 1.0f + fraction;
	float2 firstUv = baseUv + (-1.0f + 1.0f / firstWeight) * texelWidth;
	float2 secondUv = baseUv + (1.0f + fraction / secondWeight) * texelWidth;
	firstUv *= resolutionScale;
	secondUv *= resolutionScale;
	float depth = currentDepth - cascadeBiases[cascade];
	float lit = shadowMapTexture.SampleCmpLevelZero(cascadeSampler, float3(firstUv, cascade), depth) * firstWeight.x * firstWeight.y;
	lit += shadowMapTexture.SampleCmpLevelZero(cascadeSampler, float3(secondUv.x, firstUv.y, cascade), depth) * secondWeight.x * firstWeight.y;
	lit += shadowMapTexture.SampleCmpLevelZero(cascadeSampler, float3(firstUv.x, secondUv.y, cascade), depth) * firstWeight.x * secondWeight.y;
	lit += shadowMapTexture.SampleCmpLevelZero(cascadeSampler, float3(secondUv, cascade), depth) * secondWeight.x * secondWeight.y;
	lit /= 9.0f;
	return lerp(1.0f, lit, insideShadowMap);

}

// カメラからの深さでCascadeを選び、境目では次の段と混ぜる。
float CalculateShadowFactor(float3 worldPosition) {

	float depth = dot(float4(worldPosition, 1), cascadeCameraDepth);
	uint cascade = depth > cascadeSplits.y ? 2 : (depth > cascadeSplits.x ? 1 : 0);
	float shadow = SampleCascade(cascade, worldPosition);
	float start = cascade == 0 ? cascadeSplits.w : (cascade == 1 ? cascadeSplits.x : cascadeSplits.y);
	float end = cascadeSplits[cascade];
	float blendWidth = (end - start) * cascadeOptions.x;
	if (blendWidth > 0 && depth > end - blendWidth) {

		float nextShadow = 1;
		if (cascade < 2) {

			nextShadow = SampleCascade(cascade + 1, worldPosition);

		}
		shadow = lerp(shadow, nextShadow, smoothstep(end - blendWidth, end, depth));

	}
	return depth > cascadeSplits.z ? 1 : shadow;

}

// Normal Mapがあれば、頂点の法線をTangent空間の凹凸で曲げる。
float3 ApplyNormalMap(float3 normal, float4 tangentWithHandedness, float2 texcoord) {

	float3 tangent = normalize(tangentWithHandedness.xyz - normal * dot(tangentWithHandedness.xyz, normal));
	float tangentHandedness = tangentWithHandedness.w < 0.0f ? -1.0f : 1.0f;
	float3 bitangent = normalize(cross(normal, tangent)) * tangentHandedness;
	float3 normalTextureColor = normalTexture.Sample(baseSampler, texcoord).rgb;
	float3 tangentSpaceNormal = normalize(normalTextureColor * 2.0f - 1.0f);
	// Unity系AssetのNormal MapはY+形式なので、Assimpで上端原点へFlipしたUVに合わせてYを反転する。
	tangentSpaceNormal.y = -tangentSpaceNormal.y;
	float normalTextureStrength = lightParams.z * max(normalStrength, 0.0f);
	tangentSpaceNormal.xy *= normalTextureStrength;
	tangentSpaceNormal.z = sqrt(saturate(1.0f - dot(tangentSpaceNormal.xy, tangentSpaceNormal.xy)));
	float3x3 tangentToWorld = float3x3(tangent, bitangent, normal);
	return normalize(mul(tangentSpaceNormal, tangentToWorld));

}

// 法線・視線・各Textureの色を集める。baseColorは呼出側で読んだ元の色を渡す。
PhongSurface SamplePhongSurface(PSInput input, float3 baseColor) {

	PhongSurface surface;
	surface.worldPosition = input.worldPosition;
	surface.normal = normalize(input.normal);
	[branch]
	if (lightParams.z * normalStrength > 0) {

		surface.normal = ApplyNormalMap(surface.normal, input.tangent, input.texcoord);

	}
	surface.viewVector = normalize(cameraPosition.xyz - input.worldPosition);
	surface.baseColor = baseColor;
	surface.shadowColor = shadowTexture.Sample(baseSampler, input.texcoord).rgb * shadeColor.rgb;
	surface.specularTextureColor = specularTexture.Sample(baseSampler, input.texcoord).rgb;
	surface.emissionTextureColor = emissionTexture.Sample(baseSampler, input.texcoord).rgb;
	return surface;

}

// 光の当たり具合を、影色から元の色へ切り替える割合に変える。段階的なToonにする時はここを差し替える。
float ToonFactor(float lambert) {

	float shadowThreshold = materialOptions.y;
	float shadowSmoothness = max(materialOptions.z, 0.001f);
	return smoothstep(shadowThreshold - shadowSmoothness, shadowThreshold + shadowSmoothness, lambert);

}

// 1つの光による拡散と反射を返す。weightは減衰・影・光源倍率をまとめた値。
float3 ShadeLight(PhongSurface surface, LightContribution contribution, float weight) {

	float lambert = saturate(dot(surface.normal, contribution.lightVector));
	float3 textureColor = lerp(surface.shadowColor, surface.baseColor, ToonFactor(lambert));
	float diffuseLight = 0.35f + lambert * 0.65f;
	float3 color = textureColor * diffuseColor.rgb * contribution.lightColor * diffuseLight * weight;

	float specularStrength = materialOptions.w;
	[branch]
	if (specularStrength != 0) {

		float shininess = max(materialOptions.x, 1.0f);
		float3 halfVector = normalize(contribution.lightVector + surface.viewVector);
		float specularPower = pow(saturate(dot(surface.normal, halfVector)), shininess);
		color += specularPower * specularColor.rgb * surface.specularTextureColor * specularStrength * weight;

	}
	return color;

}

// 環境光・平行光源（影つき）・局所光源・発光を合わせた最終色を返す。
float3 ShadePhong(PhongSurface surface) {

	// 拡散色が黒の反射専用面へ、環境光だけの白い膜を加えない。
	float3 materialAmbient = max(ambientColor.rgb, ambientLight.rgb);
	float3 color = surface.baseColor * diffuseColor.rgb * materialAmbient * 0.25f;
	color += surface.emissionTextureColor * emissiveColor.rgb;

	float directionalShadowFactor = lerp(1.0f, CalculateShadowFactor(surface.worldPosition), lightParams.w);
	LightContribution directional = EvaluateDirectionalLight();
	color += ShadeLight(surface, directional, directional.attenuation * directionalShadowFactor);

	uint lightCount = min((uint)lightParams.y, SceneLightCount);
	for (uint lightIndex = 0; lightIndex < lightCount; ++lightIndex) {

		// 範囲外では減衰が厳密に0なので、照明と反射の計算を省く。
		GpuSceneLight sceneLight = sceneLights[lightIndex];
		float3 toLight = sceneLight.positionRange.xyz - surface.worldPosition;
		[branch]
		if (dot(toLight, toLight) >= sceneLight.positionRange.w * sceneLight.positionRange.w) {

			continue;

		}
		LightContribution contribution = EvaluateLocalLight(sceneLight, surface.worldPosition);
		color += ShadeLight(surface, contribution, contribution.attenuation * LocalLightIntensity);

	}
	return color;

}

#endif
