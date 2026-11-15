#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// CustomVector0.x: 境目のWorld高さ

// 体を描き出す間の影。境目より上は影を落とさず、影も足元から伸びていくようにする。
void PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD, float3 worldPosition : TEXCOORD1) {

    clip(customParameters0.x - worldPosition.y);

}
