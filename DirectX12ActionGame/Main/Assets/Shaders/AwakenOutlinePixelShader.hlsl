#include "Outline.hlsli"

// diffuseColor.rgb: 最初の色
// customParameters0: 経過秒、模様の間隔（Pixel）、流れる速さ（Pixel/秒）、明るさ
// customParameters1〜3のrgb: 2番目から最後までの色

// 等間隔に置いた4色を、最後の色から最初の色まで線形補間してつなぐ。
struct OutlineOutput {

    float4 color : SV_TARGET;
    float depth : SV_DEPTH;

};

OutlineOutput PSMain(float4 position : SV_POSITION) {

    // 体の深度を書き、柱などの手前の物に隠れた縁は深度テストで消す。
    OutlineSample outline = SampleOutline(position.xy);
    float time = customParameters0.x;
    float spacing = max(customParameters0.y, 1.0f);
    float3 colors[4] = { diffuseColor.rgb, customParameters1.rgb, customParameters2.rgb, customParameters3.rgb };
    float phase = (position.x + position.y * 0.6f - time * customParameters0.z) / spacing;
    float palettePosition = frac(phase * 0.25f) * 4.0f;
    uint index = (uint)palettePosition;
    float3 color = lerp(colors[index], colors[(index + 1u) % 4u], frac(palettePosition));
    OutlineOutput output;
    output.color = float4(color * customParameters0.w, outline.coverage);
    output.depth = outline.depth;
    return output;

}
