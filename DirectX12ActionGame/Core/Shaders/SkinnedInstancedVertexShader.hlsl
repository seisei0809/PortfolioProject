#include "MorphTarget.hlsli"

struct GpuSceneLight{

	float4 positionRange;
	float4 directionInner;
	float4 colorOuter;

};

static const uint SceneLightCount = 9;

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
	float4 instanceWorld0 : INSTANCEWORLD0;
	float4 instanceWorld1 : INSTANCEWORLD1;
	float4 instanceWorld2 : INSTANCEWORLD2;
	float4 instanceWorld3 : INSTANCEWORLD3;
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
	const float4x4 skinMatrix = CreateSkinMatrix(input.boneIndices, input.boneWeights);
	const float4x4 instanceWorld = float4x4(
		input.instanceWorld0,
		input.instanceWorld1,
		input.instanceWorld2,
		input.instanceWorld3);
	const float4 localPosition = mul(float4(input.position, 1.0f), skinMatrix);
	const float3 localNormal = normalize(mul(float4(input.normal, 0.0f), skinMatrix).xyz);
		const float3 localTangent = normalize(mul(float4(input.tangent.xyz, 0.0f), skinMatrix).xyz);

	PSInput output;
	const float4 worldPosition = mul(localPosition, instanceWorld);
	output.position = mul(worldPosition, viewProjection);
	output.worldPosition = worldPosition.xyz;
	output.lightClipPosition = mul(worldPosition, lightViewProjection);
	output.color = input.color;
	output.normal = normalize(mul(float4(localNormal, 0.0f), instanceWorld).xyz);
		output.tangent = float4(
			normalize(mul(float4(localTangent, 0.0f), instanceWorld).xyz),
			input.tangent.w);
	output.texcoord = input.texcoord;
	return output;

}
