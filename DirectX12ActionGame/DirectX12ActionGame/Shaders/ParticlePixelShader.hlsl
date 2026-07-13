Texture2D particleTexture : register(t0);
SamplerState particleSampler : register(s2);

float4 PSMain(
	float4 position : SV_POSITION,
	float4 color : COLOR,
	float2 texcoord : TEXCOORD) : SV_TARGET{

	float4 textureColor = particleTexture.Sample(particleSampler, texcoord);
	return color * textureColor;

}
