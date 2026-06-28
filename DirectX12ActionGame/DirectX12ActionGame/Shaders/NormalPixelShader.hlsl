Texture2D normalTexture : register(t4);
SamplerState baseSampler : register(s0);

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

};

struct PSInput{

	float4 position : SV_POSITION;
	float3 worldPosition : TEXCOORD1;
	float4 lightClipPosition : TEXCOORD2;
	float4 color : COLOR;
	float3 normal : NORMAL;
	float3 tangent : TANGENT;
	float2 texcoord : TEXCOORD;

};

float4 PSMain(PSInput input) : SV_TARGET{

	float3 normal = normalize(input.normal);
	float3 tangent = normalize(input.tangent - normal * dot(input.tangent, normal));
	float3 bitangent = normalize(cross(normal, tangent));
	float3 normalTextureColor = normalTexture.Sample(baseSampler, input.texcoord).rgb;
	float3 tangentSpaceNormal = normalize(normalTextureColor * 2.0f - 1.0f);
	float3x3 tangentToWorld = float3x3(tangent, bitangent, normal);
	float3 textureNormal = normalize(mul(tangentSpaceNormal, tangentToWorld));
	float normalTextureStrength = lightParams.z;
	normal = normalize(lerp(normal, textureNormal, normalTextureStrength));

	float3 normalColor = normal * 0.5f + 0.5f;
	return float4(normalColor, 1.0f);

}
