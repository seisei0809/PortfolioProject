cbuffer SceneConstants : register(b0) {

    float4x4 worldViewProjection;
    float4x4 lightWorldViewProjection;
    float4x4 viewProjection;
    float4x4 lightViewProjection;
    float4x4 world;
    float4 cameraPosition;

};

cbuffer MaterialConstants : register(b1) {

    float4 diffuseColor;
    float4 ambientColor;
    float4 specularColor;
    float4 emissiveColor;
    float4 shadeColor;
    float4 materialOptions;
    // リム強度、リム指数、寿命秒、発生時の内部Alpha
    float4 customParameters0;
    // 横縞のPixel間隔、下向き速度Pixel/秒
    float4 customParameters1;

};

struct PSInput {

    float4 position : SV_POSITION;
    float3 worldPosition : TEXCOORD1;
    float4 lightClipPosition : TEXCOORD2;
    float4 color : COLOR;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float2 texcoord : TEXCOORD;

};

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
