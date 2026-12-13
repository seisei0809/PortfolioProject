#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// customParameters0.x（CustomFloat0）: 法線の方向へ膨らませる距離（World単位）

// 標準の静止Modelの頂点の入力。並びはCoreの頂点の形と同じ。
struct VSInput {

    float3 position : POSITION;
    float4 color : COLOR;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float2 texcoord : TEXCOORD;

};

// Materialで差し替える頂点シェーダーの例。頂点を法線の方向へ押し出して、形をひと回り大きく描く。
PSInput VSMain(VSInput input) {

    PSInput output;
    float3 worldNormal = normalize(mul(float4(input.normal, 0.0f), world).xyz);
    float3 worldPosition = mul(float4(input.position, 1.0f), world).xyz + worldNormal * customParameters0.x;
    output.position = mul(float4(worldPosition, 1.0f), viewProjection);
    output.worldPosition = worldPosition;
    output.lightClipPosition = mul(float4(worldPosition, 1.0f), lightViewProjection);
    output.color = input.color;
    output.normal = worldNormal;
    output.tangent = float4(normalize(mul(float4(input.tangent.xyz, 0.0f), world).xyz), input.tangent.w);
    output.texcoord = input.texcoord;
    return output;

}
