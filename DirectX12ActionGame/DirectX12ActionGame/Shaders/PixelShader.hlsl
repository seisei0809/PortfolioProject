Texture2D baseTexture : register(t0);
Texture2D shadowTexture : register(t1);
Texture2D specularTexture : register(t2);
Texture2D emissionTexture : register(t3);
SamplerState baseSampler : register(s0);

static const uint SceneLightCount = 9;

struct GpuSceneLight{

	float4 positionRange;
	float4 directionInner;
	float4 colorOuter;

};

cbuffer SceneConstantBuffer : register(b0){

	float4x4 worldViewProjection;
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

};

struct PSInput{

	float4 position : SV_POSITION;
	float3 worldPosition : TEXCOORD1;
	float4 color : COLOR;
	float3 normal : NORMAL;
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

LightContribution EvaluateLocalLight(GpuSceneLight sceneLight, float3 worldPosition, float spotMask){

	LightContribution contribution;
	float3 toLight = sceneLight.positionRange.xyz - worldPosition;
	float distance = length(toLight);
	float pointAttenuation = CalculateAttenuation(distance, sceneLight.positionRange.w);
	contribution.lightVector = normalize(toLight);

	float3 spotDirection = normalize(sceneLight.directionInner.xyz);
	float cosAngle = dot(spotDirection, normalize(worldPosition - sceneLight.positionRange.xyz));
	float spotFactor = smoothstep(sceneLight.colorOuter.w, sceneLight.directionInner.w, cosAngle);
	contribution.attenuation = pointAttenuation * lerp(1.0f, spotFactor, spotMask);
	contribution.lightColor = sceneLight.colorOuter.rgb;
	return contribution;

}

float4 PSMain(PSInput input) : SV_TARGET{

	float3 normal = normalize(input.normal);
	float3 viewVector = normalize(cameraPosition.xyz - input.worldPosition);
	uint lightCount = min((uint)lightParams.y, SceneLightCount);
	float lightTypeValue = lightParams.x;
	float directionalMask = 1.0f - saturate(abs(lightTypeValue - 0.0f));
	float spotMask = 1.0f - saturate(abs(lightTypeValue - 2.0f));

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
	float directionalToonFactor = smoothstep(
		shadowThreshold - shadowSmoothness,
		shadowThreshold + shadowSmoothness,
		directionalLambert);
	float3 shadowColor = shadowTextureColor * shadeColor.rgb;
	float3 directionalTextureColor = lerp(shadowColor, baseColor, directionalToonFactor);
	float directionalDiffuseLight = 0.35f + directionalLambert * 0.65f;
	diffuseTerm += directionalTextureColor * materialDiffuse * directionalContribution.lightColor * directionalDiffuseLight * directionalContribution.attenuation * directionalMask;

	float3 directionalHalfVector = normalize(directionalContribution.lightVector + viewVector);
	float directionalSpecularPower = pow(saturate(dot(normal, directionalHalfVector)), shininess);
	specularTerm += directionalSpecularPower * specularColor.rgb * specularTextureColor * specularStrength * directionalContribution.attenuation * directionalMask;

	const float pointLightIntensity = 0.75f;
	const float spotLightIntensity = 3.2f;
	float localLightIntensity = lerp(pointLightIntensity, spotLightIntensity, spotMask);

	for (uint lightIndex = 0; lightIndex < lightCount; ++lightIndex){

		LightContribution contribution = EvaluateLocalLight(sceneLights[lightIndex], input.worldPosition, spotMask);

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
