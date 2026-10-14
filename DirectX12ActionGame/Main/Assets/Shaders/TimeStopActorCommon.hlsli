cbuffer SceneConstants : register(b0) {

    float4x4 worldViewProjection;
    float4x4 lightWorldViewProjection;
    float4x4 viewProjection;
    float4x4 lightViewProjection;
    float4x4 world;
    float4 cameraPosition;

};

cbuffer MaterialConstants : register(b1) {

    float4 diffuseColor;
    float4 ambientColor;
    float4 specularColor;
    float4 emissiveColor;
    float4 shadeColor;
    float4 materialOptions;
    float4 customParameters0;
    float4 customParameters1;

};

struct PSInput {

    float4 position : SV_POSITION;
    float3 worldPosition : TEXCOORD1;
    float4 lightClipPosition : TEXCOORD2;
    float4 color : COLOR;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float2 texcoord : TEXCOORD;

};

// カメラとの角度から輪郭を求める。調整係数はMaterialで保持する。
float ActorRim(PSInput input) {

    float3 direction = normalize(cameraPosition.xyz - input.worldPosition);
    return pow(saturate(1.0f - abs(dot(normalize(input.normal), direction))), ambientColor.y);

}

// 固定した画素セルごとのSeedを時間で更新する。座標にtickを足さず、斜めの並進を作らない。
float ActorGrain(float2 cell, float tick) {

    float cellSeed = frac(sin(dot(cell, float2(12.9898f, 78.233f))) * 43758.5453f);
    return frac(sin(cellSeed * 43758.5453f + tick) * 43758.5453f);

}

