#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// カメラとの角度から輪郭を求める。調整係数はMaterialで保持する。
float ActorRim(PSInput input) {

    float3 direction = normalize(cameraPosition.xyz - input.worldPosition);
    return pow(saturate(1.0f - abs(dot(normalize(input.normal), direction))), ambientColor.y);

}

// 固定した画素セルごとのSeedを時間で更新する。座標にtickを足さず、斜めの並進を作らない。
float ActorGrain(float2 cell, float tick) {

    float cellSeed = frac(sin(dot(cell, float2(12.9898f, 78.233f))) * 43758.5453f);
    return frac(sin(cellSeed * 43758.5453f + tick) * 43758.5453f);

}

