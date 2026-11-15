#include "ModelShaderCommon.hlsli"

Texture2D baseTexture : register(t0);
SamplerState baseSampler : register(s0);

void PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) {

    // 通常の不透明素材はTextureを読まず、切り抜き素材だけ葉の形で影を落とす。
    if (alphaCutoff > 0) {

        clip(baseTexture.Sample(baseSampler, texcoord).a * diffuseColor.a - alphaCutoff);

    }

}
