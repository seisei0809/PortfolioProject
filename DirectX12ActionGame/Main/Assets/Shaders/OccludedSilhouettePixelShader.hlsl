#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// レイヤーの深度（深度を写すレイヤー＝背景の床・壁・柱などの不透明面だけの深度）。Rendererがt7へ渡す。
Texture2D<float> layerDepthTexture : register(t7);

// diffuseColor: シルエットの色（aで濃さ）

// 背景の物に隠れた所だけを塗る。見えている所（背景より手前）は描かない。
float4 PSMain(PSInput input) : SV_TARGET {

    float background = layerDepthTexture.Load(int3(input.position.xy, 0));
    if (input.position.z <= background) {

        discard;

    }
    return diffuseColor;

}
