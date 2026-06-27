Texture2D sceneTexture : register(t0);
SamplerState baseSampler : register(s0);

cbuffer FullscreenConstants : register(b1){

	float4 fullscreenParams;

};

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 sceneColor = sceneTexture.Sample(baseSampler, texcoord);
	float invertMask = saturate(fullscreenParams.x);
	float3 invertedColor = 1.0f - sceneColor.rgb;
	return float4(lerp(sceneColor.rgb, invertedColor, invertMask), sceneColor.a);

}
