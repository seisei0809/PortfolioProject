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

	float3 normalColor = normal * 0.5f + 0.5f;
	return float4(normalColor, 1.0f);

}
