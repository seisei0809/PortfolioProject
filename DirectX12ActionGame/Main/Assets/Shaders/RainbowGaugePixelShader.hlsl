Texture2D spriteTexture : register(t0);
SamplerState spriteSampler : register(s0);

// pattern: 経過秒、1色分の幅（Pixel）、右へ流れる速さ（Pixel/秒）、明るさ
// shape: 斜めの傾き（下へ1Pixel進む間に横へずれるPixel）、色の数
// colors: 並べる色
cbuffer SpriteShaderParameters : register(b1) {

    float4 pattern;
    float4 shape;
    float4 colors[6];

};

struct PSInput {

    float4 position : SV_POSITION;
    float4 color : COLOR;
    float2 texcoord : TEXCOORD;
    float signedDistanceField : SDF;
    float2 radialFill : RADIAL;

};

// 等間隔に置いた色を、最後の色から最初の色まで線形補間してつなぐ。覚醒の輪郭と同じ並べ方。
float4 PSMain(PSInput input) : SV_TARGET {

    uint count = max((uint)shape.y, 1u);
    float phase = (input.position.x + input.position.y * shape.x - pattern.x * pattern.z) / max(pattern.y, 1.0f);
    float palettePosition = frac(phase / count) * count;
    uint index = min((uint)palettePosition, count - 1u);
    float3 color = lerp(colors[index].rgb, colors[(index + 1u) % count].rgb, frac(palettePosition));
    float4 image = spriteTexture.Sample(spriteSampler, input.texcoord);
    return float4(color * pattern.w * image.rgb, image.a * input.color.a);

}
