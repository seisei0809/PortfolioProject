#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// customParameters0: リム強度、リム指数、寿命秒、発生時の内部Alpha
// customParameters1: 横縞のPixel間隔、下向き速度Pixel/秒

// Skinned VSが出すWorld法線と視線を使用し、Texture・光源・影を参照しない。
float4 PSMain(PSInput input) : SV_TARGET {

    float remaining = saturate(diffuseColor.a / max(customParameters0.w, 0.0001f));
    float ageRatio = 1.0f - remaining;
    float ageSeconds = ageRatio * customParameters0.z;
    float stripe = frac((input.position.y - ageSeconds * customParameters1.y) / max(customParameters1.x, 0.0001f));
    // 横縞の欠け幅を年齢に合わせて増やし、上から下へ走らせる。
    float dissolve = lerp(1.0f, smoothstep(ageRatio, min(ageRatio + 0.1f, 1.0f), stripe), ageRatio);
    float3 viewDirection = normalize(cameraPosition.xyz - input.worldPosition);
    float rim = pow(saturate(1.0f - abs(dot(normalize(input.normal), viewDirection))), customParameters0.y);
    float alpha = saturate(diffuseColor.a + rim * remaining) * dissolve;
    return float4(diffuseColor.rgb * (1.0f + rim * customParameters0.x), alpha);

}
