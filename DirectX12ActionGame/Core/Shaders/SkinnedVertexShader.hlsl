#include "MorphTarget.hlsli"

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

cbuffer SkinningConstantBuffer : register(b2){

	float4x4 boneMatrices[512];

};

struct VSInput{

	float3 position : POSITION;
	float4 color : COLOR;
	float3 normal : NORMAL;
		float4 tangent : TANGENT;
	float2 texcoord : TEXCOORD;
	uint4 boneIndices : BONEINDICES;
	float4 boneWeights : BONEWEIGHTS;
	uint vertexId : SV_VertexID;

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

float4x4 CreateSkinMatrix(uint4 boneIndices, float4 boneWeights){

	return
		boneMatrices[boneIndices.x] * boneWeights.x +
		boneMatrices[boneIndices.y] * boneWeights.y +
		boneMatrices[boneIndices.z] * boneWeights.z +
		boneMatrices[boneIndices.w] * boneWeights.w;

}

PSInput VSMain(VSInput input){

	ApplyMorphTarget(input.vertexId, input.position, input.normal);
	float4x4 skinMatrix = CreateSkinMatrix(input.boneIndices, input.boneWeights);
	float4 localPosition = mul(float4(input.position, 1.0f), skinMatrix);
	float3 localNormal = normalize(mul(float4(input.normal, 0.0f), skinMatrix).xyz);
		float3 localTangent = normalize(mul(float4(input.tangent.xyz, 0.0f), skinMatrix).xyz);

	PSInput output;
	float4 worldPosition = mul(localPosition, world);
	output.position = mul(localPosition, worldViewProjection);
	output.worldPosition = worldPosition.xyz;
	output.lightClipPosition = mul(localPosition, lightWorldViewProjection);
	output.color = input.color;
	output.normal = normalize(mul(float4(localNormal, 0.0f), world).xyz);
		output.tangent = float4(
			normalize(mul(float4(localTangent, 0.0f), world).xyz),
			input.tangent.w);
	output.texcoord = input.texcoord;
	return output;

}
