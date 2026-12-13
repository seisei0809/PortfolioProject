#ifndef DECAL_PROJECTION_HLSLI
#define DECAL_PROJECTION_HLSLI

Texture2D<float> depthTexture : register(t1);
Texture2D<float> layerDepthTexture : register(t2);

cbuffer DecalConstants : register(b4) {

    row_major float4x4 inverseViewProjection;
    float4 projectorX;
    float4 projectorY;
    float4 projectorZ;
    float4 decalColor;
    float normalThreshold;
    uint shape;
    uint useLayerDepth;
    float decalOpacity;
    float4 sector;

};

struct DecalSurface {

    float3 world;
    float3 local;
    float3 normal;

};

// 不透明面の位置を復元する。導関数は破棄より前に求める。
DecalSurface ProjectDecal(float4 position, float2 texcoord) {

    int3 pixel = int3(int2(position.xy), 0);
    float depth = depthTexture.Load(pixel);
    float4 world = mul(float4(texcoord.x * 2 - 1, 1 - texcoord.y * 2, depth, 1), inverseViewProjection);
    world /= world.w;
    DecalSurface surface;
    surface.world = world.xyz;
    surface.normal = normalize(cross(ddx(world.xyz), ddy(world.xyz)));
    surface.local = float3(dot(world, projectorX), dot(world, projectorY), dot(world, projectorZ));
    clip(0.5 - abs(surface.local));
    clip(0.999999 - depth);
    clip(dot(surface.normal, normalize(projectorY.xyz)) - normalThreshold);
    if (useLayerDepth != 0) {

        // レイヤーの深度を写した後に描かれたレイヤーの外の不透明面は、写した深度より手前になる。
        clip(depth - layerDepthTexture.Load(pixel));

    }
    return surface;

}

#endif
