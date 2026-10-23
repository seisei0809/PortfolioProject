Texture2D sceneTexture : register(t0);
Texture2D<float> depthTexture : register(t1);
SamplerState linearClampSampler : register(s2);

cbuffer EnvironmentConstants : register(b1) {

    float4 fogColorOpacity;
    float4 startEndNearFar;
    float4 tanHalfFovAspect;

};

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    float4 color = sceneTexture.Sample(linearClampSampler, texcoord);
    float depth = depthTexture.Load(int3(int2(position.xy), 0));
    // 空は既に背景色を持つためFogを重ねず、Sceneの実距離だけで減衰する。
    if (depth >= 1) {

        return color;

    }
    float nearZ = startEndNearFar.z;
    float farZ = startEndNearFar.w;
    float viewZ = nearZ * farZ / max(farZ - depth * (farZ - nearZ), 0.0001);
    float2 ray = (texcoord * 2 - 1) * float2(tanHalfFovAspect.y, 1) * tanHalfFovAspect.x;
    float distance = viewZ * sqrt(1 + dot(ray, ray));
    float fog = smoothstep(startEndNearFar.x, startEndNearFar.y, distance) * fogColorOpacity.a;
    return float4(lerp(color.rgb, fogColorOpacity.rgb, fog), color.a);

}
