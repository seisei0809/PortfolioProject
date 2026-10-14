Texture2D baseTexture : register(t0);
Texture2D shadowTexture : register(t1);
Texture2D specularTexture : register(t2);
Texture2D emissionTexture : register(t3);
Texture2D normalTexture : register(t4);
Texture2D shadowMapTexture : register(t5);
SamplerState baseSampler : register(s0);
SamplerState shadowSampler : register(s1);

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

float CalculateShadowFactor(float4 lightClipPosition){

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

	float shadowMapDepth = shadowMapTexture.Sample(shadowSampler, shadowTexcoord).r;
	float depthBias = 0.003f;
	float lit = step(currentDepth - depthBias, shadowMapDepth);
	return lerp(1.0f, lit, insideShadowMap);

}

float4 PSMain(PSInput input) : SV_TARGET{

	float3 normal = normalize(input.normal);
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

	float3 viewVector = normalize(cameraPosition.xyz - input.worldPosition);
	uint lightCount = min((uint)lightParams.y, SceneLightCount);

	float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
	float4 shadowSample = shadowTexture.Sample(baseSampler, input.texcoord);
	float4 specularSample = specularTexture.Sample(baseSampler, input.texcoord);
	float4 emissionSample = emissionTexture.Sample(baseSampler, input.texcoord);
	float3 baseColor = baseSample.rgb;
	float3 shadowTextureColor = shadowSample.rgb;
	float3 specularTextureColor = specularSample.rgb;
	float3 emissionTextureColor = emissionSample.rgb;

	float3 materialDiffuse = diffuseColor.rgb;
	float3 materialAmbient = max(ambientColor.rgb, ambientLight.rgb);

	float3 ambientTerm = baseColor * materialAmbient * 0.25f;

	float shininess = max(materialOptions.x, 1.0f);
	float specularStrength = materialOptions.w;
	float shadowThreshold = materialOptions.y;
	float shadowSmoothness = max(materialOptions.z, 0.001f);

	float3 diffuseTerm = 0.0f;
	float3 specularTerm = 0.0f;
	float3 emissionTerm = emissionTextureColor * emissiveColor.rgb;

	LightContribution directionalContribution = EvaluateDirectionalLight();
	float directionalLambert = saturate(dot(normal, directionalContribution.lightVector));
	float directionalShadowFactor = CalculateShadowFactor(input.lightClipPosition);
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

	float3 directionalHalfVector = normalize(directionalContribution.lightVector + viewVector);
	float directionalSpecularPower = pow(saturate(dot(normal, directionalHalfVector)), shininess);
	specularTerm += directionalSpecularPower * specularColor.rgb * specularTextureColor * specularStrength * directionalContribution.attenuation * directionalShadowFactor;

	const float localLightIntensity = 1.4f;
	for (uint lightIndex = 0; lightIndex < lightCount; ++lightIndex){

		LightContribution contribution = EvaluateLocalLight(sceneLights[lightIndex], input.worldPosition);

		float lambert = saturate(dot(normal, contribution.lightVector));
		float toonFactor = smoothstep(
			shadowThreshold - shadowSmoothness,
			shadowThreshold + shadowSmoothness,
			lambert);
		float3 textureColor = lerp(shadowColor, baseColor, toonFactor);
		float diffuseLight = 0.35f + lambert * 0.65f;
		diffuseTerm += textureColor * materialDiffuse * contribution.lightColor * diffuseLight * contribution.attenuation * localLightIntensity;

		float3 halfVector = normalize(contribution.lightVector + viewVector);
		float specularPower = pow(saturate(dot(normal, halfVector)), shininess);
		specularTerm += specularPower * specularColor.rgb * specularTextureColor * specularStrength * contribution.attenuation * localLightIntensity;

	}

	float3 finalColor = ambientTerm + diffuseTerm + specularTerm + emissionTerm;

	return float4(finalColor, baseSample.a * diffuseColor.a);

}
