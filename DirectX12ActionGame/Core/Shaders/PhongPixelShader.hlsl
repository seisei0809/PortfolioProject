#include "PhongLighting.hlsli"
#include "SceneView.hlsli"

float4 PSMain(PSInput input) : SV_TARGET{

	// 切り抜く画素はNormal Mapや照明の計算へ進めない。
	float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
	clip(baseSample.a * diffuseColor.a - alphaCutoff);

	PhongSurface surface = SamplePhongSurface(input, baseSample.rgb);
	float3 color = ShadePhong(surface);
#ifdef SCENE_VIEW
	color = ApplySceneView(surface, color);
#endif
	return float4(color, baseSample.a * diffuseColor.a);

}
