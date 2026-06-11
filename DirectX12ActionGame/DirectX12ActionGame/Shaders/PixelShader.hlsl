Texture2D baseTexture : register(t0);
SamplerState baseSampler : register(s0);

struct PSInput{

	float4 position : SV_POSITION;
	float4 color : COLOR;
	float2 texcoord : TEXCOORD;

};

float4 PSMain(PSInput input) : SV_TARGET{

    return baseTexture.Sample(baseSampler, input.texcoord);
    //return input.color;

}
