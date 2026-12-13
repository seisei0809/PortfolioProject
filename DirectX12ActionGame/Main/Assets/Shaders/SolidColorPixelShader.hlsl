#include "../../../Core/Shaders/ModelShaderCommon.hlsli"

// diffuseColor: 塗る色

// 形だけを単色で塗る。RenderContext.DrawRenderersの差し替えMaterialで、マスクや輪郭の元を作る時に使う。
float4 PSMain(PSInput input) : SV_TARGET {

    return diffuseColor;

}
