Texture2D sceneTexture : register(t0);
Texture2D bloomTexture : register(t1);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1){

	float4 fullscreenParams;

};

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 sceneColor = sceneTexture.Sample(linearSampler, texcoord);
	float3 bloomColor = bloomTexture.Sample(linearSampler, texcoord).rgb;
	float bloomStrength = fullscreenParams.x;

	float3 color = saturate(sceneColor.rgb + bloomColor * bloomStrength);

	return float4(color, 1.0f);

}
