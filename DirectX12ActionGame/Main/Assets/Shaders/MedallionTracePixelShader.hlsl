Texture2D traceTexture : register(t0);
#include "../../../Core/Shaders/DecalProjection.hlsli"
SamplerState linearClampSampler : register(s2);

cbuffer MaterialConstants : register(b1) {

    // RGB: 光の色、A: なぞった後に残る明るさ
    float4 diffuseColor;
    float4 ambientColor;
    float4 specularColor;
    // RGB: なぞる先端の色、A: 先端の明るさ
    float4 emissiveColor;
    float4 shadeColor;
    // 先端の鋭さ、全体の明るさ
    float4 materialOptions;
    // なぞった進み具合（0〜1.15）、全体の消え具合（1で表示）
    float4 customParameters0;
    float4 customParameters1;

};

// 床の紋章の線（R）を、なぞる順番（G）に沿って光らせる。進み具合より前の線は残って光り、先端は強く光る。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    DecalSurface surface = ProjectDecal(position, texcoord);
    float2 uv = float2(surface.local.x + 0.5, 0.5 - surface.local.z);
    float4 trace = traceTexture.Sample(linearClampSampler, uv);
    float progress = customParameters0.x;
    float lit = step(trace.g, progress);
    float head = exp(-max(progress - trace.g, 0.0f) * materialOptions.x) * lit;
    float3 color = (diffuseColor.rgb * diffuseColor.a * lit + emissiveColor.rgb * emissiveColor.a * head) * trace.r;
    color *= materialOptions.y * customParameters0.y;
    clip(max(color.r, max(color.g, color.b)) - 0.001f);
    return float4(color, decalOpacity);

}
