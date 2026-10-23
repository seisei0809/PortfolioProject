Texture2D baseTexture : register(t0);
#include "DecalProjection.hlsli"
SamplerState linearClampSampler : register(s2);

// 円画像の中心方向と開き角だけを制限し、模様はTextureから読む。
float SectorCoverage(float2 offset) {

    float radius = length(offset);
    float2 aligned = float2(offset.x * sector.y - offset.y * sector.z,
        offset.x * sector.z + offset.y * sector.y);
    float angle = radius > 0.00001 ? abs(atan2(aligned.x, aligned.y)) : 0;
    return sector.x > 0 && angle <= sector.x ? 1 : 0;

}

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    DecalSurface surface = ProjectDecal(position, texcoord);
    float3 local = surface.local;
    // 扇形も円画像を使い、角度の外側だけを除外する。
    float coverage = shape == 1 ? SectorCoverage(local.xz * 2) : 1;
    float2 uv = float2(local.x + 0.5, 0.5 - local.z);
    float4 result = baseTexture.Sample(linearClampSampler, uv) * decalColor;
    result.a *= coverage;
    return result;

}
