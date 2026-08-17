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
	uint4 boneIndices : BONEINDICES;
	float4 boneWeights : BONEWEIGHTS;
	uint vertexId : SV_VertexID;

};

float4x4 CreateSkinMatrix(uint4 boneIndices, float4 boneWeights){

	return
		boneMatrices[boneIndices.x] * boneWeights.x +
		boneMatrices[boneIndices.y] * boneWeights.y +
		boneMatrices[boneIndices.z] * boneWeights.z +
		boneMatrices[boneIndices.w] * boneWeights.w;

}

float4 VSMain(VSInput input) : SV_POSITION{

	ApplyMorphPosition(input.vertexId, input.position);
	float4x4 skinMatrix = CreateSkinMatrix(input.boneIndices, input.boneWeights);
	float4 localPosition = mul(float4(input.position, 1.0f), skinMatrix);
	return mul(localPosition, lightWorldViewProjection);

}
