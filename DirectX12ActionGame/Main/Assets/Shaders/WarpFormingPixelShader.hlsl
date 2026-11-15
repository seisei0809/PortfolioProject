#include "../../../Core/Shaders/PhongLighting.hlsli"

// 照明は元のSlotの質感（Texture・影色・反射）を引き継いだ通常のPhongで計算し、演出の値はCustomVectorで受け取る。
// CustomVector0: 境目のWorld高さ、境目から下へ光が残る幅（m）、未使用、未使用
// CustomVector1: 境目より上に出すホログラムの高さ（m）、横縞の間隔（画素）、横縞が下へ流れる速さ（画素/秒）、経過秒
// CustomVector2: 境目とホログラムのネオン色（rgb）と強さ（a）
// CustomVector3: ノイズの欠片の色（rgb）と強さ（a）

// 格子点ごとに0から1の乱数を返す。
float WarpHash(float2 cell) {

    float3 p = frac(float3(cell.xyx) * 0.1031f);
    p += dot(p, p.yzx + 33.33f);
    return frac((p.x + p.y) * p.z);

}

// 体を足元から描き出す。境目より上は横縞だけのホログラム、境目のすぐ下はネオンの輪郭とノイズの欠片で光らせる。
float4 PSMain(PSInput input) : SV_TARGET {

    float front = customParameters0.x;
    float below = front - input.worldPosition.y;
    float ghostHeight = max(customParameters1.x, 0.0001f);
    clip(below + ghostHeight);

    float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
    // 元が透過・加算のSlotは同じ合成方法で描かれるため、切り抜きは元のAlphaCutoffだけにして元のAlphaを返す。
    float alpha = baseSample.a * diffuseColor.a;
    clip(alpha - alphaCutoff);
    float time = customParameters1.w;
    float3 neon = customParameters2.rgb * customParameters2.a;
    float3 viewDirection = normalize(cameraPosition.xyz - input.worldPosition);
    float rim = pow(saturate(1.0f - abs(dot(normalize(input.normal), viewDirection))), 2.0f);

    // 画面の横縞を下へ流し、境目から離れるほど細くして、上から走査されて組み上がるように見せる
    float stripe = frac((input.position.y - time * customParameters1.z) / max(customParameters1.y, 1.0f));
    if (below < 0.0f) {

        float height = saturate(-below / ghostHeight);
        clip(lerp(0.55f, 0.08f, height) - stripe);
        return float4(neon * (0.6f + 1.4f * rim) * (1.0f - height * 0.7f), alpha);

    }

    // 描き出された部分は、通常の描画と同じ照明・影で照らす
    float3 lit = ShadePhong(SamplePhongSurface(input, baseSample.rgb));

    // 境目の真上は白く、その下は輪郭のネオンと横縞を重ね、離れるほど元の色へ戻す
    float band = 1.0f - saturate(below / max(customParameters0.y, 0.0001f));
    float edge = 1.0f - saturate(below / 0.03f);
    float3 color = lit + neon * band * band * (0.4f + rim * 2.0f + step(stripe, 0.3f) * 0.6f);
    color += float3(1.0f, 1.0f, 1.0f) * edge * 2.0f;

    // 境目付近に、画面の四角い区画単位でノイズの欠片をまたたかせる
    float2 block = floor(input.position.xy / float2(18.0f, 6.0f));
    float flicker = WarpHash(block + floor(time * 12.0f));
    color += customParameters3.rgb * customParameters3.a * band * step(0.93f, flicker);
    return float4(color, alpha);

}
