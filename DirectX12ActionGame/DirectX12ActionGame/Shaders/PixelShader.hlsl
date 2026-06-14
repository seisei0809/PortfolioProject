Texture2D baseTexture : register(t0);
Texture2D shadowTexture : register(t1);
Texture2D specularTexture : register(t2);
Texture2D emissionTexture : register(t3);
SamplerState baseSampler : register(s0);

cbuffer SceneConstantBuffer : register(b0){

	float4x4 worldViewProjection;
	float4x4 world;
	float4 lightDirection;
	float4 cameraPosition;
	float4 lightColor;
	float4 ambientLight;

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

float4 PSMain(PSInput input) : SV_TARGET{

	float3 normal = normalize(input.normal);
	float3 lightVector = normalize(-lightDirection.xyz);
	float3 viewVector = normalize(cameraPosition.xyz - input.worldPosition);
	float3 halfVector = normalize(lightVector + viewVector);

	float lambert = saturate(dot(normal, lightVector));
	float shadowThreshold = materialOptions.y;
	float shadowSmoothness = max(materialOptions.z, 0.001f);
	float toonFactor = smoothstep(
		shadowThreshold - shadowSmoothness,
		shadowThreshold + shadowSmoothness,
		lambert);

	float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
	float4 shadowSample = shadowTexture.Sample(baseSampler, input.texcoord);
	float4 specularSample = specularTexture.Sample(baseSampler, input.texcoord);
	float4 emissionSample = emissionTexture.Sample(baseSampler, input.texcoord);
	float3 baseColor = baseSample.rgb;
	float3 shadowTextureColor = shadowSample.rgb;
	float3 specularTextureColor = specularSample.rgb;
	float3 emissionTextureColor = emissionSample.rgb;

	float3 shadowColor = shadowTextureColor * shadeColor.rgb;
	float3 textureColor = lerp(shadowColor, baseColor, toonFactor);
	float diffuseLight = 0.35f + lambert * 0.65f;
	float3 materialDiffuse = diffuseColor.rgb;
	float3 materialAmbient = max(ambientColor.rgb, ambientLight.rgb);
	float3 ambientTerm = baseColor * materialAmbient * 0.25f;
	float3 diffuseTerm = textureColor * materialDiffuse * lightColor.rgb * diffuseLight;

	float shininess = max(materialOptions.x, 1.0f);
	float specularStrength = materialOptions.w;
	float specularPower = pow(saturate(dot(normal, halfVector)), shininess);
	float3 specularTerm = specularPower * specularColor.rgb * specularTextureColor * specularStrength;

	float3 emissionTerm = emissionTextureColor * emissiveColor.rgb;
	float3 finalColor = ambientTerm + diffuseTerm + specularTerm + emissionTerm;

	return float4(finalColor, baseSample.a * diffuseColor.a);

}
