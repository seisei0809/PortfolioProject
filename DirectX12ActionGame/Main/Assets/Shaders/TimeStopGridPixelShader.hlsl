cbuffer SceneConstants : register(b0) {

    float4x4 worldViewProjection;
    float4x4 lightWorldViewProjection;
    float4x4 viewProjection;
    float4x4 lightViewProjection;
    float4x4 world;
    float4 cameraPosition;

};

cbuffer MaterialConstants : register(b1) {

    // RGB: 琥珀色、A: 展開線の内側比率
    float4 diffuseColor;
    // Halo強度、外向き速度(m/s)、角速度(rad/s)、波打ち周波数(Hz)
    float4 ambientColor;
    // RGB: 青紫色、A: Halo幅倍率
    float4 specularColor;
    // RGB: 展開線色、A: 展開線強度
    float4 emissiveColor;
    // 歪み振幅、弧の閾値下限/上限、外周減衰の開始比率
    float4 shadeColor;
    // 波紋間隔(m)、線幅(m)、明るさ、弧の個数
    float4 materialOptions;
    // 空間の中心xyz、水平半径
    float4 customParameters0;
    // 実経過秒、継続秒、展開秒、終了Fade秒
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

// 床に溶け込む途切れた波紋。四角い板の輪郭は円形Falloffで消す。
float4 PSMain(PSInput input) : SV_TARGET {

    clip(input.normal.y - 0.5f);
    float2 p = input.worldPosition.xz - customParameters0.xz;
    float r = length(p);
    float radius = customParameters0.w;
    float spacing = materialOptions.x;
    float width = materialOptions.y;
    float theta = atan2(p.y, p.x);
    // 放射角で半径を歪め、同心円を花びら状の線にする。
    float elapsed = customParameters1.x;
    float angle = theta - elapsed * ambientColor.z;
    float phase = angle * materialOptions.w;
    float traveled = r - elapsed * ambientColor.y;
    float ripple = traveled + sin(phase + elapsed * ambientColor.w * 6.2831853f) * spacing * shadeColor.x;
    float aa = max(fwidth(ripple), 0.001f);
    float distance = abs(frac(ripple / spacing + 0.5f) - 0.5f) * spacing;
    float ringLine = 1.0f - smoothstep(width, width + aa, distance);
    float arc = smoothstep(shadeColor.y, shadeColor.z, sin(phase + floor(traveled / spacing)));
    float halo = exp(-distance / max(width * specularColor.a, aa)) * ambientColor.x;
    float edge = saturate(customParameters1.x / customParameters1.z) * radius;
    float expansion = 1.0f - smoothstep(edge - spacing, edge, r);
    float falloff = 1.0f - smoothstep(radius * shadeColor.w, radius, r);
    float fade = saturate((customParameters1.y - customParameters1.x) / customParameters1.w);
    float entrance = 1.0f - smoothstep(spacing * diffuseColor.a, spacing, abs(r - edge));
    float3 hue = lerp(diffuseColor.rgb, specularColor.rgb, sin(angle + ripple / spacing) * 0.5f + 0.5f);
    float3 color = hue * (ringLine * arc + halo) + emissiveColor.rgb * entrance * emissiveColor.a;
    color *= materialOptions.z * falloff * expansion * fade;
    clip(max(color.r, max(color.g, color.b)) - 0.001f);
    return float4(color, 1.0f);

}
