#include "ShadowCascadeSelection.hlsli"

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

struct VSInput{

	float3 position : POSITION;
    float2 texcoord : TEXCOORD;

};

float4 CalculateShadowPosition(VSInput input, out float3 worldPosition){

	float4 position = mul(float4(input.position, 1.0f), world);
	worldPosition = position.xyz;
	return mul(position, cascadeProjections[shadowCascadeIndex]);

}

struct ShadowOutput {

    float4 position : SV_POSITION;
    float2 texcoord : TEXCOORD;
    // 影用のCustom PixelShaderが高さなどで切り抜けるよう、World位置も渡す
    float3 worldPosition : TEXCOORD1;

};

ShadowOutput VSMain(VSInput input) {

    ShadowOutput output;
    output.position = CalculateShadowPosition(input, output.worldPosition);
    output.texcoord = input.texcoord;
    return output;

}

