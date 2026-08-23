Texture2D spriteTexture : register(t0);
SamplerState spriteSampler : register(s0);

struct PSInput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;

};

float4 PSMain(PSInput input) : SV_TARGET{

	return input.color * spriteTexture.Sample(spriteSampler, input.texcoord);

}
