#include "PhongLighting.hlsli"

float4 PSMain(PSInput input) : SV_TARGET{

	// 通常描画と同じNormal Mapの曲げ方で、World法線を色として出す。
	float3 normal = ApplyNormalMap(normalize(input.normal), input.tangent, input.texcoord);
	float3 normalColor = normal * 0.5f + 0.5f;
	return float4(normalColor, 1.0f);

}
