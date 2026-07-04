Texture2D sourceTexture : register(t0);
SamplerState linearSampler : register(s2);

cbuffer FullscreenConstants : register(b1){

	float4 fullscreenParams;

};

static const float kBloomBlurWeightCenter = 0.2f;
static const float kBloomBlurWeightOffset1 = 0.144f;
static const float kBloomBlurWeightOffset2 = 0.112f;
static const float kBloomBlurWeightOffset3 = 0.080f;
static const float kBloomBlurWeightOffset4 = 0.064f;

float4 PSMain(float4 position : SV_POSITION, float2 texcoord : TEXCOORD) : SV_TARGET{

	float2 texelSize = fullscreenParams.xy;
	float2 blurDirection = fullscreenParams.zw;
	float2 offset = texelSize * blurDirection;

	float3 color = sourceTexture.Sample(linearSampler, texcoord).rgb * kBloomBlurWeightCenter;
	color += sourceTexture.Sample(linearSampler, texcoord + offset).rgb * kBloomBlurWeightOffset1;
	color += sourceTexture.Sample(linearSampler, texcoord - offset).rgb * kBloomBlurWeightOffset1;
	color += sourceTexture.Sample(linearSampler, texcoord + offset * 2.0f).rgb * kBloomBlurWeightOffset2;
	color += sourceTexture.Sample(linearSampler, texcoord - offset * 2.0f).rgb * kBloomBlurWeightOffset2;
	color += sourceTexture.Sample(linearSampler, texcoord + offset * 3.0f).rgb * kBloomBlurWeightOffset3;
	color += sourceTexture.Sample(linearSampler, texcoord - offset * 3.0f).rgb * kBloomBlurWeightOffset3;
	color += sourceTexture.Sample(linearSampler, texcoord + offset * 4.0f).rgb * kBloomBlurWeightOffset4;
	color += sourceTexture.Sample(linearSampler, texcoord - offset * 4.0f).rgb * kBloomBlurWeightOffset4;

	return float4(color, 1.0f);

}
