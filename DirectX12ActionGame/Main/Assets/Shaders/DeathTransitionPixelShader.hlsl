Texture2D sceneTexture : register(t0);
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

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {
    float4 source = sceneTexture.Sample(linearSampler, texcoord);
    float luminance = dot(source.rgb, float3(0.2126, 0.7152, 0.0722));
    float3 color = lerp(source.rgb, luminance.xxx, saturate(customParameters0.x));
    return float4(color * (1.0 - saturate(customParameters0.y)), source.a);
}
