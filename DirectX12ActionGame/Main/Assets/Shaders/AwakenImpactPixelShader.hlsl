Texture2D sceneTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1) {
    // RGB: 光の色
    float4 diffuseColor;
    float4 ambientColor;
    float4 specularColor;
    float4 emissiveColor;
    float4 shadeColor;
    float4 materialOptions;
    // x: 演出の進み（0〜1）、y: 全体の強さ
    float4 customParameters0;
    float4 customParameters1;
};

// 中心へ向けた放射ブラー。
float3 RadialBlur(float2 uv, float2 center, float strength) {
    float3 sum = 0;
    [unroll] for (int i = 0; i < 12; ++i) {
        float k = 1.0 - strength * (i / 11.0);
        sum += sceneTexture.Sample(linearSampler, center + (uv - center) * k).rgb;
    }
    return sum / 12.0;
}

float Hash(float n) {
    return frac(sin(n) * 43758.5453);
}

// 光の柱が天井を突き破る一瞬に、白黒の反転・十字の閃光・輪・集中線・走査線で崩れる影絵が次々に入れ替わる。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {
    float4 source = sceneTexture.Sample(linearSampler, texcoord);
    float t = saturate(customParameters0.x);
    float strength = saturate(customParameters0.y);
    float aspect = abs(ddy(texcoord.y) / max(abs(ddx(texcoord.x)), 1e-6));
    float2 center = float2(0.5, 0.5);
    float2 p = (texcoord - center) * float2(aspect, 1.0);
    float r = length(p);
    float angle = atan2(p.y, p.x);
    float3 glow = diffuseColor.rgb;
    float3 result;
    if (t < 0.18) {
        // 白黒の反転した影絵と、中心への強い放射ブラー
        float3 blur = RadialBlur(texcoord, center, 0.35);
        float lum = dot(blur, float3(0.2126, 0.7152, 0.0722));
        float sil = smoothstep(0.18, 0.24, lum);
        result = lerp(float3(1, 1, 1), float3(0, 0, 0), sil);
    } else if (t < 0.40) {
        // 黒地に白い四方の閃光・輪・集中線と、白い影絵
        float lum = dot(source.rgb, float3(0.2126, 0.7152, 0.0722));
        float sil = smoothstep(0.25, 0.3, lum) * 0.35;
        float ax = abs(p.x), ay = abs(p.y);
        float star = saturate(0.012 / max(ax * ay * 6.0 + r * 0.02, 1e-4) - 0.2) * smoothstep(0.9, 0.0, r);
        float ring = smoothstep(0.012, 0.0, abs(r - lerp(0.25, 0.38, (t - 0.18) / 0.22)));
        float lines = step(0.93, Hash(floor(angle * 40.0))) * smoothstep(0.15, 0.6, r);
        result = saturate(float3(sil, sil, sil) + (star + ring + lines) * float3(1, 1, 1));
        result = lerp(result, result * glow, 0.25);
    } else if (t < 0.60) {
        // 白地に黒い放射の筋と、反転した放射ブラー
        float3 blur = RadialBlur(texcoord, center, 0.5);
        float lum = dot(blur, float3(0.2126, 0.7152, 0.0722));
        float streak = step(0.72, Hash(floor(angle * 26.0) + floor(t * 30.0))) * smoothstep(0.08, 0.5, r);
        float core = smoothstep(0.35, 0.0, r);
        float ink = saturate(streak * (1.0 - core) + (1.0 - lum) * 0.15);
        result = lerp(float3(1, 1, 1), float3(0.02, 0.02, 0.06), ink);
    } else if (t < 0.80) {
        // 走査線で横にずれて崩れる白い影絵と、横へ流れる光の線
        float band = floor(texcoord.y * 90.0);
        float shift = (Hash(band + floor(t * 60.0)) - 0.5) * 0.06 * step(0.55, Hash(band * 1.7));
        float3 shifted = sceneTexture.Sample(linearSampler, texcoord + float2(shift, 0)).rgb;
        float lum = dot(shifted, float3(0.2126, 0.7152, 0.0722));
        float sil = smoothstep(0.22, 0.28, lum);
        float streak = step(0.985, Hash(band * 3.1)) * smoothstep(0.0, 0.4, texcoord.x);
        result = saturate(float3(sil, sil, sil) + streak);
    } else {
        // 元の画面へ戻る：放射ブラーと白い光が引いていく
        float k = (t - 0.8) / 0.2;
        float3 blur = RadialBlur(texcoord, center, 0.3 * (1.0 - k));
        result = lerp(saturate(blur + glow * 0.6), source.rgb, k);
    }
    return float4(lerp(source.rgb, result, strength), source.a);
}
