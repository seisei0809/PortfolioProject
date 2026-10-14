#include "TimeStopActorCommon.hlsli"

Texture2D baseTexture : register(t0);
SamplerState baseSampler : register(s0);

// Diffuse: 元色倍率/Alpha、Emissive: 輪郭色/強度。
// Specular: 粒Contrast/画素Size/Hz/走査幅、Ambient: 走査px毎秒/輪郭指数/脈動Hz/深さ。
// materialOptions: 粒量/本体強度/走査量/Alphaの粒量。
// CustomFloat0: 実秒、1: 透過Cutoff、2: 電子的な帯の表示率（0で無効）、3: 輪郭の元色混合率。
float4 PSMain(PSInput input) : SV_TARGET {

    float elapsed = customParameters0.x;
    float tick = floor(elapsed * specularColor.z);
    float noise = ActorGrain(floor(input.position.xy / specularColor.y), tick);
    noise = saturate((noise - 0.5f) * specularColor.x + 0.5f);
    // 横ずれしたPoseの細い帯だけを残すため、単色Modelでも輪郭がわずかに分離する。
    if (customParameters0.z > 0) {

        float band = floor((input.position.y - elapsed * ambientColor.x) / specularColor.y);
        clip(customParameters0.z - ActorGrain(float2(band, 0), tick));

    }
    float4 original = baseTexture.Sample(baseSampler, input.texcoord);
    clip(original.a - customParameters0.y);
    float3 source = original.rgb * diffuseColor.rgb;
    float grain = 1.0f + (noise - 0.5f) * materialOptions.x;
    float scan = sin((input.position.y - elapsed * ambientColor.x) / specularColor.w * 6.2831853f) * 0.5f + 0.5f;
    float pulse = 1.0f - ambientColor.w * (sin(elapsed * ambientColor.z * 6.2831853f) * 0.5f + 0.5f);
    float3 body = source * materialOptions.y * grain;
    float3 rimColor = lerp(emissiveColor.rgb, source, customParameters0.w);
    float luminanceMask = saturate(max(original.r, max(original.g, original.b)));
    float3 rim = rimColor * emissiveColor.a * ActorRim(input) * pulse
        * lerp(1.0f, scan, materialOptions.z) * luminanceMask;
    float alpha = original.a * diffuseColor.a * lerp(1.0f, noise, materialOptions.w);
    return float4(body + rim, alpha);

}
