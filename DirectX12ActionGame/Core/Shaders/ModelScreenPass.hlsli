#ifndef MODEL_SCREEN_PASS_INCLUDED
#define MODEL_SCREEN_PASS_INCLUDED

#include "ModelShaderCommon.hlsli"

// モデル単体の画面処理で、そのModelだけを写した深度。Modelの無い所は1
Texture2D<float> isolatedDepthTexture : register(t1);

// Modelの周りに広げる幅（画面のPixel）。パスのscreenMarginPixelsの値
float ModelScreenMarginPixels() {

    return lightParams.x;

}

// 画面の位置にあるModel単体の深度を読む。
float LoadIsolatedDepth(int2 pixel) {

    return isolatedDepthTexture.Load(int3(pixel, 0));

}

#endif
