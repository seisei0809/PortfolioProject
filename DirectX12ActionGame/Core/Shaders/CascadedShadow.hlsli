#ifndef CASCADED_SHADOW_INCLUDED
#define CASCADED_SHADOW_INCLUDED

cbuffer CascadedShadowConstants : register(b5) {

    float4x4 cascadeProjections[3];
    float4 cascadeSplits;
    float4 cascadeBiases;
    float4 cascadeCameraDepth;
    float4 cascadeOptions;

};

#endif
