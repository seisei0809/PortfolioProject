Texture2D skyTexture : register(t0);
SamplerState linearClampSampler : register(s2);

cbuffer EnvironmentConstants : register(b1) {

    float4 forwardTanHalfFov;
    float4 rightAspect;
    float4 upYaw;
    float4 exposure;

};

// Cross配列の各Face内へ半Texel寄せ、隣の黒い空白の補間を防ぐ。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    float2 screen = (texcoord * 2 - 1) * float2(rightAspect.w, -1) * forwardTanHalfFov.w;
    float3 direction = normalize(forwardTanHalfFov.xyz + screen.x * rightAspect.xyz + screen.y * upYaw.xyz);
    float sine, cosine;
    sincos(upYaw.w, sine, cosine);
    direction.xz = float2(direction.x * cosine - direction.z * sine, direction.x * sine + direction.z * cosine);
    float3 a = abs(direction);
    float2 face, uv;
    if (a.y >= a.x && a.y >= a.z) {

        face = float2(1, direction.y > 0 ? 0 : 2);
        uv = float2(direction.x, direction.y > 0 ? direction.z : -direction.z) / a.y;

    } else if (a.x >= a.z) {

        face = float2(direction.x > 0 ? 2 : 0, 1);
        uv = float2(direction.x > 0 ? -direction.z : direction.z, -direction.y) / a.x;

    } else {

        face = float2(direction.z > 0 ? 1 : 3, 1);
        uv = float2(direction.z > 0 ? direction.x : -direction.x, -direction.y) / a.z;

    }
    uint width, height;
    skyTexture.GetDimensions(width, height);
    float2 inset = float2(4.0 / width, 3.0 / height) * 0.5;
    uv = clamp(uv * 0.5 + 0.5, inset, 1 - inset);
    return float4(skyTexture.Sample(linearClampSampler, (face + uv) / float2(4, 3)).rgb * exposure.x, 1);

}
