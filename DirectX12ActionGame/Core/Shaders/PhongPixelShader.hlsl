#include "CascadedShadow.hlsli"

Texture2D baseTexture : register(t0);
Texture2D shadowTexture : register(t1);
Texture2D specularTexture : register(t2);
Texture2D emissionTexture : register(t3);
Texture2D normalTexture : register(t4);
Texture2DArray shadowMapTexture : register(t5);
SamplerState baseSampler : register(s0);
SamplerState shadowSampler : register(s1);
SamplerComparisonState cascadeSampler : register(s3);

static const uint SceneLightCount = 9;

struct GpuSceneLight{

	float4 positionRange;
	float4 directionInner;
	float4 colorOuter;

};

cbuffer SceneConstantBuffer : register(b0){

	float4x4 worldViewProjection;
	float4x4 lightWorldViewProjection;
	float4x4 viewProjection;
	float4x4 lightViewProjection;
	float4x4 world;
	float4 cameraPosition;
	float4 lightPosition;
	float4 lightDirection;
	float4 lightColor;
	float4 ambientLight;
	float4 lightParams;
	GpuSceneLight sceneLights[SceneLightCount];

};

cbuffer MaterialConstantBuffer : register(b1){

	float4 diffuseColor;
	float4 ambientColor;
	float4 specularColor;
	float4 emissiveColor;
	float4 shadeColor;
	float4 materialOptions;
	float4 customParameters0;
	float4 customParameters1;
	float normalStrength;
	float alphaCutoff;

};

struct PSInput{

	float4 position : SV_POSITION;
	float3 worldPosition : TEXCOORD1;
	float4 lightClipPosition : TEXCOORD2;
	float4 color : COLOR;
	float3 normal : NORMAL;
		float4 tangent : TANGENT;
	float2 texcoord : TEXCOORD;

};

struct LightContribution{

	float3 lightVector;
	float attenuation;
	float3 lightColor;

};

float CalculateAttenuation(float distance, float range){

	float normalizedDistance = saturate(distance / range);
	float attenuation = 1.0f - normalizedDistance * normalizedDistance;
	return attenuation * attenuation;

}

LightContribution EvaluateDirectionalLight(){

	LightContribution contribution;
	contribution.lightVector = normalize(-lightDirection.xyz);
	contribution.attenuation = 1.0f;
	contribution.lightColor = lightColor.rgb;
	return contribution;

}

LightContribution EvaluateLocalLight(GpuSceneLight sceneLight, float3 worldPosition){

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

float SampleCascade(uint cascade, float3 worldPosition){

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

float4 PSMain(PSInput input) : SV_TARGET{

	// 切り抜く画素はNormal Mapや照明の計算へ進めない。
	float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
	clip(baseSample.a * diffuseColor.a - alphaCutoff);

	float3 normal = normalize(input.normal);
	[branch]
	if (lightParams.z * normalStrength > 0) {

		float3 tangent = normalize(
			input.tangent.xyz - normal * dot(input.tangent.xyz, normal));
		float tangentHandedness = input.tangent.w < 0.0f ? -1.0f : 1.0f;
		float3 bitangent = normalize(cross(normal, tangent)) * tangentHandedness;
		float3 normalTextureColor = normalTexture.Sample(baseSampler, input.texcoord).rgb;
		float3 tangentSpaceNormal = normalize(normalTextureColor * 2.0f - 1.0f);
		// Unity系AssetのNormal MapはY+形式なので、Assimpで上端原点へFlipしたUVに合わせてYを反転する。
		tangentSpaceNormal.y = -tangentSpaceNormal.y;
		float normalTextureStrength = lightParams.z * max(normalStrength, 0.0f);
		tangentSpaceNormal.xy *= normalTextureStrength;
		tangentSpaceNormal.z = sqrt(saturate(1.0f - dot(tangentSpaceNormal.xy, tangentSpaceNormal.xy)));
		float3x3 tangentToWorld = float3x3(tangent, bitangent, normal);
		normal = normalize(mul(tangentSpaceNormal, tangentToWorld));

	}

	float3 viewVector = normalize(cameraPosition.xyz - input.worldPosition);
	uint lightCount = min((uint)lightParams.y, SceneLightCount);

	float4 shadowSample = shadowTexture.Sample(baseSampler, input.texcoord);
	float4 specularSample = specularTexture.Sample(baseSampler, input.texcoord);
	float4 emissionSample = emissionTexture.Sample(baseSampler, input.texcoord);
	float3 baseColor = baseSample.rgb;
	float3 shadowTextureColor = shadowSample.rgb;
	float3 specularTextureColor = specularSample.rgb;
	float3 emissionTextureColor = emissionSample.rgb;

	float3 materialDiffuse = diffuseColor.rgb;
	float3 materialAmbient = max(ambientColor.rgb, ambientLight.rgb);

	// 拡散色が黒の反射専用面へ、環境光だけの白い膜を加えない。
	float3 ambientTerm = baseColor * materialDiffuse * materialAmbient * 0.25f;

	float shininess = max(materialOptions.x, 1.0f);
	float specularStrength = materialOptions.w;
	float shadowThreshold = materialOptions.y;
	float shadowSmoothness = max(materialOptions.z, 0.001f);

	float3 diffuseTerm = 0.0f;
	float3 specularTerm = 0.0f;
	float3 emissionTerm = emissionTextureColor * emissiveColor.rgb;

	LightContribution directionalContribution = EvaluateDirectionalLight();
	float directionalLambert = saturate(dot(normal, directionalContribution.lightVector));
	float directionalShadowFactor = CalculateShadowFactor(input.worldPosition);
	float shadowStrength = lightParams.w;
	directionalShadowFactor = lerp(1.0f, directionalShadowFactor, shadowStrength);
	float directionalToonFactor = smoothstep(
		shadowThreshold - shadowSmoothness,
		shadowThreshold + shadowSmoothness,
		directionalLambert);
	float3 shadowColor = shadowTextureColor * shadeColor.rgb;
	float3 directionalTextureColor = lerp(shadowColor, baseColor, directionalToonFactor);
	float directionalDiffuseLight = 0.35f + directionalLambert * 0.65f;
	diffuseTerm += directionalTextureColor * materialDiffuse * directionalContribution.lightColor * directionalDiffuseLight * directionalContribution.attenuation * directionalShadowFactor;

	[branch]
	if (specularStrength != 0) {

		float3 directionalHalfVector = normalize(directionalContribution.lightVector + viewVector);
		float directionalSpecularPower = pow(saturate(dot(normal, directionalHalfVector)), shininess);
		specularTerm += directionalSpecularPower * specularColor.rgb * specularTextureColor * specularStrength * directionalContribution.attenuation * directionalShadowFactor;

	}

	const float localLightIntensity = 1.4f;
	for (uint lightIndex = 0; lightIndex < lightCount; ++lightIndex){

		// 範囲外では減衰が厳密に0なので、照明と反射の計算を省く。
		GpuSceneLight sceneLight = sceneLights[lightIndex];
		float3 toLight = sceneLight.positionRange.xyz - input.worldPosition;
		[branch]
		if (dot(toLight, toLight) >= sceneLight.positionRange.w * sceneLight.positionRange.w) {

			continue;

		}

		LightContribution contribution = EvaluateLocalLight(sceneLights[lightIndex], input.worldPosition);

		float lambert = saturate(dot(normal, contribution.lightVector));
		float toonFactor = smoothstep(
			shadowThreshold - shadowSmoothness,
			shadowThreshold + shadowSmoothness,
			lambert);
		float3 textureColor = lerp(shadowColor, baseColor, toonFactor);
		float diffuseLight = 0.35f + lambert * 0.65f;
		diffuseTerm += textureColor * materialDiffuse * contribution.lightColor * diffuseLight * contribution.attenuation * localLightIntensity;

		[branch]
		if (specularStrength != 0) {

			float3 halfVector = normalize(contribution.lightVector + viewVector);
			float specularPower = pow(saturate(dot(normal, halfVector)), shininess);
			specularTerm += specularPower * specularColor.rgb * specularTextureColor * specularStrength * contribution.attenuation * localLightIntensity;

		}

	}

	float3 finalColor = ambientTerm + diffuseTerm + specularTerm + emissionTerm;

	return float4(finalColor, baseSample.a * diffuseColor.a);

}
