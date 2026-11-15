#include "PhongLighting.hlsli"

float4 PSMain(PSInput input) : SV_TARGET{

	// 切り抜く画素はNormal Mapや照明の計算へ進めない。
	float4 baseSample = baseTexture.Sample(baseSampler, input.texcoord);
	clip(baseSample.a * diffuseColor.a - alphaCutoff);

	PhongSurface surface = SamplePhongSurface(input, baseSample.rgb);
	return float4(ShadePhong(surface), baseSample.a * diffuseColor.a);

}
