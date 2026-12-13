Texture2D sceneTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1) {
    float4 diffuseColor;
    // xy: 切れ目が通る画面上の点（UV）。ロックオン中は相手、していなければ中央
    float4 ambientColor;
    float4 specularColor;
    float4 emissiveColor;
    float4 shadeColor;
    float4 materialOptions;
    // x: 演出の進み（0〜1）、y: 全体の強さ、z: 斬った線の角度（度、0が水平、正で右上がり）
    float4 customParameters0;
    float4 customParameters1;
};

// 中心へ向けた放射ブラー。
float3 RadialBlur(float2 uv, float strength) {
    float3 sum = 0;
    [unroll] for (int i = 0; i < 12; ++i) {
        float k = 1.0 - strength * (i / 11.0);
        sum += sceneTexture.Sample(linearSampler, 0.5 + (uv - 0.5) * k).rgb;
    }
    return sum / 12.0;
}

float Hash(float n) {
    return frac(sin(n) * 43758.5453);
}

// 光の刃で斬った瞬間。白黒反転の影絵と放射ブラー → 黒地に白い影絵が斬った線で上下にずれ、線は白く光ってギザギザの縁と破片が散る → 元の画面へ戻る。
// 白黒（反転と切れ目）は進みの0〜0.8、元の画面へ戻るのが0.8〜1。尺2.5秒なら白黒が2.0秒になる。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {
    float4 source = sceneTexture.Sample(linearSampler, texcoord);
    float t = saturate(customParameters0.x);
    float strength = saturate(customParameters0.y);
    float aspect = abs(ddy(texcoord.y) / max(abs(ddx(texcoord.x)), 1e-6));
    float angle = radians(customParameters0.z);
    float2 along = float2(cos(angle), -sin(angle));
    float2 across = float2(-along.y, along.x);
    float2 p = (texcoord - ambientColor.xy) * float2(aspect, 1.0);
    float s = dot(p, along);
    float d = dot(p, across);
    float3 result;
    if (t < 0.25) {
        // 白黒反転の影絵と、中心への放射ブラー
        float3 blur = RadialBlur(texcoord, 0.3);
        float lum = dot(blur, float3(0.2126, 0.7152, 0.0722));
        result = lerp(float3(1, 1, 1), float3(0, 0, 0), smoothstep(0.18, 0.24, lum));
    } else if (t < 0.8) {
        float k = (t - 0.25) / 0.55;
        // 斬った線の両側で影絵をずらす（上下に斬り分けられた見た目）
        float side = sign(d);
        float2 shift = across * side * 0.012 * smoothstep(0.0, 0.4, k) / float2(aspect, 1.0);
        float3 shifted = sceneTexture.Sample(linearSampler, texcoord - shift).rgb;
        float lum = dot(shifted, float3(0.2126, 0.7152, 0.0722));
        float sil = smoothstep(0.22, 0.28, lum);
        // 線の縁をギザギザにする（線に沿った細かい刻みで太さを揺らす）
        float jag = (Hash(floor(s * 140.0)) - 0.5) * 0.02 + (Hash(floor(s * 37.0) + 3.0) - 0.5) * 0.03;
        float width = lerp(0.01, 0.06, smoothstep(0.0, 0.25, k)) * (1.0 - smoothstep(0.7, 1.0, k));
        float band = 1.0 - smoothstep(width, width + 0.004, abs(d + jag));
        float glow = exp(-abs(d) / max(width * 3.0, 1e-3)) * 0.8;
        // 線の上に散る白い破片（細い菱形）
        float cell = floor(s * 18.0);
        float shardPos = (Hash(cell) - 0.5) * 0.25;
        float shard = step(0.55, Hash(cell + 7.0)) * (1.0 - smoothstep(0.0, 0.012, abs(d - shardPos - (frac(s * 18.0) - 0.5) * 0.05)))
            * step(abs(frac(s * 18.0) - 0.5), 0.3);
        result = saturate(float3(sil, sil, sil) * 0.95 + (band + glow + shard) * float3(1, 1, 1));
    } else {
        // 元の画面へ戻る
        float k = (t - 0.8) / 0.2;
        float3 blur = RadialBlur(texcoord, 0.25 * (1.0 - k));
        result = lerp(blur, source.rgb, k);
    }
    return float4(lerp(source.rgb, result, strength), source.a);
}
