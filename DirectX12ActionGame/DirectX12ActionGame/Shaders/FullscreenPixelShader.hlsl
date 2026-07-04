Texture2D sceneTexture : register(t0);
SamplerState baseSampler : register(s0);

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 sceneColor = sceneTexture.Sample(baseSampler, texcoord);

	return float4(saturate(sceneColor.rgb), sceneColor.a);

}
