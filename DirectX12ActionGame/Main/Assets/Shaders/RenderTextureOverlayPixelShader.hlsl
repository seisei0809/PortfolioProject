// Materialの任意名のTextureの最初の枠（ゲーム側の描画先など）。
Texture2D overlayTexture : register(t0, space1);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1) {
    float4 diffuseColor;
    float4 ambientColor;
    float4 specularColor;
    float4 emissiveColor;
    float4 shadeColor;
    float4 materialOptions;
    float4 customParameters0;
    float4 customParameters1;
};

// 描画先の色をdiffuseColorで色付けして重ねる。透明の所は描かない。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    float4 overlay = overlayTexture.Sample(linearSampler, texcoord);
    return float4(overlay.rgb * diffuseColor.rgb, overlay.a * diffuseColor.a);

}
