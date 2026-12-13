// 画面全体をだんだん白く飛ばし（CustomFloat0）、その後だんだん暗くする（CustomFloat1）。裁きの光球で倒れた時のDiedまでの移り変わりに使う。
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
    // 白くなる量は、明るい所から先に白へ飛ぶよう輝度で少し前倒しする
    float luminance = dot(source.rgb, float3(0.2126, 0.7152, 0.0722));
    float white = saturate(customParameters0.x * (1.0 + 0.5 * luminance));
    float3 color = lerp(source.rgb, float3(1.0, 1.0, 1.0), white);
    return float4(color * (1.0 - saturate(customParameters0.y)), source.a);
}
