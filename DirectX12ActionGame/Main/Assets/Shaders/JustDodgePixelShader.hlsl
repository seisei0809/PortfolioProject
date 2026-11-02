Texture2D sceneTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1) {

    // RGB: 寒色乗算Tint、a: Blur保護内側比率
    float4 diffuseColor;
    // xy: Player UV、z: Trackと共通の基準尺経過秒、w: 1
    float4 ambientColor;
    // x: 彩度、y: 明るさ、z: Tint強度、w: Contrast最大倍率
    float4 specularColor;
    // 暖色の周辺光RGB、強度a
    float4 emissiveColor;
    // Ring幅(UV)、Ring最大半径、Ring歪み(px)、中心保護半径(UV)
    float4 shadeColor;
    // x: Ring秒数、y: 中心Blur倍率、z: Blur長さ比率、w: 明るい芯の保護開始輝度
    float4 materialOptions;
    // Flash、芯の保護開始彩度、Vignette、Contrast
    float4 customParameters0;
    // Shockwave、RadialBlur、Jitter、背景補正強度
    float4 customParameters1;

};

// 描画済みの背景をPlayer中心から放射状に伸ばし、背景の彩度・明るさを落とす。
float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET {

    uint width, height;
    sceneTexture.GetDimensions(width, height);
    float2 pixels = float2(width, height);
    float2 pixelUv = 1.0f / pixels;
    float aspect = pixels.x / pixels.y;
    float2 fromPlayer = (texcoord - ambientColor.xy) * float2(aspect, 1.0f);
    float playerDistance = length(fromPlayer);
    float2 playerDirection = fromPlayer / max(playerDistance, 0.0001f);
    float outer = smoothstep(shadeColor.w * diffuseColor.a, max(shadeColor.w, 0.0001f), playerDistance);
    float protection = lerp(materialOptions.y, 1.0f, outer);
    float radius = saturate(ambientColor.z / max(materialOptions.x, 0.0001f)) * shadeColor.y;
    float ring = 1.0f - smoothstep(0.0f, max(shadeColor.x, 0.0001f), abs(playerDistance - radius));
    float2 uv = texcoord + playerDirection * pixelUv * ring * shadeColor.z * customParameters1.x;

    // Playerへ向かうUV上の線分を32Tapで平均し、背景の輪郭を外へ伸ばす。
    // 距離に比例して線分を長くし、中心付近のPlayerは短いBlurで保護する。
    // 画素ごとに標本の開始位置を少しずらし、輪郭が段にならずザラついた筋として流れるようにする。
    float blurStrength = saturate(customParameters1.y);
    float2 blurSpan = (uv - ambientColor.xy) * saturate(materialOptions.z) * blurStrength * protection;
    float jitter = frac(sin(dot(floor(position.xy), float2(12.9898f, 78.233f))) * 43758.5453f) * saturate(customParameters1.z);
    float4 original = sceneTexture.SampleLevel(linearSampler, uv, 0);
    float3 blurred = original.rgb;
    [unroll]
    for (int index = 1; index < 32; ++index) {

        blurred += sceneTexture.SampleLevel(linearSampler, uv - blurSpan * ((index + jitter) / 32.0f), 0).rgb;

    }
    float3 color = lerp(original.rgb, blurred / 32.0f, blurStrength * protection);
    float luminance = dot(color, float3(0.2126f, 0.7152f, 0.0722f));
    // 元の色を保ちながら彩度と明るさだけを調整する。段階化・反転は行わない。
    color = lerp(luminance.xxx, color, saturate(specularColor.x));
    color = lerp(color, saturate((color - 0.5f) * max(specularColor.w, 1.0f) + 0.5f), saturate(customParameters0.w));
    color *= lerp(1.0f.xxx, diffuseColor.rgb, saturate(specularColor.z)) * specularColor.y;
    float3 ungraded = lerp(original.rgb, blurred / 32.0f, blurStrength * protection);
    color = lerp(ungraded, color, saturate(customParameters1.w));

    float2 centered = (texcoord - 0.5f) * float2(aspect, 1.0f);
    float vignette = saturate(1.0f - dot(centered, centered));
    color *= lerp(1.0f, vignette, saturate(customParameters0.z));
    // 周辺だけに暖色の薄い光を重ね、中央の戦闘を落ち着いた青紫と対比する。
    color += emissiveColor.rgb * emissiveColor.a * (1.0f - vignette) * saturate(customParameters1.w);
    // 明るい高彩度の妖精と白い発光の芯を、背景Blurと減色から戻す。
    // 対象IDではなく画素の輝度・彩度から連続したMaskを作る。
    float peak = max(original.r, max(original.g, original.b));
    float low = min(original.r, min(original.g, original.b));
    float saturation = (peak - low) / max(peak, 0.0001f);
    float brightnessMask = smoothstep(materialOptions.w, 1.0f, peak);
    float colorMask = smoothstep(customParameters0.y, 1.0f, saturation);
    float highlight = brightnessMask * max(colorMask, brightnessMask);
    color = lerp(color, original.rgb, highlight * saturate(customParameters1.w));
    color = lerp(color, 1.0f.xxx, saturate(customParameters0.x));
    return float4(color, original.a);

}
