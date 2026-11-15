#include "ShadowCascadeSelection.hlsli"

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

struct VSInput{

    float3 position : POSITION;
    float2 texcoord : TEXCOORD;
    float4 instanceWorld0 : INSTANCEWORLD0;
    float4 instanceWorld1 : INSTANCEWORLD1;
    float4 instanceWorld2 : INSTANCEWORLD2;
    float4 instanceWorld3 : INSTANCEWORLD3;

};

float4 CalculateShadowPosition(VSInput input, out float3 worldPosition){

    float4x4 instanceWorld = float4x4(
        input.instanceWorld0,
        input.instanceWorld1,
        input.instanceWorld2,
        input.instanceWorld3);
    float4 position = mul(float4(input.position, 1.0f), instanceWorld);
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

