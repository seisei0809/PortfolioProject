#include "../../../Core/Shaders/DecalProjection.hlsli"
#include "../../../Core/Shaders/ModelShaderCommon.hlsli"
#include "CloudTexture.hlsli"

// 投影の画面全体の描画を使い、ステージの深度で止めながら雲の層の中を視線に沿って進んで濃さを積み重ねる。
// 重さを抑えるため、雲の形は計算せず、端がつながる雲模様の画像（R: 大きな塊、G: 縁を削る細かい模様）を読む。
// DiffuseColor: 日の当たる側の色（rgb）、濃さの倍率（a）
// AmbientColor: 影側の色（rgb）
// SpecularColor: 太陽の方向（xyz）、日の当たる側の強さ（w）
// EmissiveColor: 薄い縁に足す光の色（rgb）と強さ（a）
// ShadeColor: 中央を空ける内半径、内側のぼかし幅、遠くで消え始める距離、消え終わる距離
// CustomVector0: 経過秒、流れX（m/秒）、流れZ（m/秒）、高さで模様をずらす量
// CustomVector1: 画像1枚が覆う長さの逆数（1/m）、被覆（大きいほど雲が少ない）、縁のぼかし幅、自分の影の濃さ
// CustomVector2: 層の下端の高さ（m）、層の上端の高さ（m）、外側の半径（m）、視線を進める回数


// World位置での雲の濃さ（0から1）。高さの中ほどで濃く、上下へ向かって削るので、塊の上は丸く盛り上がる。
float VolumeDensity(float3 world, bool withDetail) {

    float height = saturate((world.y - customParameters2.x) / max(customParameters2.y - customParameters2.x, 0.001f));
    float profile = smoothstep(0.0f, 0.35f, height) * (1.0f - smoothstep(0.5f, 1.0f, height));

    // 水平に流し、高さで読む位置を少しずらして、上下で形が変わるようにする
    float elapsed = customParameters0.x;
    float2 uv = (world.xz - customParameters0.yz * elapsed) * customParameters1.x + world.y * customParameters0.w;
    float shape = saturate((SampleCloud(uv).r - 0.25f) * 2.5f);
    if (withDetail) {

        shape -= (SampleCloud(uv * 3.7f + float2(0.37f, 0.71f)).g - 0.5f) * 0.4f;

    }

    // 中央を空け、外側の半径へ近づくほど薄くする
    float radius = length(world.xz);
    float inner = shadeColor.y > 0.0f ? smoothstep(shadeColor.x, shadeColor.x + shadeColor.y, radius) : 1.0f;
    float outer = 1.0f - smoothstep(customParameters2.z * 0.75f, customParameters2.z, radius);
    float carved = shape - customParameters1.y - (1.0f - profile) * 0.8f;
    return saturate(carved / max(customParameters1.z, 0.001f)) * inner * outer;

}

// 画面の位置と深度からWorld位置を復元する。
float3 VolumeWorld(float2 texcoord, float depth) {

    float4 world = mul(float4(texcoord.x * 2 - 1, 1 - texcoord.y * 2, depth, 1), inverseViewProjection);
    return world.xyz / world.w;

}

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    // 視線の始点（近い面）と、ステージの面または遠くの終点を求める
    float depth = depthTexture.Load(int3(int2(position.xy), 0));
    float3 origin = VolumeWorld(texcoord, 0.0f);
    float3 surface = VolumeWorld(texcoord, min(depth, 0.999999f));
    float3 direction = normalize(surface - origin);
    float limit = depth >= 0.999999f ? shadeColor.w : min(length(surface - origin), shadeColor.w);

    // 層の上下の面で区切った区間だけを進める
    float bottom = customParameters2.x;
    float top = customParameters2.y;
    float enter = 0.0f;
    float leave = limit;
    if (abs(direction.y) > 0.0001f) {

        float a = (bottom - origin.y) / direction.y;
        float b = (top - origin.y) / direction.y;
        enter = max(enter, min(a, b));
        leave = min(leave, max(a, b));

    } else if (origin.y < bottom || origin.y > top) {

        discard;

    }

    // 外側の半径の円柱でも区切り、雲を置かない遠くの視線は進めない
    float2 flatOrigin = origin.xz;
    float2 flatDirection = direction.xz;
    float outerRadius = customParameters2.z;
    float a2 = dot(flatDirection, flatDirection);
    if (a2 > 0.000001f) {

        float b2 = dot(flatOrigin, flatDirection);
        float c2 = dot(flatOrigin, flatOrigin) - outerRadius * outerRadius;
        float root = b2 * b2 - a2 * c2;
        if (root <= 0.0f) {

            discard;

        }
        root = sqrt(root);
        enter = max(enter, (-b2 - root) / a2);
        leave = min(leave, (-b2 + root) / a2);

    } else if (dot(flatOrigin, flatOrigin) > outerRadius * outerRadius) {

        discard;

    }
    if (leave <= enter) {

        discard;

    }

    // 画素ごとに開始位置をずらし、少ない回数で進めた時の縞を目立たなくする
    int steps = max((int)customParameters2.w, 1);
    float stepLength = (leave - enter) / steps;
    float jitter = frac(52.9829189f * frac(dot(position.xy, float2(0.06711056f, 0.00583715f))));
    float3 sun = normalize(specularColor.xyz);
    float transmittance = 1.0f;
    float3 color = 0.0f;
    for (int i = 0; i < steps; ++i) {

        float travel = enter + (i + jitter) * stepLength;
        float3 samplePosition = origin + direction * travel;
        float density = VolumeDensity(samplePosition, true);
        if (density <= 0.0f) {

            continue;

        }

        // 太陽の方向に進んだ所の濃さで自分の影を付け、光の当たる側を明るくする
        float toward = VolumeDensity(samplePosition + sun * 3.0f, false);
        float light = exp(-toward * customParameters1.w) * specularColor.w;
        float3 lit = lerp(ambientColor.rgb, diffuseColor.rgb, saturate(light));
        lit += emissiveColor.rgb * emissiveColor.a * saturate(1.0f - density * 2.0f) * light;

        // 遠くの雲は空へ溶かす
        float fade = 1.0f - smoothstep(shadeColor.z, shadeColor.w, travel);
        float alpha = 1.0f - exp(-density * diffuseColor.a * stepLength * fade);
        color += transmittance * alpha * lit;
        transmittance *= 1.0f - alpha;

    }
    float coverage = (1.0f - transmittance) * decalOpacity;
    clip(coverage - 0.002f);
    return float4(color / max(1.0f - transmittance, 0.0001f), coverage);

}
