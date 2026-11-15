#include "../../../Core/Shaders/ModelShaderCommon.hlsli"
#include "CloudTexture.hlsli"

// 雲の層の板。重さを抑えるため形は計算せず、端がつながる雲模様の画像（R: 大きな塊、G: 細かい模様）を読む。
// DiffuseColor: 日の当たる雲の色、a: 最大の不透明度
// AmbientColor: 影側の色
// SpecularColor: 太陽の方向xyz、w: 日の当たる側の強さ
// EmissiveColor: 薄い縁に足す光の色、a: 強さ
// ShadeColor: 中央を空ける内半径・内側のぼかし幅・遠くで消え始める距離・消え終わる距離
// CustomVector0: 経過秒、流れX（m/秒）、流れZ（m/秒）、細かい模様が別に流れる速さの倍率
// CustomVector1: 模様の細かさ（1/m）、被覆（小さいほど雲が多い）、縁のぼかし幅、高さによる模様のずれ


// 画像1枚が覆う長さを模様の細かさの4倍にし、大きな雲の塊を作る。
static const float TileScale = 0.25f;

// 大きな塊と細かい模様を重ね、縁で0になり内側の盛り上がりまで起伏を残す高さを求める。
float CloudHeight(float2 large, float2 detail) {

    float shape = saturate((SampleCloud(large).r - 0.25f) * 2.5f) * 0.75f
        + SampleCloud(detail).g * 0.35f;
    return saturate((shape - customParameters1.y) / (customParameters1.z * 3.0f));

}

float4 PSMain(PSInput input) : SV_TARGET {

    // 大きな塊を流し、細かい模様は少し違う速さで流して形をゆっくり変える。層の高さで読む位置をずらす
    float elapsed = customParameters0.x;
    float2 offset = input.worldPosition.y * customParameters1.w;
    float2 large = ((input.worldPosition.xz - customParameters0.yz * elapsed) * customParameters1.x + offset) * TileScale;
    float2 detail = ((input.worldPosition.xz - customParameters0.yz * elapsed * customParameters0.w) * customParameters1.x * 3.7f + offset) * TileScale;
    float height = CloudHeight(large, detail);
    float coverage = saturate(height * 3.0f);
    if (coverage <= 0.0f) {

        discard;

    }

    // 高さを地形のようにみなして面の向きを求め、太陽に向いた盛り上がりを明るく、谷と裏側を影色にする
    const float delta = 0.004f;
    float dx = CloudHeight(large + float2(delta, 0.0f), detail) - height;
    float dz = CloudHeight(large + float2(0.0f, delta), detail) - height;
    float3 normal = normalize(float3(-dx / delta * 0.02f, 0.35f, -dz / delta * 0.02f));
    float3 sun = normalize(specularColor.xyz);
    float facing = saturate(dot(normal, sun) * 0.5f + 0.5f);
    float light = saturate(facing * facing * (0.5f + 0.5f * height)) * specularColor.w;
    float3 color = lerp(ambientColor.rgb * 0.8f, diffuseColor.rgb, light);

    // 薄い縁は光を透かして明るく光らせる
    color += emissiveColor.rgb * emissiveColor.a * saturate(1.0f - coverage * 1.5f) * facing;

    // 中央を空ける指定と、遠くで空へ溶かす指定をかける
    float radius = length(input.worldPosition.xz);
    float inner = shadeColor.y > 0.0f ? smoothstep(shadeColor.x, shadeColor.x + shadeColor.y, radius) : 1.0f;
    float distance = length(input.worldPosition - cameraPosition.xyz);
    float fade = 1.0f - smoothstep(shadeColor.z, shadeColor.w, distance);
    return float4(color, coverage * diffuseColor.a * inner * fade);

}
